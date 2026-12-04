// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using Blazor.Extensions.Canvas.Canvas2D;
using Microsoft.AspNetCore.Components;
using SnakeCore.Models;
using System.Diagnostics;
using static GUI.Components.Views.RenderSettings;

namespace GUI.Components.Views;

/// <summary>Draws a single immutable world snapshot using one canvas batch.</summary>
/// <param name="context">Canvas drawing context.</param>
/// <param name="background">Loaded terrain image.</param>
/// <param name="wallSprite">Loaded wall image.</param>
public sealed class WorldRenderer(Canvas2DContext context, ElementReference background, ElementReference wallSprite)
{
    private const double DeathDurationSeconds = 1;
    private const double DeathExpansionDistance = 55;
    private const float DeathRingWidth = 3;
    private const double LocalMarkerRadius = 10;
    private const float LocalMarkerWidth = 2;
    private const double LabelHorizontalOffset = 12;
    private const double LabelVerticalOffset = 13;
    private const double LabelCullHeight = 32;
    private static readonly string[] Colors = ["green", "red", "blue", "yellow", "black", "purple", "orange", "cyan"];
    private readonly Camera camera = new();

    private readonly List<(Vector2D Location, long Start)> explosions = new();
    /// <summary>Returns the deterministic palette color for a snake ID.</summary>
    /// <param name="id">Non-negative server snake identifier.</param>
    /// <returns>Palette color for the snake.</returns>
    public static string SnakeColor(int id) => Colors[id % Colors.Length];
    /// <summary>Restores the camera and clears visual effects.</summary>
    public void ResetCamera()
    {
        camera.Reset();
        explosions.Clear();
    }
    /// <summary>Draws one snapshot in a single canvas batch.</summary>
    /// <param name="world">Snapshot to draw, or null for a disconnected view.</param>
    /// <returns>Task that completes when the frame batch ends.</returns>
    public async Task DrawAsync(WorldSnapshot? world)
    {
        await context.BeginBatchAsync();
        try
        {
            await context.SetFillStyleAsync("lightblue");
            await context.FillRectAsync(0, 0, Camera.CanvasSize, Camera.CanvasSize);
            if (world is null)
            {
                ResetCamera();
                return;
            }

            camera.Update(world);
            var corner = camera.ToCanvas(new Vector2D(-world.Size / 2.0, -world.Size / 2.0));
            if (Camera.Visible(corner.X, corner.Y, corner.X + world.Size, corner.Y + world.Size))
            {
                await context.DrawImageAsync(background, corner.X, corner.Y, world.Size, world.Size);
            }

            foreach (var wall in world.Walls.Values)
            {
                await DrawWallAsync(wall);
            }

            await context.SetFillStyleAsync("red");
            foreach (var food in world.Powerups.Values)
            {
                var p = camera.ToCanvas(food.Location);
                if (food.Died || !Camera.Visible(p.X - PowerupRadius, p.Y - PowerupRadius, p.X + PowerupRadius, p.Y + PowerupRadius))
                {
                    continue;
                }
                await context.BeginPathAsync();
                await context.ArcAsync(p.X, p.Y, PowerupRadius, 0, Math.Tau);
                await context.FillAsync();
            }

            await context.SetLineWidthAsync(SnakeWidth);
            await context.SetLineCapAsync(LineCap.Round);
            await context.SetLineJoinAsync(LineJoin.Round);
            foreach (var snake in world.Snakes.Values)
                if (snake.Alive && !snake.Disconnected)
                {
                    await DrawSnakeAsync(snake, world.Size);
                }

            long now = Stopwatch.GetTimestamp();
            foreach (var death in world.DeathEvents)
            {
                explosions.Add((death.Location, now));
            }
            explosions.RemoveAll(effect => Stopwatch.GetElapsedTime(effect.Start, now).TotalSeconds >= DeathDurationSeconds);
            foreach (var effect in explosions)
            {
                double progress = Stopwatch.GetElapsedTime(effect.Start, now).TotalSeconds / DeathDurationSeconds;
                double radius = PowerupRadius + progress * DeathExpansionDistance;
                var p = camera.ToCanvas(effect.Location);
                if (!Camera.Visible(p.X - radius - DeathRingWidth, p.Y - radius - DeathRingWidth, p.X + radius + DeathRingWidth, p.Y + radius + DeathRingWidth))
                {
                    continue;
                }
                await context.SetStrokeStyleAsync($"rgba(220,0,0,{(1 - progress).ToString(System.Globalization.CultureInfo.InvariantCulture)})");
                await context.SetLineWidthAsync(DeathRingWidth);
                await context.BeginPathAsync();
                await context.ArcAsync(p.X, p.Y, radius, 0, Math.Tau);
                await context.StrokeAsync();
            }

            foreach (var snake in world.Snakes.Values)
                if (snake.Alive && !snake.Disconnected)
                {
                    await DrawLabelAsync(snake, snake.ID == world.PlayerID);
                }
        }
        finally
        {
            await context.EndBatchAsync();
        }
    }

