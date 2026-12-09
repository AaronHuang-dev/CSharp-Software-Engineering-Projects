// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Threading.Channels;
using Networking;
using SnakeCore.Database;
using SnakeCore.Models;

namespace SnakeCore.Controllers;

/// <summary>Owns the game server connection and publishes server-provided world state.</summary>
public sealed class NetworkController : IDisposable
{
    // Never held during network I/O or while waiting for a worker to finish.
    private const int WakeupChannelCapacity = 1;
    private readonly object gate = new();
    private Session? current;
    private ConnectionStatus status = ConnectionStatus.Disconnected;
    private string message = "Disconnected.";
    private bool disposed;
    private readonly IGameRepository? repository;
    private readonly DatabaseWriteQueue? databaseQueue;
    private Session? latestSession;
    private string? databaseError;

    /// <summary>Creates a controller; database recording is optional for existing tests.</summary>
    public NetworkController(IGameRepository? repository = null)
    {
        this.repository = repository;
        if (repository is not null) databaseQueue = new DatabaseWriteQueue();
    }

    private void ReportDatabaseError(Session session, string error)
    {
        lock (gate)
        {
            if (ReferenceEquals(latestSession, session)) databaseError = error;
        }
    }

    /// <summary>Waits for queued writes after disposal, without blocking the UI thread.</summary>
    public Task WaitForDatabaseWritesAsync()
    {
        lock (gate)
        {
            if (!disposed || current is not null)
                throw new InvalidOperationException("Dispose the controller before draining writes.");
            return databaseQueue?.CompleteAsync() ?? Task.CompletedTask;
        }
    }

    private sealed class Session
    {
        /// <summary>PS8 network connection for this session.</summary>
        public NetworkConnection Connection { get; } = new();
        /// <summary>Frame-aware movement scheduler for this session.</summary>
        public FrameMovementScheduler Scheduler { get; } = new();
        // Wake-up tokens only; the scheduler owns the single pending command.
        /// <summary>Bounded channel that wakes the send worker.</summary>
        public Channel<bool> Commands { get; } = Channel.CreateBounded<bool>(
            new BoundedChannelOptions(WakeupChannelCapacity) { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });
        // Published and read only under the controller gate.
        /// <summary>World belonging to this connection only.</summary>
        public World? World { get; set; }
        public GameSessionRecorder? Recorder { get; set; }
    }

    /// <summary>Returns connection status and its explanation together.</summary>
    public (ConnectionStatus Status, string Message) GetStatus()
    {
        lock (gate)
        {
            return (status, databaseError is null ? message : $"{message} {databaseError}");
        }
    }

