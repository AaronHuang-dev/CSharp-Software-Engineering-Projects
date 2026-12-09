// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using SnakeCore.Controllers;
using SnakeCore.Models;

namespace SnakeCoreTests;

/// <summary>Tests world updates, snapshots, transient events and concurrent access.</summary>
[TestClass]
public sealed class WorldTests
{
    private static Snake InitialSnake()
    {
        Assert.IsTrue(ProtocolParser.TryParse(ProtocolParserTests.SnakeLine, out var update));
        return (Snake)update!;
    }
    /// <summary>Verifies stores objects by separate id categories in any order.</summary>
    [TestMethod]
    public void StoresObjectsBySeparateIdCategoriesInAnyOrder()
    {
        var world = new World(0, 1000);
        var food = new Powerup(0, new(0, 150), false);
        var wall = new Wall(0, new(-475, -475), new(475, -475));
        world.Apply(food);
        world.Apply(wall);
        Assert.IsFalse(world.GetSnapshot().Snakes.ContainsKey(0));
        world.Apply(InitialSnake());
        var snapshot = world.GetSnapshot();
        Assert.AreEqual(0, snapshot.PlayerID);
        Assert.AreEqual(1000, snapshot.Size);
        Assert.AreEqual(food, snapshot.Powerups[0]);
        Assert.AreEqual(wall, snapshot.Walls[0]);
        Assert.AreEqual("Alice", snapshot.Snakes[0].Name);
    }
    /// <summary>Verifies complete updates replace previous state and flags.</summary>
    [TestMethod]
    public void CompleteUpdatesReplacePreviousStateAndFlags()
    {
        var world = new World(0, 1000);
        var original = InitialSnake();
        world.Apply(original);
        var before = world.GetSnapshot();
        var updated = original with { Score = 4, Joined = false, Body = original.Body.Add(new(-97, -161)) };
        world.Apply(updated);
        var after = world.GetSnapshot();
        Assert.HasCount(1, after.Snakes);
        Assert.AreEqual(updated with { MaxScore = 4 }, after.Snakes[0]);
        Assert.IsFalse(after.Snakes[0].Joined);
        Assert.IsTrue(before.Snakes[0].Joined);
        Assert.HasCount(2, before.Snakes[0].Body);
        Assert.HasCount(3, after.Snakes[0].Body);
    }
    /// <summary>Verifies death retains snake and event until consumed then respawn replaces it.</summary>
    [TestMethod]
    public void DeathRetainsSnakeAndEventUntilConsumedThenRespawnReplacesIt()
    {
        var world = new World(0, 1000);
        var snake = InitialSnake();
        world.Apply(snake);
        world.Apply(snake with { Died = true, Alive = false, Joined = false });
        world.Apply(snake with { Died = false, Alive = false, Joined = false });
        var snapshot = world.GetSnapshot();
        Assert.IsFalse(snapshot.Snakes[0].Alive);
        Assert.IsFalse(snapshot.Snakes[0].Died);
        Assert.AreEqual(3, snapshot.Snakes[0].Score);
        Assert.AreEqual(new DeathEvent(0, snake.Head), snapshot.DeathEvents.Single());
        Assert.HasCount(1, world.TakeRenderSnapshot().DeathEvents);
        Assert.IsEmpty(world.TakeRenderSnapshot().DeathEvents);
        world.Apply(snake with { Score = 0, Joined = false });
        Assert.IsTrue(world.GetSnapshot().Snakes[0].Alive);
        Assert.AreEqual(0, world.GetSnapshot().Snakes[0].Score);
        Assert.AreEqual(3, world.GetSnapshot().Snakes[0].MaxScore);
    }
    /// <summary>Verifies disconnect and eaten food remove objects even if unknown.</summary>
    [TestMethod]
    public void DisconnectAndEatenFoodRemoveObjectsEvenIfUnknown()
    {
        var world = new World(0, 1000);
        var snake = InitialSnake();
        var food = new Powerup(3, new(10, 20), false);
        world.Apply(snake);
        world.Apply(food);
        world.Apply(food with { Died = true });
        world.Apply(food with { ID = 999, Died = true });
        world.Apply(snake with { Disconnected = true, Alive = false, Died = true, Joined = false });
        world.Apply(snake with { ID = 999, Disconnected = true, Alive = false, Joined = false });
        var snapshot = world.GetSnapshot();
        Assert.IsEmpty(snapshot.Snakes);
        Assert.IsEmpty(snapshot.Powerups);
        Assert.HasCount(1, snapshot.DeathEvents);
    }
    /// <summary>Verifies malformed line does not change world and following valid line works.</summary>
    [TestMethod]
    public void MalformedLineDoesNotChangeWorldAndFollowingValidLineWorks()
    {
        var world = new World(0, 1000);
        foreach (string line in new[] { "{", ProtocolParserTests.SnakeLine, "{\"power\":0}", "{\"power\":3,\"loc\":{\"X\":0,\"Y\":1},\"died\":false}" })
            if (ProtocolParser.TryParse(line, out var update))
            {
                world.Apply(update);
            }
        Assert.HasCount(1, world.GetSnapshot().Snakes);
        Assert.HasCount(1, world.GetSnapshot().Powerups);
    }
    /// <summary>Verifies player events survive join death and leave between render ticks.</summary>
    [TestMethod]
    public void PlayerEventsSurviveJoinDeathAndLeaveBetweenRenderTicks()
    {
        var world = new World(0, 1000);
        var snake = InitialSnake() with { Joined = true };
        world.Apply(snake);
        world.Apply(snake with { Joined = false });
        world.Apply(snake with { Joined = false, Died = true, Alive = false });
        world.Apply(snake with { Joined = false, Died = false, Alive = false, Disconnected = true });
        Assert.IsEmpty(world.GetSnapshot().Snakes);
        var events = world.TakeRenderSnapshot().PlayerEvents;
        CollectionAssert.AreEqual(new[] { PlayerEventKind.Join, PlayerEventKind.Death, PlayerEventKind.Leave },
            events.Select(e => e.Kind).ToArray());
        Assert.IsTrue(events.All(e => e.Name == snake.Name && e.SnakeID == snake.ID));
        Assert.IsEmpty(world.TakeRenderSnapshot().PlayerEvents);
    }
    /// <summary>Verifies concurrent snapshots and updates remain safe.</summary>
    [TestMethod]
    public async Task ConcurrentSnapshotsAndUpdatesRemainSafe()
    {
        var world = new World(0, 1000);
        var snake = InitialSnake();
        using var start = new ManualResetEventSlim(false);
        var writer = Task.Run(() =>
        {
            start.Wait();
            for (int i = 0; i < 1000; i++)
            {
                world.Apply(snake with { Score = i });
                world.Apply(new Powerup(i % 10, new(i, i), false));
            }
        });
        var reader = Task.Run(() =>
        {
            start.Wait();
            for (int i = 0; i < 1000; i++)
            {
                var snapshot = world.GetSnapshot();
                foreach (var pair in snapshot.Powerups)
                {
                    Assert.AreEqual(pair.Key, pair.Value.ID);
                }
                foreach (var pair in snapshot.Snakes)
                {
                    Assert.AreEqual(pair.Key, pair.Value.ID);
                }
            }
        });
        start.Set();
        await Task.WhenAll(writer, reader);
        Assert.AreEqual(999, world.GetSnapshot().Snakes[0].Score);
        Assert.HasCount(10, world.GetSnapshot().Powerups);
    }
}
