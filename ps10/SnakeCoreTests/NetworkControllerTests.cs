// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Networking;
using SnakeCore.Controllers;
using SnakeCore.Database;

namespace SnakeCoreTests;

/// <summary>Exercises connection behavior with a loopback TCP server.</summary>
[TestClass]
public sealed class NetworkControllerTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(8);

    // Test-only loopback listener; all accepted socket reads/writes use the PS8 wrapper.
    private sealed class FakeServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        /// <summary>Starts the loopback listener.</summary>
        public FakeServer() => listener.Start();
        /// <summary>Returns the assigned loopback port.</summary>
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        /// <summary>Accepts one connection and wraps it in PS8 Networking.</summary>
        public async Task<NetworkConnection> AcceptAsync() =>
            new(await listener.AcceptTcpClientAsync().WaitAsync(Deadline));
        /// <summary>Stops the test listener.</summary>
        public void Dispose() => listener.Stop();
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.IsTrue(watch.Elapsed < Deadline, "Timed out waiting for controller state.");
            await Task.Delay(10);
        }
    }

    private static Task<string> ReadAsync(NetworkConnection peer) =>
        Task.Run(peer.ReadLine).WaitAsync(Deadline);
    /// <summary>Verifies handshake updates world and sends movement.</summary>
    [TestMethod]
    public async Task HandshakeUpdatesWorldAndSendsMovement()
    {
        using var server = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
        using var peer = await server.AcceptAsync();
        Assert.AreEqual("Alice", await ReadAsync(peer));
        Assert.AreEqual(ConnectionStatus.Connecting, controller.GetStatus().Status);
        Assert.IsFalse(controller.SendMovement(MovementCommand.Up));
        peer.Send("0");
        peer.Send("1000");
        peer.Send("{\"wall\":0,\"p1\":{\"X\":-475,\"Y\":-475},\"p2\":{\"X\":475,\"Y\":-475}}");
        peer.Send("not JSON");
        peer.Send(ProtocolParserTests.SnakeLine);
        peer.Send("{\"power\":2,\"loc\":{\"X\":1,\"Y\":2},\"died\":false}");
        await WaitFor(() => controller.GetSnapshot()?.Powerups.ContainsKey(2) == true);
        var snapshot = controller.GetSnapshot()!;
        Assert.AreEqual(ConnectionStatus.Connected, controller.GetStatus().Status);
        Assert.AreEqual(0, snapshot.PlayerID);
        Assert.AreEqual(1000, snapshot.Size);
        Assert.HasCount(1, snapshot.Walls);
        Assert.AreEqual("Alice", snapshot.Snakes[0].Name);
        Assert.IsTrue(controller.SendMovement(MovementCommand.Up));
        Assert.AreEqual("{\"moving\":\"up\"}", await ReadAsync(peer));
        Assert.IsTrue(controller.SendMovement(MovementCommand.Left));
        Assert.IsTrue(controller.SendMovement(MovementCommand.Right));
        // Supply successive frames until the send worker has completed its spacing window.
        var nextCommand = ReadAsync(peer);
        for (int i = 0; i < 100 && !nextCommand.IsCompleted; i++)
        {
            peer.Send(ProtocolParserTests.SnakeLine);
            await Task.Delay(20);
        }
        Assert.AreEqual("{\"moving\":\"right\"}", await nextCommand);
    }
    /// <summary>Verifies invalid handshake reports error.</summary>
    /// <param name="id">First handshake test line.</param>
    /// <param name="size">Second handshake test line.</param>
    /// <param name="expected">Expected status message fragment.</param>
    [TestMethod]
    [DataRow("oops", "1000", "player ID")]
    [DataRow("-1", "1000", "player ID")]
    [DataRow("0", "oops", "world size")]
    [DataRow("0", "0", "world size")]
    public async Task InvalidHandshakeReportsError(string id, string size, string expected)
    {
        using var server = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
        using var peer = await server.AcceptAsync();
        Assert.AreEqual("Alice", await ReadAsync(peer));
        peer.Send(id + "\n" + size);
        await WaitFor(() => controller.GetStatus().Status == ConnectionStatus.Disconnected);
        StringAssert.Contains(controller.GetStatus().Message, expected);
        Assert.IsNull(controller.GetSnapshot());
    }
    /// <summary>Verifies disconnect while waiting for handshake does not block.</summary>
    [TestMethod]
    public async Task DisconnectWhileWaitingForHandshakeDoesNotBlock()
    {
        using var server = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
        using var peer = await server.AcceptAsync();
        Assert.AreEqual("Alice", await ReadAsync(peer));
        // Server never sends either handshake number.
        await Task.Run(controller.Disconnect).WaitAsync(TimeSpan.FromSeconds(2));
        Assert.AreEqual(ConnectionStatus.Disconnected, controller.GetStatus().Status);
        Assert.IsNull(controller.GetSnapshot());
        Assert.IsFalse(controller.SendMovement(MovementCommand.Right));
        try
        {
            await ReadAsync(peer);
            Assert.Fail("Expected the old socket to close.");
        }
        catch (InvalidOperationException) { }
    }
    /// <summary>Verifies old session cannot overwrite new world or status.</summary>
    [TestMethod]
    public async Task OldSessionCannotOverwriteNewWorldOrStatus()
    {
        using var first = new FakeServer();
        using var second = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", first.Port, "Old"));
        using var oldPeer = await first.AcceptAsync();
        Assert.AreEqual("Old", await ReadAsync(oldPeer));
        oldPeer.Send("0"); // Old receiver is waiting for size.
        controller.Disconnect();
        Assert.IsTrue(controller.Connect("127.0.0.1", second.Port, "New"));
        using var newPeer = await second.AcceptAsync();
        Assert.AreEqual("New", await ReadAsync(newPeer));
        newPeer.Send("5\n2000");
        newPeer.Send("{\"power\":9,\"loc\":{\"X\":1,\"Y\":2},\"died\":false}");
        await WaitFor(() => controller.GetSnapshot()?.Powerups.ContainsKey(9) == true);
        try { oldPeer.Send("broken size"); } catch (InvalidOperationException) { }
        oldPeer.Disconnect();
        // Verify current connection remains usable after the old socket closes.
        newPeer.Send(ProtocolParserTests.SnakeLine.Replace("\"snake\":0", "\"snake\":5"));
        await WaitFor(() => controller.GetSnapshot()?.Snakes.ContainsKey(5) == true);
        Assert.IsTrue(controller.SendMovement(MovementCommand.Down));
        Assert.AreEqual("{\"moving\":\"down\"}", await ReadAsync(newPeer));
        newPeer.Send("{\"power\":10,\"loc\":{\"X\":3,\"Y\":4},\"died\":false}");
        await WaitFor(() => controller.GetSnapshot()?.Powerups.ContainsKey(10) == true);
        Assert.AreEqual(5, controller.GetSnapshot()!.PlayerID);
        Assert.AreEqual(2000, controller.GetSnapshot()!.Size);
        Assert.AreEqual(ConnectionStatus.Connected, controller.GetStatus().Status);
    }
    /// <summary>Verifies remote disconnect publishes error.</summary>
    [TestMethod]
    public async Task RemoteDisconnectPublishesError()
    {
        using var server = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
        using var peer = await server.AcceptAsync();
        Assert.AreEqual("Alice", await ReadAsync(peer));
        peer.Send("0\n1000");
        await WaitFor(() => controller.GetStatus().Status == ConnectionStatus.Connected);
        peer.Disconnect();
        await WaitFor(() => controller.GetStatus().Status == ConnectionStatus.Disconnected);
        StringAssert.Contains(controller.GetStatus().Message, "Receive failed");
        Assert.IsFalse(controller.SendMovement(MovementCommand.Up));
    }
    /// <summary>Verifies immediate disconnect and reconnect does not wait for old connect.</summary>
    [TestMethod]
    public async Task ImmediateDisconnectAndReconnectDoesNotWaitForOldConnect()
    {
        using var first = new FakeServer();
        using var second = new FakeServer();
        using var controller = new NetworkController();
        Assert.IsTrue(controller.Connect("127.0.0.1", first.Port, "Old"));
        await Task.Run(controller.Disconnect).WaitAsync(TimeSpan.FromSeconds(2));
        Assert.IsTrue(controller.Connect("127.0.0.1", second.Port, "New"));
        using var peer = await second.AcceptAsync();
        Assert.AreEqual("New", await ReadAsync(peer));
        peer.Send("7\n1000");
        await WaitFor(() => controller.GetStatus().Status == ConnectionStatus.Connected);
        Assert.AreEqual(7, controller.GetSnapshot()!.PlayerID);
    }
    private sealed class FailingRepository : IGameRepository
    {
        public readonly TaskCompletionSource<bool> Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public readonly TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public uint StartGame(DateTime startTime)
        {
            Entered.TrySetResult(true);
            Release.Task.WaitAsync(Deadline).GetAwaiter().GetResult();
            throw new InvalidOperationException("Simulated database failure.");
        }
        public void AddPlayer(uint gameId, int playerId, string name, int maxScore, DateTime enterTime) =>
            throw new InvalidOperationException("No game ID was generated.");
        public void UpdateMaxScore(uint gameId, int playerId, int maxScore) =>
            throw new InvalidOperationException("No game ID was generated.");
        public void LeavePlayer(uint gameId, int playerId, DateTime leaveTime) =>
            throw new InvalidOperationException("No game ID was generated.");
        public void EndGame(uint gameId, DateTime endTime) =>
            throw new InvalidOperationException("No game ID was generated.");
    }

    /// <summary>Verifies the game continues while SQL is blocked and after SQL fails.</summary>
    [TestMethod]
    public async Task DatabaseFailureDoesNotInterruptGame()
    {
        using var server = new FakeServer();
        var repository = new FailingRepository();
        using var controller = new NetworkController(repository);
        try
        {
            Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
            using var peer = await server.AcceptAsync();
            Assert.AreEqual("Alice", await ReadAsync(peer));
            peer.Send("0\n1000");
            await repository.Entered.Task.WaitAsync(Deadline);
            peer.Send(ProtocolParserTests.SnakeLine);
            await WaitFor(() => controller.GetSnapshot()?.Snakes.ContainsKey(0) == true);
            Assert.IsTrue(controller.SendMovement(MovementCommand.Up));
            Assert.AreEqual("{\"moving\":\"up\"}", await ReadAsync(peer));
            repository.Release.TrySetResult(true);
            await WaitFor(() => controller.GetStatus().Message.Contains("Database recording failed"));
            peer.Send(ProtocolParserTests.SnakeLine.Replace("\"score\":3", "\"score\":7"));
            await WaitFor(() => controller.GetSnapshot()?.Snakes[0].Score == 7);
            Assert.AreEqual(ConnectionStatus.Connected, controller.GetStatus().Status);
            Assert.AreEqual(7, controller.GetSnapshot()!.Snakes[0].MaxScore);
            controller.Disconnect();
        }
        finally
        {
            repository.Release.TrySetResult(true);
            controller.Dispose();
            await controller.WaitForDatabaseWritesAsync().WaitAsync(Deadline);
        }
    }
    private sealed class LifecycleRepository : IGameRepository
    {
        public readonly List<string> Calls = new();
        public uint StartGame(DateTime startTime)
        {
            Calls.Add("start");
            return 1;
        }
        public void AddPlayer(uint gameId, int playerId, string name, int maxScore, DateTime enterTime) => Calls.Add("player");
        public void UpdateMaxScore(uint gameId, int playerId, int maxScore) => Calls.Add("score");
        public void LeavePlayer(uint gameId, int playerId, DateTime leaveTime) => Calls.Add("leave");
        public void EndGame(uint gameId, DateTime endTime) => Calls.Add("end");
    }

    /// <summary>Verifies manual disconnect, remote EOF and component-controller disposal finalize once.</summary>
    [TestMethod]
    [DataRow("manual")]
    [DataRow("remote")]
    [DataRow("dispose")]
    public async Task GameFinalizesOnceForEachTerminationPath(string termination)
    {
        using var server = new FakeServer();
        var repository = new LifecycleRepository();
        using var controller = new NetworkController(repository);
        Assert.IsTrue(controller.Connect("127.0.0.1", server.Port, "Alice"));
        using var peer = await server.AcceptAsync();
        Assert.AreEqual("Alice", await ReadAsync(peer));
        peer.Send("0\n1000");
        peer.Send(ProtocolParserTests.SnakeLine);
        await WaitFor(() => controller.GetSnapshot()?.Snakes.ContainsKey(0) == true);
        switch (termination)
        {
            case "manual": controller.Disconnect(); break;
            case "remote": peer.Disconnect(); break;
            case "dispose": controller.Dispose(); break;
        }
        await WaitFor(() => controller.GetStatus().Status == ConnectionStatus.Disconnected);
        controller.Dispose();
        await controller.WaitForDatabaseWritesAsync().WaitAsync(Deadline);
        CollectionAssert.AreEqual(new[] { "start", "player", "end" }, repository.Calls.ToArray());
    }
}
