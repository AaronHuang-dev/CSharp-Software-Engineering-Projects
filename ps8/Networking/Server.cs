// <copyright file="Server.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Net.Sockets;

namespace Networking;

/// <summary>
///   Represents a server task that waits for connections on a given
///   port and calls the provided delegate when a connection is made.
/// </summary>
public static class Server
{
    /// <summary>
    ///   Wait on a TcpListener for new connections. Alert the main program
    ///   via a callback (delegate) mechanism.
    ///   <para>
    ///     The listener is started before this method returns (so a port that is already
    ///     in use is reported to the caller right away), then connections are accepted on
    ///     a background thread. This method does not block; the caller is responsible
    ///     for keeping the program alive (see ChatServer's Main).
    ///   </para>
    /// </summary>
    /// <param name="handleConnect">
    ///   Handler for what the user wants to do when a connection is made.
    ///   This should be run asynchronously via a new thread.
    /// </param>
    /// <param name="port"> The port (e.g., 11000) to listen on. </param>
    /// <exception cref="SocketException"> If the port cannot be listened on (e.g., already in use). </exception>
    public static void StartServer( Action<NetworkConnection> handleConnect, int port )
    {
        // Listen on IPv6 and IPv4 at once. "localhost" resolves to the IPv6 address ::1 first;
        // an IPv4-only listener (IPAddress.Any) refuses that attempt, and on Windows a refused
        // connection takes about 2 seconds before the client falls back to 127.0.0.1.
        TcpListener listener = TcpListener.Create( port );
        listener.Start( );

        Thread acceptThread = new( ( ) => AcceptLoop( listener, handleConnect ) )
        {
            IsBackground = true,
            Name = $"Accept loop (port {port})",
        };
        acceptThread.Start( );
    }

    /// <summary>
    ///   Accept clients forever, giving each one its own thread so that a client
    ///   that is waiting for input never prevents other clients from connecting.
    /// </summary>
    /// <param name="listener"> A started listener. </param>
    /// <param name="handleConnect"> The user's per-connection handler. </param>
    private static void AcceptLoop( TcpListener listener, Action<NetworkConnection> handleConnect )
    {
        try
        {
            while ( true )
            {
                TcpClient client = listener.AcceptTcpClient( );
                NetworkConnection connection = new( client );

                Thread clientThread = new( ( ) => handleConnect( connection ) ) { IsBackground = true };
                clientThread.Start( );
            }
        }
        finally
        {
            listener.Stop( );
        }
    }
}
