// <copyright file="ServerTests.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Collections.Concurrent;
using System.Net.Sockets;
using Networking;
using static NetworkingTests.TestHelpers;

namespace NetworkingTests;

/// <summary>
///   Tests for <see cref="Server.StartServer"/>.
/// </summary>
[TestClass]
public sealed class ServerTests
{
    /// <summary> StartServer returns right away and a client can connect immediately. </summary>
    [TestMethod]
    public void StartServer_ReturnsImmediately_AndAcceptsAConnection( )
    {
        int port = FreePort( );
        using ManualResetEventSlim handled = new( );

        FinishesWithin( ( ) => Server.StartServer( _ => handled.Set( ), port ), "StartServer returning" );

        using NetworkConnection client = new( );
        client.Connect( "localhost", port );
        Assert.IsTrue( handled.Wait( DefaultTimeoutMs ), "handler was not called" );
    }

    /// <summary> The handler gets a connected, working NetworkConnection. </summary>
    [TestMethod]
    public void StartServer_HandlerReceivesConnectedConnection( )
    {
        int port = FreePort( );
        Server.StartServer( EchoUntilDisconnect, port );

        using NetworkConnection client = new( );
        client.Connect( "localhost", port );
        client.Send( "echo me" );

        Assert.AreEqual( "echo me", ReadLineWithin( client ) );
    }

    /// <summary> The handler runs on a thread other than the caller's (spec: "via a new thread"). </summary>
    [TestMethod]
    public void StartServer_HandlerRunsOnAnotherThread( )
    {
        int port = FreePort( );
        int handlerThread = -1;
        using ManualResetEventSlim handled = new( );

        Server.StartServer( _ =>
        {
            handlerThread = Environment.CurrentManagedThreadId;
            handled.Set( );
        }, port );

        using NetworkConnection client = new( );
        client.Connect( "localhost", port );

        Assert.IsTrue( handled.Wait( DefaultTimeoutMs ) );
        Assert.AreNotEqual( Environment.CurrentManagedThreadId, handlerThread );
    }

    /// <summary>
    ///   A handler that blocks (waiting for its client to speak) must not stop other
    ///   clients from being accepted and served.
    /// </summary>
    [TestMethod]
    public void StartServer_BlockedHandler_DoesNotBlockOtherClients( )
    {
        int port = FreePort( );
        Server.StartServer( EchoUntilDisconnect, port );

        using NetworkConnection silent = new( );
        silent.Connect( "localhost", port ); // never sends, so its handler is stuck in ReadLine

        using NetworkConnection talker = new( );
        talker.Connect( "localhost", port );
        talker.Send( "still served?" );

        Assert.AreEqual( "still served?", ReadLineWithin( talker ) );
    }

    /// <summary> Each of many simultaneous clients gets its own handler call and its own replies. </summary>
    [TestMethod]
    public void StartServer_ManyClients_EachHandledSeparately( )
    {
        int port = FreePort( );
        ConcurrentBag<int> handlerThreads = new( );
        Server.StartServer( connection =>
        {
            handlerThreads.Add( Environment.CurrentManagedThreadId );
            EchoUntilDisconnect( connection );
        }, port );

        const int clientCount = 25;
        NetworkConnection[] clients = Enumerable.Range( 0, clientCount ).Select( _ => new NetworkConnection( ) ).ToArray( );
        try
        {
            Parallel.For( 0, clientCount, i =>
            {
                clients[i].Connect( "localhost", port );
                clients[i].Send( $"client {i}" );
            } );

            for ( int i = 0; i < clientCount; i++ )
            {
                Assert.AreEqual( $"client {i}", ReadLineWithin( clients[i] ) );
            }

            Assert.HasCount( clientCount, handlerThreads );
            Assert.HasCount( clientCount, handlerThreads.Distinct( ), "each client should have its own thread" );
        }
        finally
        {
            foreach ( NetworkConnection c in clients )
            {
                c.Dispose( );
            }
        }
    }

    /// <summary>
    ///   Clients can reach the server through IPv4, IPv6 and "localhost", and connecting
    ///   is quick. (With an IPv4-only server, "localhost" first tries IPv6, which on
    ///   Windows takes about 2 seconds to be refused.)
    /// </summary>
    [TestMethod]
    public void StartServer_AcceptsIPv4IPv6AndLocalhost_Quickly( )
    {
        int port = FreePort( );
        Server.StartServer( EchoUntilDisconnect, port );

        List<string> hosts = new( ) { "127.0.0.1", "localhost" };
        if ( Socket.OSSupportsIPv6 )
        {
            hosts.Add( "::1" );
        }

        foreach ( string host in hosts )
        {
            using NetworkConnection client = new( );
            System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew( );
            client.Connect( host, port );
            timer.Stop( );

            Assert.IsLessThan( 1000, timer.ElapsedMilliseconds, $"connecting to {host} took {timer.ElapsedMilliseconds} ms" );
            client.Send( host );
            Assert.AreEqual( host, ReadLineWithin( client ) );
        }
    }

    /// <summary> Starting a second server on a port that is in use is reported to the caller. </summary>
    [TestMethod]
    public void StartServer_PortInUse_ThrowsSocketException( )
    {
        int port = FreePort( );
        Server.StartServer( _ => { }, port );

        Assert.Throws<SocketException>( ( ) => Server.StartServer( _ => { }, port ) );
    }

    /// <summary>
    ///   Test handler: send every received line straight back until the client leaves.
    /// </summary>
    /// <param name="connection"> The client connection. </param>
    private static void EchoUntilDisconnect( NetworkConnection connection )
    {
        try
        {
            while ( true )
            {
                connection.Send( connection.ReadLine( ) );
            }
        }
        catch ( InvalidOperationException )
        {
            connection.Disconnect( );
        }
    }
}
