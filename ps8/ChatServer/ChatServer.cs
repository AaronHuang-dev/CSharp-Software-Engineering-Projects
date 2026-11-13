// <copyright file="ChatServer.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Runtime.CompilerServices;
using Networking;

[assembly: InternalsVisibleTo( "ChatServerTests" )]

// ReSharper disable once CheckNamespace
namespace Chatting;

/// <summary>
///   A chat server. The first message a client sends is its name; every later
///   message is broadcast to all named clients as "name: message".
///   <para>
///     Race-condition strategy: every access to <see cref="Clients"/> (add, remove, and
///     the whole broadcast loop) happens while holding <see cref="ClientsLock"/>. This
///     (1) keeps the list consistent while threads join and leave, (2) prevents two
///     broadcasts from writing to the same client at the same time, and (3) makes every
///     client receive the messages in the same order.
///   </para>
/// </summary>
public abstract class ChatServer
{
    /// <summary>
    ///   The port clients connect to.
    /// </summary>
    private const int Port = 11_000;

    /// <summary>
    ///   Separates the sender's name from the message in a broadcast.
    /// </summary>
    private const string NameSeparator = ": ";

    /// <summary>
    ///   Protects <see cref="Clients"/>. See the class comment.
    /// </summary>
    private static readonly object ClientsLock = new( );

    /// <summary>
    ///   Every client that has sent its name and has not yet disconnected.
    ///   Only touch this while holding <see cref="ClientsLock"/>.
    /// </summary>
    private static readonly List<NetworkConnection> Clients = new( );

    /// <summary>
    ///   The main program.
    /// </summary>
    private static void Main( string[] _ )
    {
        Server.StartServer( HandleConnect, Port );
        Console.WriteLine( $"Chat server listening on port {Port}. Press Enter to stop." );
        Console.Read(); // don't stop the program.
    }

    /// <summary>
    ///   <pre>
    ///     When a new connection is established, read the client's name, then
    ///     broadcast each following message until the client disconnects.
    ///   </pre>
    ///   Runs on its own thread (one per client), started by <see cref="Server.StartServer"/>.
    /// </summary>
    /// <param name="connection"> The newly connected client. </param>
    internal static void HandleConnect( NetworkConnection connection )
    {
        try
        {
            // The first message is the name; it is not broadcast.
            // The name is a local variable, so each client's thread has its own copy.
            string name = connection.ReadLine( );

            lock ( ClientsLock )
            {
                Clients.Add( connection );
            }

            // handle all messages until disconnect.
            while ( true )
            {
                string message = connection.ReadLine( );
                Broadcast( name + NameSeparator + message );
            }
        }
        catch ( InvalidOperationException )
        {
            // ReadLine throws once the client disconnects; fall through to clean up.
        }
        finally
        {
            // Remove under the lock first, so no broadcast can be using this
            // connection when it is disposed below.
            lock ( ClientsLock )
            {
                Clients.Remove( connection );
            }

            connection.Disconnect( );
        }
    }

    /// <summary>
    ///   Send <paramref name="message"/> to every named client, including the sender
    ///   (the chat client only displays messages it receives from the server).
    /// </summary>
    /// <param name="message"> The text to send, already prefixed with the sender's name. </param>
    private static void Broadcast( string message )
    {
        lock ( ClientsLock )
        {
            foreach ( NetworkConnection client in Clients )
            {
                try
                {
                    client.Send( message );
                }
                catch ( InvalidOperationException )
                {
                    // That client just disconnected. Its own thread notices when its
                    // ReadLine fails and removes it, so we must not modify the list here
                    // (and must keep sending to everyone else).
                }
            }
        }
    }
}
