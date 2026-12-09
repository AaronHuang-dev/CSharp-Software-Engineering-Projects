// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Text.Json.Serialization;

namespace SnakeCore.Models;

/// <summary>A world coordinate or direction, with positive Y pointing down.</summary>
/// <param name="X">Horizontal coordinate.</param>
/// <param name="Y">Vertical coordinate, positive downward.</param>
public readonly record struct Vector2D(
    [property: JsonPropertyName("X")] double X,
    [property: JsonPropertyName("Y")] double Y);
