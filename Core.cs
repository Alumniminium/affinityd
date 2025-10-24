using System.Text.Json;

namespace affinity_daemon;

public static class CPU
{
    public static readonly Dictionary<int, Core> Cores = [];
    public static readonly Dictionary<PerformanceGroup, List<Core>> CoresByGroup = new()
    {
        { PerformanceGroup.HighPerformanceCore, [] },
        { PerformanceGroup.PerformanceCore, [] },
        { PerformanceGroup.EfficiencyCore, [] },
        { PerformanceGroup.UltraLowPowerCore, [] },
        { PerformanceGroup.UnknownCore, [] },
    };

    public class Core
    {
        public int LogicalCore { get; set; }
        public int PhysicalCore { get; set; }
        public PerformanceGroup CoreClassification { get; set; } = PerformanceGroup.UnknownCore;
        public int MaxMhz { get; set; }
        public bool IsSMT { get; set; }

        public override string ToString() =>
            $"{CoreClassification}: {LogicalCore}(P:{PhysicalCore}{(IsSMT ? "[SMT]" : "")})";
    }

    public static void Initialize()
    {
        Logger.Info("Detecting CPU topology...");

        var result = Kernel.RunCommand("lscpu", "-e -J");
        if (string.IsNullOrEmpty(result))
        {
            Logger.Error("Failed to read CPU data from lscpu");
            return;
        }

        try
        {
            var cpuData = JsonSerializer.Deserialize<CpuData>(result);
            if (cpuData == null || cpuData.cpus.Count == 0)
            {
                Logger.Error("No CPU data found");
                return;
            }

            Logger.Info($"Detected {cpuData.cpus.Count} logical cores");

            foreach (var cpu in cpuData.cpus.OrderByDescending(x => x.maxmhz))
            {
                AddCore(new Core
                {
                    LogicalCore = cpu.cpu,
                    PhysicalCore = cpu.core,
                    MaxMhz = (int)cpu.maxmhz,
                });
            }

            ClassifyCores();
            PrintCores();
        }
        catch (JsonException e)
        {
            Logger.Error($"Failed to parse CPU data: {e.Message}");
        }
    }

    private static void ClassifyCores()
    {
        var freqGroups = Cores.Values
            .GroupBy(c => c.MaxMhz)
            .OrderByDescending(x => x.Key)
            .ToList();

        foreach (var core in Cores.Values)
        {
            int groupIndex = freqGroups.FindIndex(g => g.Key == core.MaxMhz);
            core.CoreClassification = (PerformanceGroup)Math.Min(groupIndex, (int)PerformanceGroup.UnknownCore);
            CoresByGroup[core.CoreClassification].Add(core);
            Logger.Debug($"Core {core.LogicalCore}: {core.MaxMhz} MHz -> {core.CoreClassification}");
        }
    }

    public static void AddCore(Core core)
    {
        foreach (var existingCore in Cores.Values)
        {
            if (existingCore.PhysicalCore == core.PhysicalCore)
            {
                core.IsSMT = true;
                break;
            }
        }

        Cores.Add(core.LogicalCore, core);
    }

    public static void PrintCores()
    {
        Logger.Info("\nCPU Core Classification:");
        Logger.Info("Class                    MHz      Logical  Physical  Real Core");
        Logger.Info("─────────────────────────────────────────────────────────────");

        foreach (var core in Cores.Values.OrderByDescending(c => c.MaxMhz))
        {
            string classification = core.CoreClassification.ToString().PadRight(20);
            string physical = core.IsSMT ? "no" : "yes";
            Logger.Info($"{classification}  {core.MaxMhz,5}    {core.LogicalCore,3}      {core.PhysicalCore,3}       {physical}");
        }

        Logger.Info("");
    }
}