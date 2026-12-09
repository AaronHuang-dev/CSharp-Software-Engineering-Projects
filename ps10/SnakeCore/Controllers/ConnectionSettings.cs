// CS 3500 PS9 | Authors: Wei an Huang, Yujie-Chen
namespace SnakeCore.Controllers;

/// <summary>Limits and defaults for the connection form and controller.</summary>
public static class ConnectionSettings
{
    /// <summary>Default Snake server port.</summary>
    public const int DefaultPort = 11000;
    /// <summary>Smallest accepted TCP port.</summary>
    public const int MinPort = 1;
    /// <summary>Largest accepted TCP port.</summary>
    public const int MaxPort = 65535;
    /// <summary>Maximum player name length imposed by this client.</summary>
    public const int MaxNameLength = 16;
}
