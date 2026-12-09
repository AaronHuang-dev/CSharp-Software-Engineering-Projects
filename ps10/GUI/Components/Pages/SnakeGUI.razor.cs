// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
using Blazor.Extensions;
using Blazor.Extensions.Canvas;
using Blazor.Extensions.Canvas.Canvas2D;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SnakeCore.Controllers;
using SnakeCore.Database;
using SnakeCore.Models;
using System.Diagnostics;
using GUI.Components.Views;

namespace GUI.Components.Pages;

/// <summary>Displays the game and manages the lifetime of its interactive view.</summary>
public partial class SnakeGUI
{
    private const int TargetFramesPerSecond = 30;
    private const int PanelRefreshMilliseconds = 200;
    private const int MaxEventMessages = 30;
    private readonly NetworkController controller = new(new MySqlGameRepository());
    private readonly CancellationTokenSource lifetime = new();
    private BECanvasComponent? canvasReference;
    private IJSObjectReference? jsModule;
    private DotNetObjectReference<SnakeGUI>? self;
    private ElementReference backgroundImage;
    private ElementReference wallImage;
    private ElementReference gameArea;
    private WorldRenderer? renderer;
    private Task? drawLoop;
    private bool ready;
    private bool disposed;
    private string playerName = "DangerNoodle";
    private string serverAddress = "127.0.0.1";
    private string portText = ConnectionSettings.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private ConnectionStatus status = ConnectionStatus.Disconnected;
    private string statusText = "Disconnected.";
    private string? validationError;
    private WorldSnapshot? displayWorld;
    private readonly List<string> messages = new();
    private long lastPanelUpdate;
    private string? Overlay => status switch
    {
        ConnectionStatus.Disconnected => "Disconnected",
        ConnectionStatus.Connecting => "Connecting…",
        _ when displayWorld is null || !displayWorld.Snakes.ContainsKey(displayWorld.PlayerID) => "Waiting for your snake…",
        _ when !displayWorld.Snakes[displayWorld.PlayerID].Alive => "Respawning…",
        _ => null
    };
    private string OverlayDetail => status switch
    {
        ConnectionStatus.Disconnected => validationError ?? statusText,
        ConnectionStatus.Connecting => "Waiting for the server.",
        _ when Overlay == "Respawning…" => "Waiting for the server to respawn your snake.",
        _ => "Waiting for game data."
    };
    private bool Busy => status != ConnectionStatus.Disconnected;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || disposed)
        {
            return;
        }
        try
        {
            jsModule = await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./Components/Pages/SnakeGUI.razor.js");
            await jsModule.InvokeVoidAsync("loadImages", backgroundImage, wallImage);
            if (disposed)
            {
                return;
            }
            var context = await (canvasReference ?? throw new InvalidOperationException("Canvas reference is unavailable.")).CreateCanvas2DAsync();
            renderer = new WorldRenderer(context, backgroundImage, wallImage);
            self = DotNetObjectReference.Create(this);
            await jsModule.InvokeVoidAsync("registerKeyboard", gameArea, self);
            if (disposed)
            {
                return;
            }
            ready = true;
            drawLoop = DrawLoopAsync(lifetime.Token);
            StateHasChanged();
        }
        catch (Exception ex)
        {
            if (!disposed)
            {
                statusText = $"Unable to initialize canvas: {ex.Message}";
                StateHasChanged();
            }
        }
    }

    private async Task ToggleConnection()
    {
        validationError = null;
        if (drawLoop is { IsCompleted: true } && renderer is not null)
        {
            drawLoop = DrawLoopAsync(lifetime.Token);
        }
        if (Busy)
        {
            controller.Disconnect();
            displayWorld = null;
            renderer?.ResetCamera();
        }
        else
        {
            if (!int.TryParse(portText, out int port) || port is < ConnectionSettings.MinPort or > ConnectionSettings.MaxPort)
            {
                validationError = $"Enter a port between {ConnectionSettings.MinPort} and {ConnectionSettings.MaxPort}.";
                return;
            }
            renderer?.ResetCamera();
            displayWorld = null;
            messages.Clear();
            if (controller.Connect(serverAddress.Trim(), port, playerName))
            {
                await gameArea.FocusAsync(preventScroll: true);
            }
        }
        (status, statusText) = controller.GetStatus();
    }

    private async Task DrawLoopAsync(CancellationToken token)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(TimeSpan.FromSeconds(1).TotalMilliseconds / TargetFramesPerSecond));
            while (await timer.WaitForNextTickAsync(token))
            {
                await InvokeAsync(async () =>
                {
                    if (disposed)
                    {
                        return;
                    }
                    var next = controller.GetStatus();
                    string? previousOverlay = Overlay;
                    bool statusChanged = status != next.Status || statusText != next.Message;
                    (status, statusText) = next;
                    var snapshot = controller.TakeRenderSnapshot();
                    if (snapshot is not null)
                    {
                        foreach (var item in snapshot.PlayerEvents)
                        {
                            string action = item.Kind switch
                            {
                                PlayerEventKind.Join => "joined",
                                PlayerEventKind.Death => "died",
                                PlayerEventKind.Leave => "left",
                                _ => ""
                            };
                            messages.Insert(0, $"{item.Name} {action}.");
                        }
                        if (messages.Count > MaxEventMessages)
                        {
                            messages.RemoveRange(MaxEventMessages, messages.Count - MaxEventMessages);
                        }
                    }
                    displayWorld = snapshot;
                    long now = Stopwatch.GetTimestamp();
                    if (statusChanged || previousOverlay != Overlay ||
                        Stopwatch.GetElapsedTime(lastPanelUpdate, now).TotalMilliseconds >= PanelRefreshMilliseconds)
                    {
                        lastPanelUpdate = now;
                        StateHasChanged();
                    }
                    if (renderer is not null)
                    {
                        await renderer.DrawAsync(snapshot);
                    }
                });
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!disposed)
            {
                controller.Disconnect();
                await InvokeAsync(() =>
                {
                    if (disposed)
                    {
                        return;
                    }
                    ready = renderer is not null;
                    displayWorld = null;
                    status = ConnectionStatus.Disconnected;
                    statusText = $"Rendering stopped: {ex.Message}. Press Connect to retry.";
                    StateHasChanged();
                });
            }
        }
    }
    /// <summary>Forwards supported keyboard input to the controller.</summary>
    /// <param name="key">Browser key value.</param>
    [JSInvokable]
    public void HandleKeyPress(string key)
    {
        if (disposed)
        {
            return;
        }
        MovementCommand? command = key.ToLowerInvariant() switch
        {
            "w" or "arrowup" => MovementCommand.Up,
            "a" or "arrowleft" => MovementCommand.Left,
            "s" or "arrowdown" => MovementCommand.Down,
            "d" or "arrowright" => MovementCommand.Right,
            _ => null
        };
        if (command.HasValue)
        {
            controller.SendMovement(command.Value);
        }
    }
    /// <summary>Best-effort notification from the browser before leaving the page.</summary>
    [JSInvokable]
    public void HandlePageClosing()
    {
        if (!disposed) controller.Disconnect();
    }

    /// <summary>Cancels rendering and releases page resources.</summary>
    public async ValueTask DisposeAsync()
    {
        disposed = true;
        lifetime.Cancel();
        controller.Dispose();
        if (drawLoop is not null)
            try { await drawLoop; } catch (OperationCanceledException) { }
        if (jsModule is not null)
        {
            try { await jsModule.InvokeVoidAsync("unregisterKeyboard", gameArea); }
            catch (JSDisconnectedException) { }
            catch (JSException) { }
            try { await jsModule.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
        self?.Dispose();
        lifetime.Dispose();
        await controller.WaitForDatabaseWritesAsync();
    }
}
