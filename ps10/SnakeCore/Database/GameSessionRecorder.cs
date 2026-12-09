using SnakeCore.Models;

namespace SnakeCore.Database;

/// <summary>Decides which local game events require database writes. No SQL runs here on the caller thread.</summary>
public sealed class GameSessionRecorder
{
    private readonly object gate = new();
    private readonly IGameRepository repository;
    private readonly DatabaseWriteQueue queue;
    private readonly Action<string> reportError;
    private readonly Dictionary<int, (int Best, bool Left)> players = new();
    private bool started;
    private bool ended;
    // Accessed only on the single database worker.
    private uint? gameId;
    private bool failed;

    /// <summary>Creates the local recorder for one game session.</summary>
    public GameSessionRecorder(IGameRepository repository, DatabaseWriteQueue queue, Action<string> reportError)
    {
        this.repository = repository;
        this.queue = queue;
        this.reportError = reportError;
    }

    /// <summary>Queues the game insert using the handshake timestamp.</summary>
    public void Start(DateTime time)
    {
        lock (gate)
        {
            if (started || ended) return;
            started = true;
            queue.Enqueue(() => Run(() => gameId = repository.StartGame(time)));
        }
    }

    /// <summary>Records only new players, higher scores and first departures.</summary>
    public void Observe(Snake snake, DateTime time)
    {
        lock (gate)
        {
            if (!started || ended) return;
            int id = snake.ID;
            int score = snake.Score;
            if (!players.TryGetValue(id, out var state))
            {
                state = (score, false);
                string name = snake.Name;
                QueueForGame(game => repository.AddPlayer(game, id, name, score, time));
            }
            else if (score > state.Best)
            {
                state.Best = score;
                QueueForGame(game => repository.UpdateMaxScore(game, id, score));
            }
            if (snake.Disconnected && !state.Left)
            {
                state.Left = true;
                QueueForGame(game => repository.LeavePlayer(game, id, time));
            }
            players[id] = state;
        }
    }

    /// <summary>Queues exactly one finalization and rejects all later observations.</summary>
    public void End(DateTime time)
    {
        lock (gate)
        {
            if (ended) return;
            ended = true;
            if (!started) return;
            // Attempt finalization even after a failed player write if the game ID is known.
            queue.Enqueue(() =>
            {
                if (gameId is uint id)
                    Run(() => repository.EndGame(id, time), true);
            });
        }
    }

    private void QueueForGame(Action<uint> operation) => queue.Enqueue(() =>
    {
        if (!failed && gameId is uint id)
            Run(() => operation(id));
    });

    private void Run(Action operation, bool allowAfterFailure = false)
    {
        if (failed && !allowAfterFailure) return;
        try
        {
            operation();
        }
        catch (Exception)
        {
            failed = true;
            // Do not expose credentials or detailed provider exceptions in the UI.
            reportError("Database recording failed; check the VPN and database settings. Scores may be incomplete.");
        }
    }
}
