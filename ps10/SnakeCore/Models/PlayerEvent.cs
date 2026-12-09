// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
namespace SnakeCore.Models;
/// <summary>Identifies which transient server notification occurred.</summary>
public enum PlayerEventKind
{
    /// <summary>Player entered the game.</summary>
    Join,
    /// <summary>Server reported a death.</summary>
    Death,
    /// <summary>Player disconnected.</summary>
    Leave
}

/// <summary>Preserves a transient server notification until the View consumes it.</summary>
/// <param name="SnakeID">Identifier of the affected snake.</param>
/// <param name="Name">Player name.</param>
/// <param name="Kind">Type of notification.</param>
public sealed record PlayerEvent(int SnakeID, string Name, PlayerEventKind Kind);
