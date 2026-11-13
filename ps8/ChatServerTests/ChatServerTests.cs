// <copyright file="ChatServerTests.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using Chatting;
using Networking;
using static NetworkingTests.TestHelpers;

[assembly: DoNotParallelize] // the chat server keeps one shared list of clients

namespace ChatServerTests;

/// <summary>
///   End-to-end tests of the chat server: real TCP connections to a real server
///   running <see cref="ChatServer.HandleConnect"/>.
/// </summary>
[TestClass]
public sealed class ChatServerTests
{
    /// <summary>
    ///   Port of the chat server shared by all tests in this class.
    /// </summary>
    private static int _port;

    /// <summary>
    ///   Clients opened by the current test; disconnected after it.
    /// </summary>
    private readonly List<NetworkConnection> _clients = new( );

    /// <summary>
    ///   Start one chat server for the whole class.
    /// </summary>
    /// <param name="_"> Unused test context. </param>
    [ClassInitialize]
    public static void StartChatServer( TestContext _ )
    {
        _port = FreePort( );
        Server.StartServer( ChatServer.HandleConnect, _port );
    }

    /// <summary>
    ///   Disconnect every client the test opened.
    /// </summary>
    [TestCleanup]
    public void DisconnectClients( )
    {
        foreach ( NetworkConnection client in _clients )
        {
            client.Dispose( );
        }
    }

    /// <summary>
    ///   The first message is the name: it is not broadcast. The next line other
    ///   clients see from the newcomer is a real message, prefixed with that name.
    /// </summary>
    [TestMethod]
    public void FirstMessage_IsName_AndIsNotBroadcast( )
    {
        NetworkConnection alice = Join( "Alice" );

        NetworkConnection bob = Connect( );
        bob.Send( "Bob" );          // name: must NOT reach Alice
        bob.Send( "hi everyone" );  // first real message

        Assert.AreEqual( "Bob: hi everyone", ReadLineWithin( alice ) );
        Assert.AreEqual( "Bob: hi everyone", ReadLineWithin( bob ) );
    }

    /// <summary> A message goes to every client, including the sender. </summary>
    [TestMethod]
    public void Message_ReachesEveryoneIncludingSender( )
    {
        NetworkConnection[] clients = JoinAll( "Ann", "Ben", "Cat" );

        clients[1].Send( "hello" );

        foreach ( NetworkConnection client in clients )
        {
            Assert.AreEqual( "Ben: hello", ReadLineWithin( client ) );
        }
    }

    /// <summary> Each message is labeled with the name of whoever sent it. </summary>
    [TestMethod]
    public void Messages_FromDifferentClients_LabeledWithCorrectNames( )
    {
        NetworkConnection[] clients = JoinAll( "Ann", "Ben", "Cat" );

        clients[0].Send( "one" );
        Assert.AreEqual( "Ann: one", ReadLineWithin( clients[2] ) );
        clients[2].Send( "two" );
        Assert.AreEqual( "Cat: two", ReadLineWithin( clients[2] ) );
        clients[1].Send( "three" );
        Assert.AreEqual( "Ben: three", ReadLineWithin( clients[2] ) );

        foreach ( NetworkConnection client in clients[..2] )
        {
            Assert.AreEqual( "Ann: one", ReadLineWithin( client ) );
            Assert.AreEqual( "Cat: two", ReadLineWithin( client ) );
            Assert.AreEqual( "Ben: three", ReadLineWithin( client ) );
        }
    }

    /// <summary> Unicode names and messages are passed through unchanged. </summary>
    [TestMethod]
    public void UnicodeNameAndMessage_PassedThrough( )
    {
        NetworkConnection ming = Join( "小明" );

        ming.Send( "大家好 👋" );

        Assert.AreEqual( "小明: 大家好 👋", ReadLineWithin( ming ) );
    }

    /// <summary> When one client leaves, the others keep chatting normally. </summary>
    [TestMethod]
    public void ClientLeaves_OthersKeepChatting( )
    {
        NetworkConnection[] clients = JoinAll( "Ann", "Ben", "Cat" );

        clients[1].Disconnect( );
        clients[0].Send( "is Ben gone?" );

        Assert.AreEqual( "Ann: is Ben gone?", ReadLineWithin( clients[0] ) );
        Assert.AreEqual( "Ann: is Ben gone?", ReadLineWithin( clients[2] ) );
    }

    /// <summary> A client that disconnects before sending a name does not disturb anyone. </summary>
    [TestMethod]
    public void ClientLeavesBeforeNaming_ServerStillWorks( )
    {
        NetworkConnection ann = Join( "Ann" );
        NetworkConnection shy = Connect( );
        shy.Disconnect( );

        ann.Send( "still here" );

        Assert.AreEqual( "Ann: still here", ReadLineWithin( ann ) );
    }

    /// <summary> A client that has connected but not named itself yet is not sent chat messages. </summary>
    [TestMethod]
    public void UnnamedClient_DoesNotReceiveMessages_UntilItSendsAName( )
    {
        NetworkConnection ann = Join( "Ann" );
        NetworkConnection late = Connect( );

        ann.Send( "before you joined" );
        Assert.AreEqual( "Ann: before you joined", ReadLineWithin( ann ) );

        late.Send( "Late" );
        late.Send( "ready" );

        // The first thing Late receives is its own message, not Ann's earlier one.
        Assert.AreEqual( "Late: ready", ReadLineWithin( late ) );
    }

