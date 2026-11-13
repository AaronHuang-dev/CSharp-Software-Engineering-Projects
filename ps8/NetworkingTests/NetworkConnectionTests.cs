// <copyright file="NetworkConnectionTests.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Sockets;
using Networking;
using static NetworkingTests.TestHelpers;

namespace NetworkingTests;

/// <summary>
///   Tests for <see cref="NetworkConnection"/>. These use a plain TcpListener as the
///   remote side, so they do not depend on <see cref="Server"/>.
/// </summary>
[TestClass]
public sealed class NetworkConnectionTests
{
    /// <summary>
    ///   Listener used as the "remote side" for the current test.
    /// </summary>
    private TcpListener _listener = null!;

    /// <summary>
    ///   Port of <see cref="_listener"/>.
    /// </summary>
    private int _port;

    /// <summary>
    ///   Everything to dispose after the test.
    /// </summary>
    private readonly List<IDisposable> _toDispose = new( );

    /// <summary>
    ///   Start a fresh listener on a free port.
    /// </summary>
    [TestInitialize]
    public void StartListener( )
    {
        _listener = new TcpListener( IPAddress.Loopback, 0 );
        _listener.Start( );
        _port = ( (IPEndPoint) _listener.LocalEndpoint ).Port;
    }

    /// <summary>
    ///   Close every connection and the listener.
    /// </summary>
    [TestCleanup]
    public void Cleanup( )
    {
        foreach ( IDisposable d in _toDispose )
        {
            d.Dispose( );
        }

        _listener.Stop( );
    }

    // ---------------------------------------------------------------- not connected

    /// <summary> A new object is not connected. </summary>
    [TestMethod]
    public void IsConnected_NewObject_False( )
    {
        using NetworkConnection connection = new( );
        Assert.IsFalse( connection.IsConnected );
    }

    /// <summary> Sending before connecting is an InvalidOperationException (per the spec). </summary>
    [TestMethod]
    public void Send_NotConnected_ThrowsInvalidOperation( )
    {
        using NetworkConnection connection = new( );
        Assert.ThrowsExactly<InvalidOperationException>( ( ) => connection.Send( "hello" ) );
    }

    /// <summary> Reading before connecting is an InvalidOperationException (per the spec). </summary>
    [TestMethod]
    public void ReadLine_NotConnected_ThrowsInvalidOperation( )
    {
        using NetworkConnection connection = new( );
        Assert.ThrowsExactly<InvalidOperationException>( ( ) => connection.ReadLine( ) );
    }

    /// <summary> Wrapping an unconnected TcpClient gives an unconnected object. </summary>
    [TestMethod]
    public void Constructor_UnconnectedTcpClient_NotConnected( )
    {
        using NetworkConnection connection = new( new TcpClient( ) );
        Assert.IsFalse( connection.IsConnected );
    }

    /// <summary> Disconnect and Dispose on a never-connected object are harmless. </summary>
    [TestMethod]
    public void Disconnect_NeverConnected_NoException( )
    {
        NetworkConnection connection = new( );
        connection.Disconnect( );
        connection.Dispose( );
        Assert.IsFalse( connection.IsConnected );
    }

    // ---------------------------------------------------------------- connect

    /// <summary> Connect makes IsConnected true. </summary>
    [TestMethod]
    public void Connect_ListeningServer_IsConnected( )
    {
        (NetworkConnection client, _) = ConnectPair( );
        Assert.IsTrue( client.IsConnected );
    }

    /// <summary> Wrapping an already-connected TcpClient (what the server does) is usable at once. </summary>
    [TestMethod]
    public void Constructor_ConnectedTcpClient_IsConnectedAndUsable( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        Assert.IsTrue( serverSide.IsConnected );
        serverSide.Send( "from server" );
        Assert.AreEqual( "from server", ReadLineWithin( client ) );
    }

