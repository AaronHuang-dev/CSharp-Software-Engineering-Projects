// <copyright file="NetworkConnection.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Net.Sockets;
using System.Text;
namespace Networking;

/// <summary>
///   Wraps the StreamReader/Writer/TcpClient together so we
///   don't have to keep creating all three for network actions.
///   <para>
///     Thread safety: one thread may be blocked in <see cref="ReadLine"/> while other
///     threads call <see cref="Send"/>, <see cref="Disconnect"/> or <see cref="IsConnected"/>.
///     Concurrent calls to <see cref="Send"/> are serialized, so lines are never interleaved.
///     Only one thread at a time should call <see cref="ReadLine"/>.
///   </para>
/// </summary>
public sealed class NetworkConnection : IDisposable
{
    /// <summary>
    ///   Guards replacing or closing <see cref="_tcpClient"/>, <see cref="_reader"/>,
    ///   and <see cref="_writer"/>. Never held while blocked waiting for the network
    ///   (except inside <see cref="Connect"/>), so <see cref="Disconnect"/> can always
    ///   close a connection that another thread is reading from.
    /// </summary>
    private readonly object _stateLock = new( );

    /// <summary>
    ///   Ensures only one thread writes to <see cref="_writer"/> at a time.
    ///   StreamWriter is not thread safe; without this, two simultaneous sends
    ///   could interleave their characters on the wire.
    /// </summary>
    private readonly object _sendLock = new( );

    /// <summary>
    ///   The connection/socket abstraction
    /// </summary>
    private TcpClient _tcpClient;

    /// <summary>
    ///   Reading end of the connection
    /// </summary>
    private StreamReader? _reader;

    /// <summary>
    ///   Writing end of the connection
    /// </summary>
    private StreamWriter? _writer;

    /// <summary>
    ///   Initializes a new instance of the <see cref="NetworkConnection"/> class.
    ///   <para>
    ///     Create a network connection object.
    ///   </para>
    /// </summary>
    /// <param name="tcpClient">
    ///   An already existing TcpClient
    /// </param>
    public NetworkConnection( TcpClient tcpClient )
    {
        _tcpClient = tcpClient;
        if ( IsConnected )
        {
            // Only establish the reader/writer if the provided TcpClient is already connected.
            OpenStreams( );
        }
    }

    /// <summary>
    ///   Initializes a new instance of the <see cref="NetworkConnection"/> class.
    ///   <para>
    ///     Create a network connection object.  The tcpClient will be unconnected at the start.
    ///   </para>
    /// </summary>
    public NetworkConnection( )
        : this( new TcpClient( ) )
    {
    }

    /// <summary>
    /// Gets a value indicating whether the socket is connected.
    /// </summary>
    public bool IsConnected
    {
        get
        {
            lock ( _stateLock )
            {
                // A disposed TcpClient reports false rather than throwing.
                return _tcpClient.Connected;
            }
        }
    }

    /// <summary>
    ///   Try to connect to the given host:port.
    ///   <para>
    ///     A fresh TcpClient is created for every call, so the same NetworkConnection can
    ///     be reconnected after <see cref="Disconnect"/> (a disposed TcpClient cannot be reused).
    ///   </para>
    /// </summary>
    /// <param name="host"> The URL or IP address, e.g., www.cs.utah.edu, or  127.0.0.1. </param>
    /// <param name="port"> The port, e.g., 11000. </param>
    /// <exception cref="InvalidOperationException"> If this object is already connected. </exception>
    /// <exception cref="SocketException"> If the server cannot be reached. </exception>
    public void Connect( string host, int port )
    {
        lock ( _stateLock )
        {
            if ( _tcpClient.Connected )
            {
                throw new InvalidOperationException( "Already connected. Disconnect first." );
            }

            CloseAll( );
            _tcpClient = new TcpClient( );

            // If this throws, _tcpClient simply stays unconnected; the next call replaces it.
            _tcpClient.Connect( host, port );
            OpenStreams( );
        }
    }

    /// <summary>
    ///   Send a message to the remote server.  If the <paramref name="message"/> contains
    ///   new lines, these will be treated on the receiving side as multiple messages.
    ///   This method should attach a newline to the end of the <paramref name="message"/>
    ///   (by using WriteLine).
    ///   If this operation can not be completed (e.g. because this NetworkConnection is not
    ///   connected), throw an InvalidOperationException.
    /// </summary>
    /// <param name="message"> The string of characters to send. </param>
    public void Send( string message ) => SendInternal(message, true);

    /// <summary>Sends the exact text without appending a newline.</summary>
    /// <param name="message">Text to transmit.</param>
    public void SendRaw(string message) => SendInternal(message, false);

