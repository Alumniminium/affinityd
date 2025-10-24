using System.Diagnostics;
using System.Text.Json;

namespace affinity_daemon;

public static class Kernel
{
    public static Config Config { get; private set; } = new();
    private static string ConfigPath => Config.Settings.ConfigPath;

    public static void Initialize()
    {
        ReadConfig();
        ApplyLogLevel();
        CPU.Initialize();
    }

    public static void ReadConfig()
    {
        string configPath = Config.Settings.ConfigPath;

        if (!File.Exists(configPath))
        {
            Logger.Warning($"Config file not found at {configPath}, creating default configuration");
            UpdateConfig();
            return;
        }

        try
        {
            var json = File.ReadAllText(configPath);
            var loadedConfig = JsonSerializer.Deserialize<Config>(json);

            if (loadedConfig != null)
            {
                Config = loadedConfig;
                Logger.Debug($"Configuration loaded from {configPath}");
            }
            else
            {
                Logger.Error("Failed to deserialize config file, using defaults");
            }
        }
        catch (JsonException e)
        {
            Logger.Error($"Invalid JSON in config file: {e.Message}");
        }
        catch (Exception e)
        {
            Logger.Error($"Error reading config file: {e.Message}");
        }

        ApplyLogLevel();
    }

    private static void ApplyLogLevel()
    {
        if (Enum.TryParse<LogLevel>(Config.Settings.LogLevel, true, out var logLevel))
        {
            Logger.CurrentLevel = logLevel;
            Logger.Debug($"Log level set to {logLevel}");
        }
        else
        {
            Logger.Warning($"Invalid log level '{Config.Settings.LogLevel}', using Info");
            Logger.CurrentLevel = LogLevel.Info;
        }
    }

    public static void SetAffinities()
    {
        var processes = Process.GetProcesses();

        foreach (var kvp in Config.AppsByGroup)
        {
            foreach (var app in kvp.Value)
            {
                app.ForceGroup = kvp.Key;
                var process = processes.FirstOrDefault(p => p.ProcessName.Split(' ').First() == app.Name);

                if (process == null)
                    continue;

                nint affinityMask = 0;

                if (app.ForceGroup != null && app.ForceGroup.Value != PerformanceGroup.UnknownCore)
                {
                    foreach (var core in CPU.CoresByGroup[app.ForceGroup.Value])
                        affinityMask |= 1 << core.LogicalCore;
                }

                try
                {
                    if (affinityMask != 0 && process.ProcessorAffinity != affinityMask)
                    {
                        process.ProcessorAffinity = affinityMask;
                        string processName = process.ProcessName[..Math.Min(32, process.ProcessName.Length)];
                        Logger.Success($"Set affinity for {processName} (PID: {process.Id}) to {affinityMask:X}");
                    }
                }
                catch (Exception e)
                {
                    string processName = process.ProcessName[..Math.Min(32, process.ProcessName.Length)];
                    Logger.Error($"Failed to set affinity for {processName} (PID: {process.Id}): {e.Message}");
                }
            }
        }

        if (Config.Settings.AutoDiscover)
        {
            UpdateConfig(processes);
        }
    }

    public static void UpdateConfig(Process[]? processes = null)
    {
        if (!Config.Settings.AutoDiscover)
            return;

        processes ??= Process.GetProcesses();
        var filteredProcesses = new HashSet<string>();

        foreach (var process in processes)
        {
            var valid = true;
            var name = process.ProcessName.Split(' ').First();

            foreach (var blacklisted in Config.Settings.BlacklistedProcesses)
            {
                if (name.Contains(blacklisted))
                {
                    valid = false;
                    break;
                }
            }

            if (valid)
                filteredProcesses.Add(name);
        }

        var addedAny = false;
        foreach (var processName in filteredProcesses)
        {
            var (group, app) = GetApp(processName);
            if (app != null)
                continue;

            addedAny = true;
            Logger.Info($"Auto-discovered new process: {processName}");
            var defaultGroup = Config.Settings.DefaultPerformanceGroup;
            Config.AppsByGroup[defaultGroup].Add(new AppCfg
            {
                Name = processName,
                ForceGroup = defaultGroup
            });
        }

        if (addedAny || Config.Dirty)
        {
            SaveConfig();
        }
    }

    private static void SaveConfig()
    {
        try
        {
            Config.Dirty = false;
            Config.AppsByGroup = Config.AppsByGroup.OrderByDescending(x => x.Key).ToDictionary();

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never
            };

            string json = JsonSerializer.Serialize(Config, options);
            File.WriteAllText(ConfigPath, json);
            Logger.Info($"Configuration saved to {ConfigPath}");
        }
        catch (Exception e)
        {
            Logger.Error($"Failed to save configuration: {e.Message}");
        }
    }

    public static string RunCommand(string cmd, string args)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = cmd,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var process = Process.Start(processStartInfo);

            if (process is null)
            {
                Logger.Error($"Failed to start process: {cmd} {args}");
                return "";
            }

            string output = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (!string.IsNullOrEmpty(error))
            {
                Logger.Debug($"Command '{cmd} {args}' returned error: {error}");
                return error;
            }

            return output;
        }
        catch (Exception e)
        {
            Logger.Error($"Exception running command '{cmd} {args}': {e.Message}");
            return "";
        }
    }

    public static (PerformanceGroup, AppCfg?) GetApp(string name)
    {
        foreach (var group in Enum.GetValues<PerformanceGroup>())
        {
            Config.AppsByGroup.TryAdd(group, []);
            foreach (var app in Config.AppsByGroup[group])
            {
                if (app.Name == name)
                    return (group, app);
            }
        }

        return (PerformanceGroup.UnknownCore, null);
    }
}
