// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
namespace SnakeCore.Models;

/// <summary>A transient server death notification retained for the view.</summary>
/// <param name="SnakeID">Identifier of the dead snake.</param>
/// <param name="Location">Death position.</param>
public sealed record DeathEvent(int SnakeID, Vector2D Location);
