# affinityd

A Linux daemon that automatically manages CPU process affinity based on application priorities and system CPU topology.

## Description

`affinityd` is designed for systems with heterogeneous CPU architectures (like ARM big.LITTLE or Intel P-core/E-core designs). It automatically:

- Detects CPU topology and classifies cores by performance tier
- Assigns processes to appropriate CPU cores based on their importance
- Integrates with Hyprland to detect foreground applications
- Auto-discovers new processes and manages them intelligently
- Provides flexible configuration for fine-tuned control

## Features

- **Automatic CPU Detection**: Analyzes system CPU topology using `lscpu`
- **Performance Classification**: Groups cores into High Performance, Performance, Efficiency, and Ultra-Low Power tiers
- **Hyprland Integration**: Optionally detects and prioritizes foreground applications
- **Auto-Discovery**: Automatically discovers and configures new processes
- **Flexible Logging**: Configurable log levels (Silent, Error, Warning, Info, Debug)
- **Customizable Blacklist**: Filter out system processes you don't want managed
- **Hot Reload**: Configuration changes are picked up automatically

## Installation

### Prerequisites

- .NET 9.0 Runtime (or build with self-contained deployment)
- Linux system with `lscpu` available
- (Optional) Hyprland window manager for foreground app detection

### Building from Source

```bash
dotnet build -c Release
```

The compiled binary will be in `bin/Release/net9.0/linux-x64/`

### Installation

1. Copy the binary to a system location:
   ```bash
   sudo cp bin/Release/net9.0/linux-x64/affinity-daemon /usr/local/bin/affinityd
   sudo chmod +x /usr/local/bin/affinityd
   ```

2. Create the configuration file:
   ```bash
   sudo cp affinityd.json.sample /etc/affinityd.json
   ```

3. Edit the configuration to match your needs:
   ```bash
   sudo nano /etc/affinityd.json
   ```

## Usage

### Running Manually

```bash
sudo affinityd
```

Note: Root privileges are required to set process CPU affinity.

### Running on Hyprland Startup

Add to your Hyprland configuration (~/.config/hypr/hyprland.conf):

```lua
exec-once = sudo /usr/local/bin/affinityd
```

### Running as a systemd Service

Create `/etc/systemd/system/affinityd.service`:

```ini
[Unit]
Description=Affinity Daemon - CPU Process Affinity Manager
After=network.target

[Service]
Type=simple
ExecStart=/usr/local/bin/affinityd
Restart=always
RestartSec=10

[Install]
WantedBy=multi-user.target
```

Then enable and start the service:

```bash
sudo systemctl enable affinityd
sudo systemctl start affinityd
```

## Configuration

Configuration is stored in `/etc/affinityd.json` (or a custom path specified in the config).

### Configuration Structure

```json
{
  "Settings": {
    "PollIntervalMs": 5000,
    "ConfigPath": "/etc/affinityd.json",
    "LogLevel": "Info",
    "AutoDiscover": true,
    "BlacklistedProcesses": ["kworker", "systemd", ...],
    "DefaultPerformanceGroup": "UltraLowPowerCore",
    "EnableHyprlandIntegration": true
  },
  "AppsByGroup": {
    "HighPerformanceCore": [...],
    "PerformanceCore": [...],
    "EfficiencyCore": [...],
    "UltraLowPowerCore": [...],
    "UnknownCore": [...]
  }
}
```

### Settings Options

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `PollIntervalMs` | integer | 5000 | How often to check and update affinities (milliseconds) |
| `ConfigPath` | string | "/etc/affinityd.json" | Path to configuration file |
| `LogLevel` | string | "Info" | Logging verbosity: Silent, Error, Warning, Info, Debug |
| `AutoDiscover` | boolean | true | Automatically discover and add new processes |
| `BlacklistedProcesses` | array | [...] | Process names to ignore (partial matches) |
| `DefaultPerformanceGroup` | string | "UltraLowPowerCore" | Default tier for auto-discovered processes |
| `EnableHyprlandIntegration` | boolean | true | Enable Hyprland foreground app detection |

### Performance Groups

Cores are automatically classified into these groups based on CPU frequency:

- **HighPerformanceCore** (0): Fastest cores - for critical applications
- **PerformanceCore** (1): Fast cores - for important foreground apps
- **EfficiencyCore** (2): Medium cores - for background apps
- **UltraLowPowerCore** (3): Slowest cores - for low-priority processes
- **UnknownCore** (4): Unclassified cores (generally not used)

### Application Configuration

Each application entry has:

```json
{
  "Name": "process-name",
  "IsForegroundApp": false
}
```

- **Name**: Process name as it appears in `/proc` (e.g., "chromium", "code", "discord")
- **IsForegroundApp**: Whether this app was detected as a foreground app (auto-updated by Hyprland integration)

### Example Configurations

#### Gaming Setup

Assign games to high-performance cores:

```json
"HighPerformanceCore": [
  {"Name": "steam", "IsForegroundApp": true},
  {"Name": "csgo", "IsForegroundApp": true},
  {"Name": "Hyprland", "IsForegroundApp": true}
]
```

#### Battery Saving

Push most apps to efficiency cores:

```json
"Settings": {
  "DefaultPerformanceGroup": "EfficiencyCore"
}
```

#### Development Workflow

```json
"HighPerformanceCore": [
  {"Name": "code", "IsForegroundApp": true},
  {"Name": "chromium", "IsForegroundApp": true}
],
"EfficiencyCore": [
  {"Name": "discord", "IsForegroundApp": false},
  {"Name": "spotify", "IsForegroundApp": false}
]
```

## Logging

Control logging verbosity with the `LogLevel` setting:

- **Silent**: No output
- **Error**: Only errors
- **Warning**: Errors and warnings
- **Info**: General information, errors, and warnings (default)
- **Debug**: Detailed debugging information

## Troubleshooting

### Permission Denied Errors

The daemon requires root privileges to set process affinities:

```bash
sudo affinityd
```

### CPU Detection Issues

Ensure `lscpu` is available:

```bash
which lscpu
lscpu -e -J
```

### Hyprland Integration Not Working

1. Ensure Hyprland is running
2. Test `hyprctl` manually:
   ```bash
   hyprctl activewindow -j
   ```
3. Check that `EnableHyprlandIntegration` is set to `true`

### Configuration Not Loading

1. Verify config file exists: `ls -la /etc/affinityd.json`
2. Validate JSON syntax: `cat /etc/affinityd.json | jq .`
3. Check logs with `LogLevel: "Debug"`

## Performance Tips

1. **Poll Interval**: Reduce `PollIntervalMs` for more responsive affinity changes, increase for lower overhead
2. **Auto-Discovery**: Disable `AutoDiscover` on stable systems to reduce overhead
3. **Blacklist**: Add more processes to the blacklist to avoid unnecessary affinity checks
4. **Hyprland Integration**: Disable if not using Hyprland to reduce overhead

## Contributing

Contributions are welcome! Please ensure your changes:

1. Follow the existing code style
2. Include appropriate error handling
3. Update documentation as needed

## License

This project is licensed under the **Giant Penis License** - see the [LICENSE](LICENSE) file for details.

## Author

trbl - https://github.com/trbl/affinity-daemon
