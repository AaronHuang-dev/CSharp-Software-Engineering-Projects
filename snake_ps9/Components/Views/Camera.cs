// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using SnakeCore.Models;

namespace GUI.Components.Views;

/// <summary>Tracks the last living local head and maps world coordinates to the canvas.</summary>
public sealed class Camera
{
    /// <summary>Logical width and height of the game canvas.</summary>
    public const int CanvasSize = 1000;
    private Vector2D center;
    /// <summary>Restores the camera to the world origin.</summary>
    public void Reset() => center = default;
    /// <summary>Tracks the local living snake head when available.</summary>
    /// <param name="world">Current world snapshot.</param>
    public void Update(WorldSnapshot world)
    {
        if (world.Snakes.TryGetValue(world.PlayerID, out var snake) && snake.Alive)
        {
            center = snake.Head;
        }
    }
    /// <summary>Maps a world coordinate into the viewport.</summary>
    /// <param name="point">Coordinate in world space.</param>
    /// <returns>Coordinate in canvas space.</returns>
    public Vector2D ToCanvas(Vector2D point) =>
        new(point.X - center.X + CanvasSize / 2.0, point.Y - center.Y + CanvasSize / 2.0);
    /// <summary>Tests whether a bounding rectangle intersects the viewport.</summary>
    /// <param name="left">Rectangle left edge.</param>
    /// <param name="top">Rectangle top edge.</param>
    /// <param name="right">Rectangle right edge.</param>
    /// <param name="bottom">Rectangle bottom edge.</param>
    /// <returns>True if the rectangle intersects the viewport.</returns>
    public static bool Visible(double left, double top, double right, double bottom) =>
        right >= 0 && bottom >= 0 && left <= CanvasSize && top <= CanvasSize;
}
