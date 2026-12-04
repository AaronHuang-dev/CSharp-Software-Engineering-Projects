// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Text.Json.Serialization;

namespace SnakeCore.Models;

/// <summary>A static wall whose endpoints are centers of the outermost tiles.</summary>
/// <param name="ID">Server wall identifier.</param>
/// <param name="P1">First tile center.</param>
/// <param name="P2">Last tile center.</param>
public sealed record Wall(
    [property: JsonPropertyName("wall")] int ID,
    [property: JsonPropertyName("p1")] Vector2D P1,
    [property: JsonPropertyName("p2")] Vector2D P2) : IWorldObject;