    private async Task DrawLabelAsync(Snake snake, bool local)
    {
        var p = camera.ToCanvas(snake.Head);
        if (!Camera.Visible(p.X - LabelHorizontalOffset, p.Y - LabelCullHeight, p.X + LabelHorizontalOffset, p.Y + LabelHorizontalOffset))
        {
            return;
        }
        if (local)
        {
            await context.SetStrokeStyleAsync("white");
            await context.SetLineWidthAsync(LocalMarkerWidth);
            await context.BeginPathAsync();
            await context.ArcAsync(p.X, p.Y, LocalMarkerRadius, 0, Math.Tau);
            await context.StrokeAsync();
        }
        string label = $"{(local ? "YOU: " : "")}{snake.Name} ({snake.Score})";
        await context.SetFontAsync("bold 14px Arial");
        await context.SetFillStyleAsync("black");
        await context.FillTextAsync(label, p.X + LabelHorizontalOffset, p.Y - LabelVerticalOffset);
    }

    private async Task DrawWallAsync(Wall wall)
    {
        var a = camera.ToCanvas(wall.P1);
        var b = camera.ToCanvas(wall.P2);
        double left = Math.Min(a.X, b.X);
        double right = Math.Max(a.X, b.X);
        double top = Math.Min(a.Y, b.Y);
        double bottom = Math.Max(a.Y, b.Y);
        if (!Camera.Visible(left - HalfWallTile, top - HalfWallTile, right + HalfWallTile, bottom + HalfWallTile))
        {
            return;
        }

        // Restrict iteration to tiles intersecting the viewport, even for long walls.
        if (a.X == b.X)
        {
            double first = top + WallTileSize * Math.Max(0, Math.Ceiling((-HalfWallTile - top) / WallTileSize));
            for (double y = first; y <= Math.Min(bottom, Camera.CanvasSize + HalfWallTile); y += WallTileSize)
            {
                await context.DrawImageAsync(wallSprite, a.X - HalfWallTile, y - HalfWallTile, WallTileSize, WallTileSize);
            }
        }
        else if (a.Y == b.Y)
        {
            double first = left + WallTileSize * Math.Max(0, Math.Ceiling((-HalfWallTile - left) / WallTileSize));
            for (double x = first; x <= Math.Min(right, Camera.CanvasSize + HalfWallTile); x += WallTileSize)
            {
                await context.DrawImageAsync(wallSprite, x - HalfWallTile, a.Y - HalfWallTile, WallTileSize, WallTileSize);
            }
        }
    }

    private async Task DrawSnakeAsync(Snake snake, int worldSize)
    {
        bool pathStarted = false;
        bool contiguous = false;
        for (int i = 1; i < snake.Body.Length; i++)
        {
            var a = camera.ToCanvas(snake.Body[i - 1]);
            var b = camera.ToCanvas(snake.Body[i]);
            // A wraparound jump is not a physical body segment.
            if (IsWraparound(a, b, worldSize) ||
                !Camera.Visible(Math.Min(a.X, b.X) - HalfSnakeWidth, Math.Min(a.Y, b.Y) - HalfSnakeWidth,
                    Math.Max(a.X, b.X) + HalfSnakeWidth, Math.Max(a.Y, b.Y) + HalfSnakeWidth))
            {
                contiguous = false;
                continue;
            }
            if (!pathStarted)
            {
                await context.SetStrokeStyleAsync(SnakeColor(snake.ID));
                await context.BeginPathAsync();
                pathStarted = true;
            }
            if (!contiguous)
            {
                await context.MoveToAsync(a.X, a.Y);
            }
            await context.LineToAsync(b.X, b.Y);
            contiguous = true;
        }
        if (pathStarted)
        {
            await context.StrokeAsync();
        }
    }
}
