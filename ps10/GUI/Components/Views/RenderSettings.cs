// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using SnakeCore.Models;

namespace GUI.Components.Views;

/// <summary>Shared drawing dimensions and geometry for the main view and minimap.</summary>
internal static class RenderSettings
{
    internal const int WallTileSize = 50;
    internal const double HalfWallTile = WallTileSize / 2.0;
    internal const int SnakeWidth = 10;
    internal const double HalfSnakeWidth = SnakeWidth / 2.0;
    internal const int PowerupDiameter = 16;
    internal const double PowerupRadius = PowerupDiameter / 2.0;
    internal static bool IsWraparound(Vector2D a, Vector2D b, int size) =>
        Math.Abs(a.X - b.X) >= size - SnakeWidth || Math.Abs(a.Y - b.Y) >= size - SnakeWidth;
}
