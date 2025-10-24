using System.Text.Json;
using System.Text.Json.Serialization;

namespace affinity_daemon;

public static class HyprWindows
{
    public static Dictionary<int, AppCfg> Apps { get; private set; } = new();

    public static void GetState()
    {
        if (!Kernel.Config.Settings.EnableHyprlandIntegration)
        {
            Logger.Debug("Hyprland integration is disabled");
            return;
        }

        try
        {
            var hypr = Kernel.RunCommand("hyprctl", "activewindow -j");
            if (string.IsNullOrEmpty(hypr))
            {
                Logger.Debug("No active window found");
                return;
            }

            var app = JsonSerializer.Deserialize<Root>(hypr);
            if (app == null || string.IsNullOrEmpty(app.Class))
            {
                Logger.Debug("Failed to deserialize Hyprland window data");
                return;
            }

            var (group, appCfg) = Kernel.GetApp(app.Class);
            if (appCfg == null)
            {
                Logger.Debug($"App '{app.Class}' not found in config");
                return;
            }

            if (appCfg.IsForegroundApp)
                return;

            Kernel.Config.AppsByGroup[group].Remove(appCfg);
            appCfg.IsForegroundApp = true;
            Kernel.Config.AppsByGroup[group].Add(appCfg);
            Kernel.Config.Dirty = true;
            Logger.Info($"Marked '{app.Class}' as foreground app");
        }
        catch (JsonException e)
        {
            Logger.Error($"Failed to parse Hyprland data: {e.Message}");
        }
        catch (Exception e)
        {
            Logger.Error($"Error getting Hyprland state: {e.Message}");
        }
    }
    public record Root(
        [property: JsonPropertyName("address")] string Address,
        [property: JsonPropertyName("mapped")] bool Mapped,
        [property: JsonPropertyName("hidden")] bool Hidden,
        [property: JsonPropertyName("at")] IReadOnlyList<int> At,
        [property: JsonPropertyName("size")] IReadOnlyList<int> Size,
        [property: JsonPropertyName("workspace")] Workspace Workspace,
        [property: JsonPropertyName("floating")] bool Floating,
        [property: JsonPropertyName("pseudo")] bool Pseudo,
        [property: JsonPropertyName("monitor")] int Monitor,
        [property: JsonPropertyName("class")] string Class,
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("initialClass")] string InitialClass,
        [property: JsonPropertyName("initialTitle")] string InitialTitle,
        [property: JsonPropertyName("pid")] int Pid,
        [property: JsonPropertyName("xwayland")] bool Xwayland,
        [property: JsonPropertyName("pinned")] bool Pinned,
        [property: JsonPropertyName("fullscreen")] int Fullscreen,
        [property: JsonPropertyName("fullscreenClient")] int FullscreenClient,
        [property: JsonPropertyName("grouped")] IReadOnlyList<object> Grouped,
        [property: JsonPropertyName("tags")] IReadOnlyList<object> Tags,
        [property: JsonPropertyName("swallowing")] string Swallowing,
        [property: JsonPropertyName("focusHistoryID")] int FocusHistoryID,
        [property: JsonPropertyName("inhibitingIdle")] bool InhibitingIdle
    );

    public record Workspace(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("name")] string Name
    );
}