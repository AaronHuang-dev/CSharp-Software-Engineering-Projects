// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Collections.Immutable;

namespace SnakeCore.Models;

/// <summary>Thread-safe local representation of the server's world.</summary>
public sealed class World
{
    private readonly object gate = new();
    private readonly Dictionary<int, Snake> snakes = new();
    private readonly Dictionary<int, int> maximumScores = new();
    private readonly Dictionary<int, Wall> walls = new();
    private readonly Dictionary<int, Powerup> powerups = new();
    private readonly List<DeathEvent> deaths = new();
    private readonly List<PlayerEvent> playerEvents = new();
    /// <summary>Identifier assigned to the local player.</summary>
    public int PlayerID { get; }
    /// <summary>Side length reported by the server.</summary>
    public int Size { get; }

    /// <summary>Creates a fresh world after the two handshake lines arrive.</summary>
    /// <param name="playerID">Identifier assigned to the local player.</param>
    /// <param name="size">World side length from the handshake.</param>
    public World(int playerID, int size)
    {
        if (playerID < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(playerID));
        }
        if (size <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }
        PlayerID = playerID;
        Size = size;
    }

    /// <summary>Applies one complete server object, without simulating game rules.</summary>
    /// <param name="update">Complete object update received from the server.</param>
    public void Apply(IWorldObject update)
    {
        lock (gate)
        {
            switch (update)
            {
                case Wall wall:
                    walls[wall.ID] = wall;
                    break;
                case Powerup powerup:
                    if (powerup.Died)
                    {
                        powerups.Remove(powerup.ID);
                    }
                    else
                    {
                        powerups[powerup.ID] = powerup;
                    }
                    break;
                case Snake snake:
                    int previousMax = maximumScores.TryGetValue(snake.ID, out int best) ? best : snake.Score;
                    if (snakes.TryGetValue(snake.ID, out var previous))
                        previousMax = Math.Max(previousMax, previous.MaxScore);
                    snake = snake with { MaxScore = Math.Max(previousMax, snake.Score) };
                    maximumScores[snake.ID] = snake.MaxScore;
                    if (snake.Joined)
                    {
                        playerEvents.Add(new(snake.ID, snake.Name, PlayerEventKind.Join));
                    }
                    if (snake.Died)
                    {
                        deaths.Add(new DeathEvent(snake.ID, snake.Head));
                        playerEvents.Add(new(snake.ID, snake.Name, PlayerEventKind.Death));
                    }
                    if (snake.Disconnected)
                    {
                        playerEvents.Add(new(snake.ID, snake.Name, PlayerEventKind.Leave));
                    }
                    if (snake.Disconnected)
                    {
                        snakes.Remove(snake.ID);
                    }
                    else
                    {
                        snakes[snake.ID] = snake;
                    }
                    break;
                default:
                    throw new ArgumentException("Unsupported world object.", nameof(update));
            }
        }
    }

    /// <summary>Copies current state without consuming pending player or death notifications.</summary>
    public WorldSnapshot GetSnapshot()
    {
        lock (gate)
        {
            return CreateSnapshot();
        }
    }

    /// <summary>Atomically copies state and consumes player and death notifications for one renderer.</summary>
    public WorldSnapshot TakeRenderSnapshot()
    {
        lock (gate)
        {
            var snapshot = CreateSnapshot();
            deaths.Clear();
            playerEvents.Clear();
            return snapshot;
        }
    }

    // Called only under gate. Object values and body arrays are immutable.
    private WorldSnapshot CreateSnapshot() => new(
        PlayerID, Size, snakes.ToImmutableDictionary(), walls.ToImmutableDictionary(),
        powerups.ToImmutableDictionary(), deaths.ToImmutableArray())
        { PlayerEvents = playerEvents.ToImmutableArray() };
}
