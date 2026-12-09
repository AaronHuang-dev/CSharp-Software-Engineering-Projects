// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Text.Json.Serialization;

namespace SnakeCore.Models;

/// <summary>A food item; a died update instructs the client to remove it.</summary>
/// <param name="ID">Server food identifier.</param>
/// <param name="Location">Food center.</param>
/// <param name="Died">Whether the food was consumed.</param>
public sealed record Powerup(
    [property: JsonPropertyName("power")] int ID,
    [property: JsonPropertyName("loc")] Vector2D Location,
    [property: JsonPropertyName("died")] bool Died) : IWorldObject;
