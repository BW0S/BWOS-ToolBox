using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class SystemMonitorService : IDisposable
{
    private readonly SystemUsageReader _usageReader = new();
    private readonly CpuTemperatureService _cpuTemperatureService;
    private readonly NvidiaSmiReader _nvidiaSmiReader;
    private bool _disposed;

    public SystemMonitorService(AppSettingsService settings, SensorDriverGuard driverGuard, LogService log)
    {
        _cpuTemperatureService = new CpuTemperatureService(settings, driverGuard, log);
        _nvidiaSmiReader = new NvidiaSmiReader(log);
    }

    public async Task<SystemMetrics> ReadAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return new SystemMetrics();
        }

        var cpuUsage = _usageReader.ReadCpuUsagePercent();
        var memory = _usageReader.ReadMemoryUsage();
        var disks = _usageReader.ReadDiskUsages();
        var cpuTemperatureTask = Task.Run(() => _cpuTemperatureService.Read(), cancellationToken);
        var nvidiaTask = _nvidiaSmiReader.TryReadAsync(cancellationToken);

        var cpuTemperature = await cpuTemperatureTask;
        var nvidia = await nvidiaTask;

        return new SystemMetrics
        {
            CpuUsagePercent = RoundPercent(cpuUsage),
            CpuUsageText = $"{RoundPercent(cpuUsage):0}%",
            CpuTemperatureText = FormatCpuTemperature(cpuTemperature),
            CpuTemperatureBrush = TemperatureBrush(cpuTemperature.Celsius),

            GpuUsagePercent = RoundPercent(nvidia?.UsagePercent ?? 0),
            GpuUsageText = nvidia?.UsagePercent is double gpuUsage ? $"{RoundPercent(gpuUsage):0}%" : "GPU okunamadı",
            GpuTemperatureText = nvidia?.TemperatureC is double gpuTemperature ? $"{gpuTemperature:0}°C" : "GPU sıcaklığı okunamadı",
            GpuTemperatureBrush = TemperatureBrush(nvidia?.TemperatureC),

            RamUsagePercent = RoundPercent(memory.UsedPercent),
            RamUsageText = $"{RoundPercent(memory.UsedPercent):0}%",
            RamDetailsText = $"{BytesToGb(memory.UsedBytes):0.0} / {BytesToGb(memory.TotalBytes):0.0} GB",

            Disks = FormatDisks(disks),

            LastUpdatedText = DateTime.Now.ToString("HH:mm:ss")
        };
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _cpuTemperatureService.Dispose();
    }

    private static double RoundPercent(double value)
    {
        return Math.Clamp(Math.Round(value, 1), 0, 100);
    }

    private static double BytesToGb(ulong bytes)
    {
        return bytes / 1024d / 1024d / 1024d;
    }

    private static string FormatCpuTemperature(CpuTemperatureResult result)
    {
        if (result.IsOff)
        {
            return "Kapalı";
        }

        return result.Celsius.HasValue ? $"{result.Celsius.Value:0}°C" : "CPU sensörü okunamadı";
    }

    private static string TemperatureBrush(double? temperatureC)
    {
        if (!temperatureC.HasValue)
        {
            return SystemMetrics.NormalTemperatureBrush;
        }

        if (temperatureC.Value > 90)
        {
            return SystemMetrics.CriticalTemperatureBrush;
        }

        return temperatureC.Value > 80
            ? SystemMetrics.WarningTemperatureBrush
            : SystemMetrics.NormalTemperatureBrush;
    }

    private static IReadOnlyList<DiskMetric> FormatDisks(IReadOnlyList<DiskUsage> disks)
    {
        if (disks.Count == 0)
        {
            return new[]
            {
                new DiskMetric
                {
                    Name = "Disk",
                    UsageText = "Okunamadı",
                    DetailsText = "Hazır disk bulunamadı"
                }
            };
        }

        return disks
            .OrderBy(disk => disk.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(disk => new DiskMetric
            {
                Name = disk.Name,
                UsedPercent = RoundPercent(disk.UsedPercent),
                UsageText = $"{RoundPercent(disk.UsedPercent):0}%",
                DetailsText = $"{BytesToGb(disk.UsedBytes):0.0} GB kullanılan / {BytesToGb(disk.FreeBytes):0.0} GB boş / {BytesToGb(disk.TotalBytes):0.0} GB toplam"
            })
            .ToList();
    }
}


