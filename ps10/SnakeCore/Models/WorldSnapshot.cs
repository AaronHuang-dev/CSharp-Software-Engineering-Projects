// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Collections.Immutable;

namespace SnakeCore.Models;

/// <summary>An immutable point-in-time copy, not necessarily a complete server frame.</summary>
/// <param name="PlayerID">Local player identifier.</param>
/// <param name="Size">World side length.</param>
/// <param name="Snakes">Immutable snake map.</param>
/// <param name="Walls">Immutable wall map.</param>
/// <param name="Powerups">Immutable food map.</param>
/// <param name="DeathEvents">Pending death notifications.</param>
public sealed record WorldSnapshot(
    int PlayerID,
    int Size,
    ImmutableDictionary<int, Snake> Snakes,
    ImmutableDictionary<int, Wall> Walls,
    ImmutableDictionary<int, Powerup> Powerups,
    ImmutableArray<DeathEvent> DeathEvents)
{
    /// <summary>Pending join, death and leave notifications.</summary>
    public ImmutableArray<PlayerEvent> PlayerEvents { get; init; } = [];
}
