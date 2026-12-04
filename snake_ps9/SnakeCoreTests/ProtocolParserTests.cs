// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using SnakeCore.Controllers;
using SnakeCore.Models;

namespace SnakeCoreTests;

/// <summary>Tests valid and malformed server protocol messages.</summary>
[TestClass]
public sealed class ProtocolParserTests
{
    internal const string SnakeLine = """
        {"snake":0,"body":[{"X":22,"Y":-158},{"X":-97,"Y":-158}],"dir":{"X":-1,"Y":0},"name":"Alice","score":3,"died":false,"alive":true,"dc":false,"join":true}
        """;
    /// <summary>Verifies snake preserves tail head and all fields.</summary>
    [TestMethod]
    public void SnakePreservesTailHeadAndAllFields()
    {
        Assert.IsTrue(ProtocolParser.TryParse(SnakeLine, out var update));
        var snake = (Snake)update!;
        Assert.AreEqual(0, snake.ID);
        Assert.AreEqual(new Vector2D(22, -158), snake.Tail);
        Assert.AreEqual(new Vector2D(-97, -158), snake.Head);
        Assert.AreEqual(new Vector2D(-1, 0), snake.Direction);
        Assert.AreEqual("Alice", snake.Name);
        Assert.AreEqual(3, snake.Score);
        Assert.IsFalse(snake.Died);
        Assert.IsTrue(snake.Alive);
        Assert.IsFalse(snake.Disconnected);
        Assert.IsTrue(snake.Joined);
    }
    /// <summary>Verifies death and disconnect flags are read from each line.</summary>
    [TestMethod]
    public void DeathAndDisconnectFlagsAreReadFromEachLine()
    {
        var line = SnakeLine.Replace("\"died\":false", "\"died\":true")
            .Replace("\"alive\":true", "\"alive\":false")
            .Replace("\"dc\":false", "\"dc\":true")
            .Replace("\"join\":true", "\"join\":false");
        Assert.IsTrue(ProtocolParser.TryParse(line, out var update));
        var snake = (Snake)update!;
        Assert.IsTrue(snake.Died);
        Assert.IsTrue(snake.Disconnected);
        Assert.IsFalse(snake.Alive);
        Assert.IsFalse(snake.Joined);
        Assert.IsTrue(ProtocolParser.TryParse(SnakeLine, out var next));
        Assert.IsFalse(((Snake)next!).Died);
        Assert.IsFalse(((Snake)next!).Disconnected);
    }
    /// <summary>Verifies wall allows reverse endpoints and unknown fields.</summary>
    [TestMethod]
    public void WallAllowsReverseEndpointsAndUnknownFields()
    {
        Assert.IsTrue(ProtocolParser.TryParse("""
            {"p2":{"Y":-975,"X":975},"extra":42,"wall":7,"p1":{"X":975,"Y":975}}
            """, out var update));
        Assert.AreEqual(new Wall(7, new(975, 975), new(975, -975)), update);
    }
    /// <summary>Verifies powerup accepts fractional coordinates and death.</summary>
    [TestMethod]
    public void PowerupAcceptsFractionalCoordinatesAndDeath()
    {
        Assert.IsTrue(ProtocolParser.TryParse("""
            {"power":3,"loc":{"X":212.25,"Y":-170.5},"died":true}
            """, out var update));
        Assert.AreEqual(new Powerup(3, new(212.25, -170.5), true), update);
    }
    /// <summary>Verifies malformed or unknown line is rejected.</summary>
    /// <param name="line">Malformed or unsupported test input.</param>
    [TestMethod]
    [DataRow((string?)null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("{")]
    [DataRow("null")]
    [DataRow("1000")]
    [DataRow("[]")]
    [DataRow("{\"unknown\":1}")]
    [DataRow("{\"wall\":0,\"snake\":0}")]
    [DataRow("{\"power\":-1,\"loc\":{\"X\":1,\"Y\":2},\"died\":false}")]
    [DataRow("{\"power\":0,\"loc\":{\"x\":1,\"Y\":2},\"died\":false}")]
    [DataRow("{\"power\":0,\"loc\":{\"X\":1},\"died\":false}")]
    [DataRow("{\"power\":0,\"loc\":{\"X\":1e999,\"Y\":2},\"died\":false}")]
    [DataRow("{\"power\":0,\"loc\":{\"X\":1,\"Y\":2},\"died\":\"false\"}")]
    [DataRow("{\"power\":2147483648,\"loc\":{\"X\":1,\"Y\":2},\"died\":false}")]
    [DataRow("{\"wall\":0,\"p1\":null}")]
    [DataRow("{\"snake\":0,\"body\":[]}")]
    public void MalformedOrUnknownLineIsRejected(string? line)
    {
        Assert.IsFalse(ProtocolParser.TryParse(line, out var update));
        Assert.IsNull(update);
    }
    /// <summary>Verifies snake missing required flag is rejected.</summary>
    [TestMethod]
    public void SnakeMissingRequiredFlagIsRejected()
    {
        Assert.IsFalse(ProtocolParser.TryParse(SnakeLine.Replace(",\"join\":true", ""), out _));
    }
    /// <summary>Verifies handshake uses plain integers.</summary>
    [TestMethod]
    public void HandshakeUsesPlainIntegers()
    {
        Assert.IsTrue(ProtocolParser.TryParsePlayerID("0", out int id));
        Assert.AreEqual(0, id);
        Assert.IsTrue(ProtocolParser.TryParseWorldSize("1000", out int size));
        Assert.AreEqual(1000, size);
        Assert.IsFalse(ProtocolParser.TryParsePlayerID("-1", out _));
        Assert.IsFalse(ProtocolParser.TryParseWorldSize("0", out _));
        Assert.IsFalse(ProtocolParser.TryParsePlayerID("{}", out _));
        Assert.IsFalse(ProtocolParser.TryParseWorldSize("", out _));
    }
}
