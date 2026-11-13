// <copyright file="TestHelpers.cs" company="UofU-CS3500">
// Copyright (c) 2025 UofU-CS3500. All rights reserved.
// </copyright>

using System.Net;
using System.Net.Sockets;
using Networking;

namespace NetworkingTests;

/// <summary>
///   Shared helpers for the networking and chat server tests. Every blocking call
///   has a time limit, so a bug makes a test fail instead of hanging forever.
/// </summary>
internal static class TestHelpers
{
    /// <summary>
    ///   Default time limit for a single network operation in a test.
    /// </summary>
    public const int DefaultTimeoutMs = 5000;

    /// <summary>
    ///   Run <paramref name="action"/> on its own dedicated thread.
    ///   <para>
    ///     Tests block on sockets a lot. Task.Run would put that blocking work on the
    ///     shared thread pool, which can run out of threads (especially when tests run in
    ///     parallel) so that work waits to even start and a test times out for no real reason.
    ///   </para>
    /// </summary>
    /// <param name="action"> The work to do. </param>
    /// <returns> A task that completes when the work is done. </returns>
    public static Task OnNewThread( Action action )
    {
        return Task.Factory.StartNew( action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default );
    }

    /// <summary>
    ///   Run <paramref name="function"/> on its own dedicated thread. See <see cref="OnNewThread(Action)"/>.
    /// </summary>
    /// <typeparam name="T"> The result type. </typeparam>
    /// <param name="function"> The work to do. </param>
    /// <returns> A task holding the result. </returns>
    public static Task<T> OnNewThread<T>( Func<T> function )
    {
        return Task.Factory.StartNew( function, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default );
    }

    /// <summary>
    ///   Ask the operating system for a port that is currently free.
    /// </summary>
    /// <returns> A free TCP port number. </returns>
    public static int FreePort( )
    {
        TcpListener probe = new( IPAddress.Loopback, 0 );
        probe.Start( );
        int port = ( (IPEndPoint) probe.LocalEndpoint ).Port;
        probe.Stop( );
        return port;
    }

    /// <summary>
    ///   Read one line, failing the test if nothing arrives in time.
    /// </summary>
    /// <param name="connection"> The connection to read from. </param>
    /// <param name="timeoutMs"> How long to wait. </param>
    /// <returns> The line that was read. </returns>
    public static string ReadLineWithin( NetworkConnection connection, int timeoutMs = DefaultTimeoutMs )
    {
        Task<string> read = OnNewThread( connection.ReadLine );
        if ( !read.Wait( timeoutMs ) )
        {
            Assert.Fail( $"No message arrived within {timeoutMs} ms." );
        }

        return read.Result;
    }

    /// <summary>
    ///   Wait for a condition to become true, failing the test if it does not in time.
    /// </summary>
    /// <param name="condition"> The condition to poll. </param>
    /// <param name="what"> Description used in the failure message. </param>
    /// <param name="timeoutMs"> How long to wait. </param>
    public static void WaitUntil( Func<bool> condition, string what, int timeoutMs = DefaultTimeoutMs )
    {
        if ( !SpinWait.SpinUntil( condition, timeoutMs ) )
        {
            Assert.Fail( $"Timed out waiting for: {what}" );
        }
    }

    /// <summary>
    ///   Run <paramref name="action"/> on a new thread and fail if it does not finish in time.
    ///   Exceptions thrown by the action are rethrown on the test thread.
    /// </summary>
    /// <param name="action"> The work to do. </param>
    /// <param name="what"> Description used in the failure message. </param>
    /// <param name="timeoutMs"> How long to wait. </param>
    public static void FinishesWithin( Action action, string what, int timeoutMs = DefaultTimeoutMs )
    {
        Task task = OnNewThread( action );
        if ( !task.Wait( timeoutMs ) )
        {
            Assert.Fail( $"Did not finish within {timeoutMs} ms: {what}" );
        }
    }
}
