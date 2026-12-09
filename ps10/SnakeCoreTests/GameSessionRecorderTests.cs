using SnakeCore.Controllers;
using SnakeCore.Database;
using SnakeCore.Models;

namespace SnakeCoreTests;

/// <summary>Tests recording decisions without a database or VPN.</summary>
[TestClass]
public sealed class GameSessionRecorderTests
{
    private sealed class FakeRepository : IGameRepository
    {
        public readonly List<(string Operation, uint Game, int Player, int Score, string? Name, DateTime Time)> Calls = new();
        public uint StartGame(DateTime startTime)
        {
            Calls.Add(("start", 42, 0, 0, null, startTime));
            return 42;
        }
        public void AddPlayer(uint gameId, int playerId, string name, int maxScore, DateTime enterTime) =>
            Calls.Add(("insert", gameId, playerId, maxScore, name, enterTime));
        public void UpdateMaxScore(uint gameId, int playerId, int maxScore) =>
            Calls.Add(("score", gameId, playerId, maxScore, null, default));
        public void LeavePlayer(uint gameId, int playerId, DateTime leaveTime) =>
            Calls.Add(("leave", gameId, playerId, 0, null, leaveTime));
        public void EndGame(uint gameId, DateTime endTime) =>
            Calls.Add(("end", gameId, 0, 0, null, endTime));
    }

    private static Snake Sample()
    {
        Assert.IsTrue(ProtocolParser.TryParse(ProtocolParserTests.SnakeLine, out var update));
        return (Snake)update!;
    }

    /// <summary>Verifies FIFO order, original name and timestamps, maximum score and finalization.</summary>
    [TestMethod]
    public async Task RecordsChangesInOrderAndNeverWritesAfterEnd()
    {
        var repository = new FakeRepository();
        var queue = new DatabaseWriteQueue();
        var errors = new List<string>();
        var recorder = new GameSessionRecorder(repository, queue, errors.Add);
        var start = new DateTime(2026, 12, 8, 12, 0, 0);
        var snake = Sample() with { Name = "O'Brien; 雪", Score = 2 };
        recorder.Start(start);
        recorder.Observe(snake, start.AddSeconds(1));
        recorder.Observe(snake, start.AddSeconds(2));
        recorder.Observe(snake with { Score = 9 }, start.AddSeconds(3));
        recorder.Observe(snake with { Score = 0, Died = true }, start.AddSeconds(4));
        recorder.Observe(snake with { Score = 0, Died = false }, start.AddSeconds(5));
        recorder.Observe(snake with { Score = 3 }, start.AddSeconds(6));
        recorder.Observe(snake with { Score = 10, Disconnected = true }, start.AddSeconds(7));
        recorder.Observe(snake with { Score = 10, Disconnected = true }, start.AddSeconds(8));
        recorder.End(start.AddSeconds(9));
        recorder.End(start.AddSeconds(10));
        recorder.Observe(snake with { ID = 88, Score = 99 }, start.AddSeconds(11));
        recorder.Start(start.AddSeconds(12));
        await queue.CompleteAsync().WaitAsync(TimeSpan.FromSeconds(8));

        Assert.IsEmpty(errors);
        CollectionAssert.AreEqual(new[] { "start", "insert", "score", "score", "leave", "end" },
            repository.Calls.Select(c => c.Operation).ToArray());
        Assert.IsTrue(repository.Calls.All(c => c.Game == 42));
        Assert.AreEqual("O'Brien; 雪", repository.Calls[1].Name);
        Assert.AreEqual(2, repository.Calls[1].Score);
        Assert.AreEqual(9, repository.Calls[2].Score);
        Assert.AreEqual(10, repository.Calls[3].Score);
        Assert.AreEqual(start, repository.Calls[0].Time);
        Assert.AreEqual(start.AddSeconds(1), repository.Calls[1].Time);
        Assert.AreEqual(start.AddSeconds(7), repository.Calls[4].Time);
        Assert.AreEqual(start.AddSeconds(9), repository.Calls[5].Time);
    }

    /// <summary>Verifies no game is inserted if the handshake never completes.</summary>
    [TestMethod]
    public async Task EndBeforeHandshakeWritesNothing()
    {
        var repository = new FakeRepository();
        var queue = new DatabaseWriteQueue();
        var recorder = new GameSessionRecorder(repository, queue, _ => { });
        recorder.End(DateTime.Now);
        recorder.Start(DateTime.Now);
        recorder.Observe(Sample(), DateTime.Now);
        await queue.CompleteAsync().WaitAsync(TimeSpan.FromSeconds(8));
        Assert.IsEmpty(repository.Calls);
    }
}
