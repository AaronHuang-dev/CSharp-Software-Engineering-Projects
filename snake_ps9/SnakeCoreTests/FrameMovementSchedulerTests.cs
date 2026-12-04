// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using SnakeCore.Controllers;
using SnakeCore.Models;

namespace SnakeCoreTests;

/// <summary>Tests frame inference and newest-command scheduling.</summary>
[TestClass]
public sealed class FrameMovementSchedulerTests
{
    private static Snake SnakeWithId(int id)
    {
        ProtocolParser.TryParse(ProtocolParserTests.SnakeLine, out var update);
        return ((Snake)update!) with { ID = id };
    }
    /// <summary>Verifies waits for snake and keeps newest waiting command.</summary>
    [TestMethod]
    public void WaitsForSnakeAndKeepsNewestWaitingCommand()
    {
        var scheduler = new FrameMovementScheduler();
        scheduler.Offer("up");
        scheduler.Offer("left");
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsTrue(scheduler.TryTake(out var command));
        Assert.AreEqual("left", command);
    }
    /// <summary>Verifies ascending ids are not boundaries and two resets are required.</summary>
    [TestMethod]
    public void AscendingIdsAreNotBoundariesAndTwoResetsAreRequired()
    {
        var scheduler = new FrameMovementScheduler();
        scheduler.Observe(SnakeWithId(0));
        scheduler.Offer("up");
        Assert.IsTrue(scheduler.TryTake(out _));
        scheduler.CompleteSend();
        scheduler.Offer("left");
        scheduler.Observe(SnakeWithId(1));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Offer("right");
        scheduler.Observe(SnakeWithId(1));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsTrue(scheduler.TryTake(out var command));
        Assert.AreEqual("right", command);
    }
    /// <summary>Verifies powerup to snake detects boundary even when id increases.</summary>
    [TestMethod]
    public void PowerupToSnakeDetectsBoundaryEvenWhenIdIncreases()
    {
        var scheduler = new FrameMovementScheduler();
        scheduler.Observe(SnakeWithId(0));
        scheduler.Offer("up");
        Assert.IsTrue(scheduler.TryTake(out _));
        scheduler.CompleteSend();
        scheduler.Offer("left");
        scheduler.Observe(new Powerup(0, new Vector2D(1, 2), false));
        scheduler.Observe(new Powerup(1, new Vector2D(1, 2), false));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Observe(SnakeWithId(3));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Observe(new Powerup(1, new Vector2D(1, 2), false));
        scheduler.Observe(SnakeWithId(4));
        Assert.IsTrue(scheduler.TryTake(out _));
    }
    /// <summary>Verifies boundaries during write do not count and single snake works without food.</summary>
    [TestMethod]
    public void BoundariesDuringWriteDoNotCountAndSingleSnakeWorksWithoutFood()
    {
        var scheduler = new FrameMovementScheduler();
        scheduler.Observe(SnakeWithId(0));
        scheduler.Offer("up");
        Assert.IsTrue(scheduler.TryTake(out _));
        scheduler.Offer("left");
        scheduler.Observe(SnakeWithId(0));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.CompleteSend();
        scheduler.Observe(SnakeWithId(0));
        Assert.IsFalse(scheduler.TryTake(out _));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsTrue(scheduler.TryTake(out _));
        scheduler.CompleteSend();
        scheduler.Observe(SnakeWithId(0));
        scheduler.Observe(SnakeWithId(0));
        Assert.IsFalse(scheduler.TryTake(out _));
    }
}