    /// <summary>
    ///   Race-condition stress test: many clients send many long messages at the same
    ///   time. Every client must get every message, intact, and all clients must see
    ///   the messages in the same order.
    /// </summary>
    [TestMethod]
    public void ManyClientsSendingAtOnce_EveryoneGetsEverything_IntactAndInSameOrder( )
    {
        const int clientCount = 8;
        const int perClient = 150;
        const int total = clientCount * perClient;
        string padding = new( 'x', 2000 );

        NetworkConnection[] clients = JoinAll( Enumerable.Range( 0, clientCount ).Select( i => $"U{i}" ).ToArray( ) );

        // Start all readers first, so no client's receive buffer fills up.
        List<string>[] received = clients.Select( _ => new List<string>( total ) ).ToArray( );
        Task[] readers = clients.Select( ( client, c ) => OnNewThread( ( ) =>
        {
            for ( int i = 0; i < total; i++ )
            {
                received[c].Add( client.ReadLine( ) );
            }
        } ) ).ToArray( );

        Task[] senders = clients.Select( ( client, c ) => OnNewThread( ( ) =>
        {
            for ( int i = 0; i < perClient; i++ )
            {
                client.Send( $"{i}:{padding}" );
            }
        } ) ).ToArray( );

        Assert.IsTrue( Task.WaitAll( senders, 30_000 ), "senders did not finish" );
        Assert.IsTrue( Task.WaitAll( readers, 30_000 ), "not every client received every message" );

        foreach ( List<string> lines in received )
        {
            CollectionAssert.AreEqual( received[0], lines, "clients saw messages in different orders" );
        }

        // Every line is well formed, nothing is missing or duplicated,
        // and each sender's messages keep their order.
        int[] nextFromSender = new int[clientCount];
        foreach ( string line in received[0] )
        {
            string[] parts = line.Split( ':' );
            Assert.HasCount( 3, parts, "garbled line" );
            Assert.AreEqual( padding, parts[2].TrimStart( ), "garbled line" );
            int sender = int.Parse( parts[0][1..] );
            Assert.AreEqual( nextFromSender[sender]++, int.Parse( parts[1].Trim( ) ), "lost, duplicated or reordered" );
        }

        Assert.IsTrue( nextFromSender.All( n => n == perClient ) );
    }

    /// <summary>
    ///   Race-condition stress test: clients join and leave constantly while others
    ///   are chatting. The server must not crash and the stable clients must still
    ///   receive every message.
    /// </summary>
    [TestMethod]
    public void ClientsJoiningAndLeavingDuringChat_NoCrash_NoLostMessages( )
    {
        const int stableCount = 4;
        const int perClient = 200;
        const int total = stableCount * perClient;
        NetworkConnection[] stable = JoinAll( "S0", "S1", "S2", "S3" );

        List<string>[] received = stable.Select( _ => new List<string>( total ) ).ToArray( );
        Task[] readers = stable.Select( ( client, c ) => OnNewThread( ( ) =>
        {
            for ( int i = 0; i < total; i++ )
            {
                received[c].Add( client.ReadLine( ) );
            }
        } ) ).ToArray( );

        Task churn = OnNewThread( ( ) =>
        {
            for ( int i = 0; i < 60; i++ )
            {
                using NetworkConnection visitor = new( );
                visitor.Connect( "localhost", _port );
                visitor.Send( $"Visitor{i}" ); // a name only: visitors never chat
                Thread.Sleep( i % 3 );
            }
        } );

        Task[] senders = stable.Select( ( client, c ) => OnNewThread( ( ) =>
        {
            for ( int i = 0; i < perClient; i++ )
            {
                client.Send( $"m{i}" );
            }
        } ) ).ToArray( );

        Assert.IsTrue( churn.Wait( 30_000 ) );
        Assert.IsTrue( Task.WaitAll( senders, 30_000 ) );
        Assert.IsTrue( Task.WaitAll( readers, 30_000 ), "a stable client missed messages" );

        foreach ( List<string> lines in received )
        {
            CollectionAssert.AreEqual( received[0], lines );
            Assert.HasCount( total, lines.Distinct( ) );
        }

        // The server is still healthy afterwards.
        NetworkConnection newcomer = Join( "Newcomer" );
        newcomer.Send( "all good?" );
        Assert.AreEqual( "Newcomer: all good?", ReadLineWithin( newcomer ) );
    }

    /// <summary>
    ///   Connect a client (without sending a name). Disconnected after the test.
    /// </summary>
    /// <returns> The connected client. </returns>
    private NetworkConnection Connect( )
    {
        NetworkConnection client = new( );
        _clients.Add( client );
        client.Connect( "localhost", _port );
        return client;
    }

    /// <summary>
    ///   Connect a client, send its name, and wait until the server has registered it.
    ///   To know it is registered, the client sends "ready" and waits to hear it back
    ///   (the server only broadcasts to clients that have a name).
    /// </summary>
    /// <param name="name"> The client's name. </param>
    /// <returns> The registered client. </returns>
    private NetworkConnection Join( string name )
    {
        NetworkConnection client = Connect( );
        client.Send( name );
        client.Send( "ready" );
        Assert.AreEqual( $"{name}: ready", ReadLineWithin( client ) );
        return client;
    }

    /// <summary>
    ///   <see cref="Join"/> several clients one after another. Earlier clients also hear
    ///   each later "ready", so those lines are read off here to leave clean streams.
    /// </summary>
    /// <param name="names"> The names, in join order. </param>
    /// <returns> The clients, in the same order. </returns>
    private NetworkConnection[] JoinAll( params string[] names )
    {
        List<NetworkConnection> joined = new( );
        foreach ( string name in names )
        {
            NetworkConnection newcomer = Join( name );
            foreach ( NetworkConnection earlier in joined )
            {
                Assert.AreEqual( $"{name}: ready", ReadLineWithin( earlier ) );
            }

            joined.Add( newcomer );
        }

        return joined.ToArray( );
    }
}
