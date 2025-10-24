using System.Text.Json.Serialization;

namespace affinity_daemon;

/// <summary>
/// Main configuration file structure
/// </summary>
public class Config
{
    /// <summary>
    /// Daemon settings and behavior configuration
    /// </summary>
    public DaemonSettings Settings { get; set; } = new();

    /// <summary>
    /// Applications grouped by their assigned performance tier
    /// </summary>
    public Dictionary<PerformanceGroup, HashSet<AppCfg>> AppsByGroup { get; set; } = [];

    [JsonIgnore]
    public bool Dirty { get; set; } = false;
}

/// <summary>
/// Application configuration entry
/// </summary>
public class AppCfg
{
    /// <summary>
    /// Process name (as shown in /proc)
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Whether this app was detected as a foreground app in Hyprland
    /// </summary>
    public bool IsForegroundApp { get; set; }

    [JsonIgnore]
    public PerformanceGroup? ForceGroup { get; set; } = PerformanceGroup.UnknownCore;
}
