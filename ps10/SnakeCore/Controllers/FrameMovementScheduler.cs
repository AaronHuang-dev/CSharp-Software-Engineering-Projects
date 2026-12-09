// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using System.Diagnostics.CodeAnalysis;
using SnakeCore.Models;

namespace SnakeCore.Controllers;

/// <summary>Coalesces movement input and spaces sends by observed stream boundaries.
/// The caller must serialize access; observed frames are not delivery acknowledgments.</summary>
public sealed class FrameMovementScheduler
{
    private const int RequiredFrameBoundaries = 2;
    private int? lastSnakeId;
    private bool sawPowerup;
    private int boundariesSinceSend;
    private bool sent;
    private bool sending;
    private string? pending;

    /// <summary>Retains only the latest waiting command.</summary>
    /// <param name="command">Newest serialized movement command.</param>
    public void Offer(string command) => pending = command;

    /// <summary>Observes valid objects in the server's snake-then-powerup order.</summary>
    /// <param name="update">Valid server object in stream order.</param>
    public void Observe(IWorldObject update)
    {
        if (update is Powerup && lastSnakeId.HasValue)
        {
            sawPowerup = true;
        }
        if (update is not Snake snake)
        {
            return;
        }
        if (lastSnakeId.HasValue && (sawPowerup || snake.ID <= lastSnakeId.Value))
        {
            if (!sending && boundariesSinceSend < RequiredFrameBoundaries)
            {
                boundariesSinceSend++;
            }
        }
        lastSnakeId = snake.ID;
        sawPowerup = false;
    }

    /// <summary>Reserves one send; subsequent sends require two new observed boundaries.</summary>
    /// <param name="command">Reserved movement command, or null if unavailable.</param>
    /// <returns>True if a command is eligible to send.</returns>
    public bool TryTake([NotNullWhen(true)] out string? command)
    {
        command = null;
        if (sending || pending is null || !lastSnakeId.HasValue || (sent && boundariesSinceSend < RequiredFrameBoundaries))
        {
            return false;
        }
        command = pending;
        pending = null;
        sending = true;
        return true;
    }

    /// <summary>Starts the spacing window after the synchronous write completes.</summary>
    public void CompleteSend()
    {
        sending = false;
        sent = true;
        boundariesSinceSend = 0;
    }
}