    /// <summary>Starts connecting without blocking the caller; false means the request was rejected.</summary>
    /// <param name="host">Server host or IP address.</param>
    /// <param name="port">Server TCP port.</param>
    /// <param name="playerName">Name sent during the handshake.</param>
    /// <returns>True if a connection attempt was accepted.</returns>
    public bool Connect(string host, int port, string playerName)
    {
        lock (gate)
        {
            if (disposed || current is not null)
            {
                return false;
            }
            if (string.IsNullOrWhiteSpace(host) || port is < ConnectionSettings.MinPort or > ConnectionSettings.MaxPort ||
                playerName is null || playerName.Length > ConnectionSettings.MaxNameLength || playerName.Contains('\n') || playerName.Contains('\r'))
            {
                message = $"Invalid server address, port, or player name (maximum {ConnectionSettings.MaxNameLength} characters; no newlines).";
                return false;
            }

            var session = new Session();
            if (repository is not null && databaseQueue is not null)
                session.Recorder = new GameSessionRecorder(repository, databaseQueue,
                    error => ReportDatabaseError(session, error));
            latestSession = session;
            databaseError = null;
            current = session;
            status = ConnectionStatus.Connecting;
            message = "Connecting to server...";
            // PS8 Connect and ReadLine are synchronous. A long-running worker avoids the UI dispatcher.
            _ = Task.Factory.StartNew(() => Receive(session, host, port, playerName),
                CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            return true;
        }
    }

    /// <summary>Immediately retires the current session and schedules socket cleanup off the caller.</summary>
    public void Disconnect()
    {
        Session? session;
        lock (gate)
        {
            session = current;
            session?.Recorder?.End(DateTime.Now);
            current = null;
            status = ConnectionStatus.Disconnected;
            message = "Disconnected.";
            session?.Commands.Writer.TryComplete();
        }
        if (session is not null)
        {
            _ = Task.Run(() => Close(session));
        }
    }

    /// <summary>Gets a snapshot without consuming pending player or death notifications.</summary>
    public WorldSnapshot? GetSnapshot()
    {
        lock (gate)
        {
            return current?.World?.GetSnapshot();
        }
    }

    /// <summary>Gets the render snapshot and consumes pending player and death notifications.</summary>
    public WorldSnapshot? TakeRenderSnapshot()
    {
        lock (gate)
        {
            return current?.World?.TakeRenderSnapshot();
        }
    }

    /// <summary>Queues a movement without blocking the caller; false if not ready or the direction is invalid.</summary>
    /// <param name="direction">Requested server movement direction.</param>
    /// <returns>True if the connected session accepted the request.</returns>
    public bool SendMovement(MovementCommand direction)
    {
        string? command = direction switch
        {
            MovementCommand.Up => "{\"moving\":\"up\"}",
            MovementCommand.Down => "{\"moving\":\"down\"}",
            MovementCommand.Left => "{\"moving\":\"left\"}",
            MovementCommand.Right => "{\"moving\":\"right\"}",
            _ => null
        };
        lock (gate)
        {
            if (command is null || status != ConnectionStatus.Connected || current is null)
            {
                return false;
            }
            current.Scheduler.Offer(command);
            current.Commands.Writer.TryWrite(true);
            return true;
        }
    }

    private bool IsCurrent(Session session)
    {
        lock (gate)
        {
            return ReferenceEquals(current, session);
        }
    }

    private void Receive(Session session, string host, int port, string playerName)
    {
        string stage = "Connection";
        try
        {
            if (!IsCurrent(session))
            {
                return;
            }
            session.Connection.Connect(host, port);
            if (!IsCurrent(session))
            {
                return;
            }
            stage = "Handshake";
            session.Connection.Send(playerName);
            string idLine = session.Connection.ReadLine();
            if (!ProtocolParser.TryParsePlayerID(idLine, out int id))
            {
                throw new FormatException("Expected a non-negative integer player ID from the server.");
            }
            string sizeLine = session.Connection.ReadLine();
            if (!ProtocolParser.TryParseWorldSize(sizeLine, out int size))
            {
                throw new FormatException("Expected a positive integer world size from the server.");
            }
            DateTime startTime = DateTime.Now;
            var world = new World(id, size);
            lock (gate)
            {
                if (!ReferenceEquals(current, session))
                {
                    return;
                }
                session.Recorder?.Start(startTime);
                session.World = world;
                status = ConnectionStatus.Connected;
                message = "Connected.";
            }
            _ = Task.Run(() => SendLoopAsync(session));
            stage = "Receive";
            while (IsCurrent(session))
            {
                string line = session.Connection.ReadLine();
                DateTime eventTime = DateTime.Now;
                if (!ProtocolParser.TryParse(line, out var update))
                {
                    continue;
                }
                lock (gate)
                {
                    if (!ReferenceEquals(current, session))
                    {
                        return;
                    }
                    world.Apply(update);
                    if (update is Snake snake) session.Recorder?.Observe(snake, eventTime);
                    session.Scheduler.Observe(update);
                    session.Commands.Writer.TryWrite(true);
                }
            }
        }
        catch (Exception ex)
        {
            Fail(session, $"{stage} failed: {ex.Message}");
        }
        finally
        {
            session.Commands.Writer.TryComplete();
            Close(session);
        }
    }

    private async Task SendLoopAsync(Session session)
    {
        try
        {
            await foreach (bool _ in session.Commands.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                string? command;
                lock (gate)
                {
                    if (!ReferenceEquals(current, session))
                    {
                        return;
                    }
                    if (!session.Scheduler.TryTake(out command))
                    {
                        continue;
                    }
                }
                // PS8 Send adds the newline itself. Never hold gate during network I/O.
                session.Connection.Send(command);
                lock (gate)
                {
                    session.Scheduler.CompleteSend();
                }
            }
        }
        catch (Exception ex)
        {
            Fail(session, $"Send failed: {ex.Message}");
            Close(session);
        }
    }

    private void Fail(Session session, string error)
    {
        lock (gate)
        {
            if (!ReferenceEquals(current, session))
            {
                return;
            }
            session.Recorder?.End(DateTime.Now);
            current = null;
            status = ConnectionStatus.Disconnected;
            message = error;
            session.Commands.Writer.TryComplete();
        }
    }

    private void Close(Session session)
    {
        try
        {
            session.Connection.Dispose();
        }
        catch (Exception ex)
        {
            // Only the active session may publish errors.
            Fail(session, $"Disconnect failed: {ex.Message}");
        }
    }
    /// <summary>Retires the current connection and schedules cleanup.</summary>
    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
        }
        Disconnect();
        _ = databaseQueue?.CompleteAsync();
    }
}
