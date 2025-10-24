using affinity_daemon;

// Initialize kernel and CPU detection in background
ThreadPool.QueueUserWorkItem(_ => Kernel.Initialize());

// Get version info
Version version = typeof(Program).Assembly.GetName().Version!;

Logger.Info($"Affinity Daemon Version {version.ToString(3)}");
Logger.Info("Starting process affinity management...");
Logger.Info("");

// Wait for initialization to complete
Thread.Sleep(2000);

// Main loop
while (true)
{
    try
    {
        Kernel.ReadConfig();
        HyprWindows.GetState();
        Kernel.SetAffinities();
    }
    catch (Exception e)
    {
        Logger.Error($"Unexpected error in main loop: {e.Message}");
    }

    Thread.Sleep(Kernel.Config.Settings.PollIntervalMs);

    // Clear console if we're not in silent or debug mode
    if (Logger.CurrentLevel != LogLevel.Silent && Logger.CurrentLevel != LogLevel.Debug)
    {
        Console.Clear();
        Logger.Info($"Affinity Daemon Version {version.ToString(3)}");
    }
}