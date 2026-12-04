// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using SnakeCore.Models;

namespace SnakeCore.Controllers;

/// <summary>Parses individual, newline-delimited server messages independently of networking.</summary>
public static class ProtocolParser
{
    private const int MinimumBodyVertices = 2;
    /// <summary>Validates a non-negative handshake player ID.</summary>
    /// <param name="line">First handshake line.</param>
    /// <param name="id">Parsed player identifier.</param>
    /// <returns>True if the line contains a valid player identifier.</returns>
    public static bool TryParsePlayerID(string? line, out int id) =>
        int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id >= 0;
    /// <summary>Validates a positive handshake world size.</summary>
    /// <param name="line">Second handshake line.</param>
    /// <param name="size">Parsed world side length.</param>
    /// <returns>True if the line contains a valid positive size.</returns>
    public static bool TryParseWorldSize(string? line, out int size) =>
        int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out size) && size > 0;

    /// <summary>Rejects malformed or unrecognized object lines without throwing.</summary>
    /// <param name="line">One server object line.</param>
    /// <param name="update">Parsed object, or null on failure.</param>
    /// <returns>True if the object was recognized and valid.</returns>
    public static bool TryParse(string? line, [NotNullWhen(true)] out IWorldObject? update)
    {
        update = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            bool wall = root.TryGetProperty("wall", out _);
            bool snake = root.TryGetProperty("snake", out _);
            bool power = root.TryGetProperty("power", out _);
            if ((wall ? 1 : 0) + (snake ? 1 : 0) + (power ? 1 : 0) != 1)
            {
                return false;
            }

            if (wall)
                update = new Wall(ReadId(root, "wall"), ReadPoint(root.GetProperty("p1")),
                    ReadPoint(root.GetProperty("p2")));
            else if (snake)
            {
                update = ReadSnake(root);
            }
            else
                update = new Powerup(ReadId(root, "power"), ReadPoint(root.GetProperty("loc")),
                    root.GetProperty("died").GetBoolean());

            return true;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException
            or KeyNotFoundException or FormatException)
        {
            update = null;
            return false;
        }
    }

    private static int ReadId(JsonElement element, string key)
    {
        int id = element.GetProperty(key).GetInt32();
        if (id < 0)
        {
            throw new FormatException("Object ID cannot be negative.");
        }
        return id;
    }

    private static Vector2D ReadPoint(JsonElement element)
    {
        double x = element.GetProperty("X").GetDouble();
        double y = element.GetProperty("Y").GetDouble();
        if (!double.IsFinite(x) || !double.IsFinite(y))
        {
            throw new FormatException("Coordinates must be finite.");
        }
        return new Vector2D(x, y);
    }

    private static Snake ReadSnake(JsonElement root)
    {
        var body = root.GetProperty("body").EnumerateArray()
            .Select(ReadPoint).ToImmutableArray();
        if (body.Length < MinimumBodyVertices)
        {
            throw new FormatException("A snake must have at least two vertices.");
        }
        string name = root.GetProperty("name").GetString()
            ?? throw new FormatException("Player name cannot be null.");

        return new Snake(ReadId(root, "snake"), body, ReadPoint(root.GetProperty("dir")),
            name, root.GetProperty("score").GetInt32(), root.GetProperty("died").GetBoolean(),
            root.GetProperty("alive").GetBoolean(), root.GetProperty("dc").GetBoolean(),
            root.GetProperty("join").GetBoolean());
    }
}