    /// <summary> Connecting to a port nobody listens on fails, and the object stays usable. </summary>
    [TestMethod]
    public void Connect_NoServer_ThrowsSocketException_ThenCanConnectLater( )
    {
        using NetworkConnection connection = new( );
        int closedPort = FreePort( );

        Assert.Throws<SocketException>( ( ) => connection.Connect( "127.0.0.1", closedPort ) );
        Assert.IsFalse( connection.IsConnected );

        connection.Connect( "127.0.0.1", _port );
        Assert.IsTrue( connection.IsConnected );
    }

    /// <summary> Connecting twice without disconnecting is a usage error. </summary>
    [TestMethod]
    public void Connect_AlreadyConnected_ThrowsInvalidOperation( )
    {
        (NetworkConnection client, _) = ConnectPair( );
        Assert.ThrowsExactly<InvalidOperationException>( ( ) => client.Connect( "127.0.0.1", _port ) );
        Assert.IsTrue( client.IsConnected, "the existing connection must not be harmed" );
    }

    /// <summary> Host names (not only IP addresses) work. </summary>
    [TestMethod]
    public void Connect_Localhost_Works( )
    {
        using NetworkConnection connection = new( );
        connection.Connect( "localhost", _port );
        Assert.IsTrue( connection.IsConnected );
    }

    // ---------------------------------------------------------------- send / read

    /// <summary> Messages travel in both directions. </summary>
    [TestMethod]
    public void SendAndReadLine_BothDirections( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );

        client.Send( "ping" );
        Assert.AreEqual( "ping", ReadLineWithin( serverSide ) );

