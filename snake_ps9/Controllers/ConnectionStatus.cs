// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
namespace SnakeCore.Controllers;

/// <summary>The logical state of the current connection, including the handshake.</summary>
public enum ConnectionStatus
{
    /// <summary>No active session.</summary>
    Disconnected,
    /// <summary>Connecting or completing the handshake.</summary>
    Connecting,
    /// <summary>Handshake completed.</summary>
    Connected
}
