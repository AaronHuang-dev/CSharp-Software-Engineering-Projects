// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace SnakeCore.Models;

/// <summary>A complete server update; body vertices run from tail to head.</summary>
/// <param name="ID">Server snake identifier.</param>
/// <param name="Body">Immutable vertices ordered tail to head.</param>
/// <param name="Direction">Server-provided direction.</param>
/// <param name="Name">Player name.</param>
/// <param name="Score">Server-provided score.</param>
/// <param name="Died">Death notification for this update.</param>
/// <param name="Alive">Whether the snake is alive.</param>
/// <param name="Disconnected">Disconnect notification for this update.</param>
/// <param name="Joined">Join notification for this update.</param>
public sealed record Snake(
    [property: JsonPropertyName("snake")] int ID,
    [property: JsonPropertyName("body")] ImmutableArray<Vector2D> Body,
    [property: JsonPropertyName("dir")] Vector2D Direction,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("score")] int Score,
    [property: JsonPropertyName("died")] bool Died,
    [property: JsonPropertyName("alive")] bool Alive,
    [property: JsonPropertyName("dc")] bool Disconnected,
    [property: JsonPropertyName("join")] bool Joined) : IWorldObject
{
    /// <summary>Highest score observed locally during this game.</summary>
    [JsonIgnore]
    public int MaxScore { get; init; }

    /// <summary>Last vertex of the body.</summary>
    [JsonIgnore]
    public Vector2D Head => Body[^1];
    /// <summary>First vertex of the body.</summary>
    [JsonIgnore]
    public Vector2D Tail => Body[0];
}