        serverSide.Send( "pong" );
        Assert.AreEqual( "pong", ReadLineWithin( client ) );
    }

    /// <summary> A newline inside a message makes two messages on the receiving side (per the spec). </summary>
    [TestMethod]
    public void Send_MessageContainingNewline_ArrivesAsTwoMessages( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );

        client.Send( "first\nsecond" );

        Assert.AreEqual( "first", ReadLineWithin( serverSide ) );
        Assert.AreEqual( "second", ReadLineWithin( serverSide ) );
    }

    /// <summary> An empty message arrives as an empty line. </summary>
    [TestMethod]
    public void Send_EmptyString_ArrivesAsEmptyLine( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );

        client.Send( string.Empty );
        client.Send( "after" );

        Assert.AreEqual( string.Empty, ReadLineWithin( serverSide ) );
        Assert.AreEqual( "after", ReadLineWithin( serverSide ) );
    }

    /// <summary> Non-ASCII text survives the UTF-8 round trip (and no byte order mark leaks in). </summary>
    [TestMethod]
    public void Send_Unicode_RoundTrip( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        const string text = "你好，世界 🎉 ñ";

        client.Send( text );
        Assert.AreEqual( text, ReadLineWithin( serverSide ) );
    }

    /// <summary>
    ///   A long message (bigger than the socket buffers) arrives whole.
    ///   The receiver must already be reading: Send blocks once the buffers are full
    ///   (on Windows they are only about 64 KB), so sending first and reading afterwards
    ///   would wait forever.
    /// </summary>
    [TestMethod]
    public void Send_LongMessage_ArrivesWhole( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        string text = new( 'x', 200_000 );

        Task<string> read = OnNewThread( serverSide.ReadLine );
        FinishesWithin( ( ) => client.Send( text ), "sending the long message" );

        Assert.IsTrue( read.Wait( DefaultTimeoutMs ), "the long message did not arrive" );
        Assert.AreEqual( text, read.Result );
    }

    /// <summary> Many messages arrive in the order they were sent. </summary>
    [TestMethod]
    public void Send_ManyMessages_ArriveInOrder( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        const int count = 2000;

        Task sender = OnNewThread( ( ) =>
        {
            for ( int i = 0; i < count; i++ )
            {
                client.Send( $"message {i}" );
            }
        } );

        for ( int i = 0; i < count; i++ )
        {
            Assert.AreEqual( $"message {i}", ReadLineWithin( serverSide ) );
        }

        Assert.IsTrue( sender.Wait( DefaultTimeoutMs ) );
    }

    /// <summary>
    ///   Many threads sending on the same connection at once must never mix the
    ///   characters of two lines together (StreamWriter alone is not thread safe).
    /// </summary>
    [TestMethod]
    public void Send_FromManyThreadsAtOnce_LinesNeverInterleave( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        const int threads = 8;
        const int perThread = 300;
        string padding = new( 'x', 3000 );

        Task[] senders = Enumerable.Range( 0, threads ).Select( t => OnNewThread( ( ) =>
        {
            for ( int i = 0; i < perThread; i++ )
            {
                client.Send( $"T{t}:{i}:{padding}" );
            }
        } ) ).ToArray( );

        HashSet<string> received = new( );
        for ( int i = 0; i < threads * perThread; i++ )
        {
            string line = ReadLineWithin( serverSide );
            string[] parts = line.Split( ':' );
            Assert.HasCount( 3, parts, "garbled line" );
            Assert.AreEqual( padding, parts[2], "garbled line" );
            Assert.IsTrue( received.Add( parts[0] + ":" + parts[1] ), "duplicate line" );
        }

        Assert.IsTrue( Task.WaitAll( senders, DefaultTimeoutMs ) );
    }

    // ---------------------------------------------------------------- disconnect

    /// <summary> After Disconnect, the object reports disconnected and refuses to send/read. </summary>
    [TestMethod]
    public void Disconnect_Connected_BecomesUnusable( )
    {
        (NetworkConnection client, _) = ConnectPair( );

        client.Disconnect( );

        Assert.IsFalse( client.IsConnected );
        Assert.ThrowsExactly<InvalidOperationException>( ( ) => client.Send( "x" ) );
        Assert.ThrowsExactly<InvalidOperationException>( ( ) => client.ReadLine( ) );
    }

    /// <summary> Disconnect can be called repeatedly, and Dispose afterwards is fine. </summary>
    [TestMethod]
    public void Disconnect_Twice_ThenDispose_NoException( )
    {
        (NetworkConnection client, _) = ConnectPair( );

        client.Disconnect( );
        client.Disconnect( );
        client.Dispose( );

        Assert.IsFalse( client.IsConnected );
    }

    /// <summary> A using statement disconnects (IDisposable). </summary>
    [TestMethod]
    public void Dispose_UsingStatement_Disconnects( )
    {
        NetworkConnection connection = new( );
        using ( connection )
        {
            connection.Connect( "127.0.0.1", _port );
            Assert.IsTrue( connection.IsConnected );
        }

        Assert.IsFalse( connection.IsConnected );
    }

    /// <summary>
    ///   The chat client reuses one object: Disconnect, then Connect again.
    ///   (A disposed TcpClient cannot be reused, so Connect must make a new one.)
    /// </summary>
    [TestMethod]
    public void Connect_AfterDisconnect_Reconnects( )
    {
        (NetworkConnection client, _) = ConnectPair( );
        client.Disconnect( );

        client.Connect( "127.0.0.1", _port );
        NetworkConnection newServerSide = Track( new NetworkConnection( _listener.AcceptTcpClient( ) ) );

        Assert.IsTrue( client.IsConnected );
        client.Send( "back again" );
        Assert.AreEqual( "back again", ReadLineWithin( newServerSide ) );
    }

    /// <summary> Disconnecting one side makes the other side's ReadLine fail. </summary>
    [TestMethod]
    public void ReadLine_RemoteDisconnects_ThrowsInvalidOperation( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );

        client.Disconnect( );

        AggregateException e = Assert.Throws<AggregateException>( ( ) => ReadLineWithin( serverSide ) );
        Assert.IsInstanceOfType<InvalidOperationException>( e.InnerException );
    }

    /// <summary>
    ///   Key pitfall: when the remote side closes, TcpClient.Connected stays true.
    ///   ReadLine must therefore disconnect, so IsConnected becomes false.
    /// </summary>
    [TestMethod]
    public void ReadLine_RemoteDisconnects_IsConnectedBecomesFalse( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );

        serverSide.Disconnect( );
        Assert.Throws<AggregateException>( ( ) => ReadLineWithin( client ) );

        Assert.IsFalse( client.IsConnected );
    }

    /// <summary>
    ///   The provided chat client loops "while IsConnected { try ReadLine catch {} }".
    ///   When the server goes away that loop must end (not spin at 100% CPU forever).
    /// </summary>
    [TestMethod]
    public void ClientStyleReadLoop_ServerGoesAway_LoopEnds( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        int reads = 0;

        Thread loop = new( ( ) =>
        {
            while ( client.IsConnected )
            {
                try
                {
                    client.ReadLine( );
                }
                catch
                {
                    // same as the chat client: swallow and check IsConnected again
                }

                Interlocked.Increment( ref reads );
            }
        } ) { IsBackground = true };
        loop.Start( );

        serverSide.Send( "one message" );
        WaitUntil( ( ) => Volatile.Read( ref reads ) == 1, "first message read" );
        serverSide.Disconnect( );

        Assert.IsTrue( loop.Join( DefaultTimeoutMs ), "read loop kept running after the server left" );
        Assert.AreEqual( 2, reads, "one real message plus one failed read" );
    }

    /// <summary> Disconnect from another thread wakes up a thread blocked in ReadLine. </summary>
    [TestMethod]
    public void Disconnect_WhileAnotherThreadIsReading_ReaderWakesUpWithException( )
    {
        (NetworkConnection client, _) = ConnectPair( );
        Exception? caught = null;

        Thread reader = new( ( ) =>
        {
            try
            {
                client.ReadLine( );
            }
            catch ( Exception e )
            {
                caught = e;
            }
        } ) { IsBackground = true };
        reader.Start( );
        Thread.Sleep( 200 ); // let it block inside ReadLine

        client.Disconnect( );

        Assert.IsTrue( reader.Join( DefaultTimeoutMs ), "reader stayed blocked" );
        Assert.IsInstanceOfType<InvalidOperationException>( caught );
    }

    /// <summary>
    ///   Sending to a peer that left eventually fails with InvalidOperationException
    ///   (the first write may still succeed because TCP buffers it) and disconnects.
    /// </summary>
    [TestMethod]
    public void Send_RemoteDisconnected_EventuallyThrowsInvalidOperation( )
    {
        (NetworkConnection client, NetworkConnection serverSide) = ConnectPair( );
        serverSide.Disconnect( );

        Assert.ThrowsExactly<InvalidOperationException>( ( ) =>
        {
            for ( int i = 0; i < 100; i++ )
            {
                client.Send( "anyone there?" );
                Thread.Sleep( 20 );
            }
        } );
        Assert.IsFalse( client.IsConnected );
    }

    // ---------------------------------------------------------------- helpers

    /// <summary>
    ///   Connect a new NetworkConnection to the test listener and wrap the accepted
    ///   socket too. Both are disposed after the test.
    /// </summary>
    /// <returns> The client side and the server side of one connection. </returns>
    private (NetworkConnection Client, NetworkConnection ServerSide) ConnectPair( )
    {
        NetworkConnection client = Track( new NetworkConnection( ) );
        client.Connect( "127.0.0.1", _port );
        NetworkConnection serverSide = Track( new NetworkConnection( _listener.AcceptTcpClient( ) ) );
        return ( client, serverSide );
    }

    /// <summary>
    ///   Remember a connection so <see cref="Cleanup"/> disposes it.
    /// </summary>
    /// <param name="connection"> The connection. </param>
    /// <returns> The same connection. </returns>
    private NetworkConnection Track( NetworkConnection connection )
    {
        _toDispose.Add( connection );
        return connection;
    }
}
