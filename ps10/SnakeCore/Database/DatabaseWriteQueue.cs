using System.Threading.Channels;

namespace SnakeCore.Database;

/// <summary>A single dedicated background worker processes database commands in FIFO order.</summary>
public sealed class DatabaseWriteQueue
{
    private readonly Channel<Action> queue = Channel.CreateUnbounded<Action>(
        new UnboundedChannelOptions { SingleReader = true, AllowSynchronousContinuations = false });
    private readonly TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Starts one background thread for this queue.</summary>
    public DatabaseWriteQueue()
    {
        var worker = new Thread(Run) { IsBackground = true, Name = "Snake database writer" };
        worker.Start();
    }

    /// <summary>Queues an operation without waiting for database I/O.</summary>
    public void Enqueue(Action operation)
    {
        if (!queue.Writer.TryWrite(operation))
            throw new InvalidOperationException("The database queue has already closed.");
    }

    /// <summary>Stops accepting work and completes after all previously queued operations run.</summary>
    public Task CompleteAsync()
    {
        queue.Writer.TryComplete();
        return completion.Task;
    }

    private void Run()
    {
        try
        {
            while (queue.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                while (queue.Reader.TryRead(out var operation))
                    operation();
            }
            completion.TrySetResult(true);
        }
        catch (Exception ex)
        {
            queue.Writer.TryComplete(ex);
            completion.TrySetException(ex);
        }
    }
}