    private void SendInternal(string message, bool appendNewline)
    {
        TcpClient client;
        StreamWriter? writer;
        lock ( _stateLock )
        {
            client = _tcpClient;
            writer = _writer;
        }

        if ( writer is null )
        {
            throw new InvalidOperationException( "Cannot send: not connected." );
        }

        try
        {
            lock ( _sendLock )
            {
                if (appendNewline) writer.WriteLine(message);
                else writer.Write(message);
            }
        }
        catch ( Exception e ) when ( e is IOException or ObjectDisposedException )
        {
            // The connection is broken; make IsConnected report false from now on.
            DisconnectIfCurrent( client );
            throw new InvalidOperationException( "Cannot send: the connection was lost.", e );
        }
    }

    /// <summary>Sets the socket read timeout in milliseconds for this connection.</summary>
    /// <param name="milliseconds">Positive timeout in milliseconds, or zero for no timeout.</param>
    public void SetReadTimeout(int milliseconds)
    {
        lock (_stateLock)
        {
            _tcpClient.ReceiveTimeout = milliseconds;
        }
    }

    /// <summary>
    ///   Read a message from the remote side of the connection.  The message will contain
    ///   all characters up to the first new line. See <see cref="Send"/>.
    ///   If this operation can not be completed (e.g. because this NetworkConnection is not
    ///   connected), throw an InvalidOperationException.
    ///   <para>
    ///     When the remote side closes the connection, this object is disconnected
    ///     (so <see cref="IsConnected"/> becomes false) before the exception is thrown.
    ///     Callers that loop "while IsConnected" therefore stop instead of spinning forever.
    ///   </para>
    /// </summary>
    /// <returns> The contents of the message. </returns>
    public string ReadLine( )
    {
        TcpClient client;
        StreamReader? reader;
        lock ( _stateLock )
        {
            client = _tcpClient;
            reader = _reader;
        }

        if ( reader is null )
        {
            throw new InvalidOperationException( "Cannot read: not connected." );
        }

        string? line;
        try
        {
            line = reader.ReadLine( );
        }
        catch ( Exception e ) when ( e is IOException or ObjectDisposedException )
        {
            DisconnectIfCurrent( client );
            throw new InvalidOperationException( "Cannot read: the connection was lost.", e );
        }

        // null means end of stream: the other side closed the connection.
        // Note that TcpClient.Connected stays true in this case, so we must disconnect ourselves.
        if ( line is null )
        {
            DisconnectIfCurrent( client );
            throw new InvalidOperationException( "Cannot read: the remote side closed the connection." );
        }

        return line;
    }

    /// <summary>
    ///   If connected, disconnect the connection and clean
    ///   up (dispose) any streams.
    ///   Safe to call more than once and from any thread.
    /// </summary>
    public void Disconnect( )
    {
        lock ( _stateLock )
        {
            CloseAll( );
        }
    }

    /// <summary>
    ///   Automatically called with a using statement (see IDisposable)
    /// </summary>
    public void Dispose( )
    {
        Disconnect();
    }

    /// <summary>
    ///   Create the reader and writer on top of the (connected) TcpClient's stream.
    ///   Caller must hold <see cref="_stateLock"/> or be the constructor.
    /// </summary>
    private void OpenStreams( )
    {
        NetworkStream stream = _tcpClient.GetStream( );
        _reader = new StreamReader( stream, new UTF8Encoding(false) );
        _writer = new StreamWriter( stream, new UTF8Encoding(false) ) { AutoFlush = true }; // AutoFlush ensures data is sent immediately
    }

    /// <summary>
    ///   Close the socket and dispose the streams. Caller must hold <see cref="_stateLock"/>.
    ///   <para>
    ///     The TcpClient is closed first: that wakes up any thread blocked in
    ///     <see cref="ReadLine"/> or <see cref="Send"/> so it can fail and finish.
    ///   </para>
    /// </summary>
    private void CloseAll( )
    {
        _tcpClient.Dispose( );

        try
        {
            // Disposing a StreamWriter flushes it, which fails once the socket is closed.
            _writer?.Dispose( );
        }
        catch ( Exception e ) when ( e is IOException or ObjectDisposedException )
        {
            // Nothing left to flush to; the connection is already gone.
        }

        _reader?.Dispose( );
        _writer = null;
        _reader = null;
    }

    /// <summary>
    ///   Disconnect, but only if <paramref name="client"/> is still the current connection.
    ///   A ReadLine/Send that fails on an old connection must not close a newer one
    ///   that was opened (by <see cref="Connect"/>) in the meantime.
    /// </summary>
    /// <param name="client"> The TcpClient that the failed operation was using. </param>
    private void DisconnectIfCurrent( TcpClient client )
    {
        lock ( _stateLock )
        {
            if ( ReferenceEquals( client, _tcpClient ) )
            {
                CloseAll( );
            }
        }
    }
}
