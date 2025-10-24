namespace affinity_daemon;

public class DaemonSettings
{
    /// <summary>
    /// How often to check and update process affinities (in milliseconds)
    /// </summary>
    public int PollIntervalMs { get; set; } = 5000;

    /// <summary>
    /// Path to the configuration file
    /// </summary>
    public string ConfigPath { get; set; } = "/etc/affinityd.json";

    /// <summary>
    /// Logging verbosity level: Silent, Error, Warning, Info, Debug
    /// </summary>
    public string LogLevel { get; set; } = "Info";

    /// <summary>
    /// Automatically discover and add new processes to config
    /// </summary>
    public bool AutoDiscover { get; set; } = true;

    /// <summary>
    /// Process names to ignore (partial matches)
    /// </summary>
    public List<string> BlacklistedProcesses { get; set; } =
    [
        "kworker", "ksoftirqd", "rcu", "migration", "cpuhp",
        "pool_workqueue_release", "writeback", "rcub", "idle_inject",
        "kthreadd", "irq", "card0-crtc", "f2fs", "kswapd0", "khugepaged",
        "khungtaskd", "krfcommd", "ksmd", "kdevtmpfs", "kcompactd", "kauditd",
        "gvfs", "dbus", "at-spi", "watchdogd", "(sd-pam)", "(udev-worker)"
    ];

    /// <summary>
    /// Default performance group for newly discovered processes
    /// </summary>
    public PerformanceGroup DefaultPerformanceGroup { get; set; } = PerformanceGroup.UltraLowPowerCore;

    /// <summary>
    /// Enable Hyprland integration for detecting foreground apps
    /// </summary>
    public bool EnableHyprlandIntegration { get; set; } = true;
}
