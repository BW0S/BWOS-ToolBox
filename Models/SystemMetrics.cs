namespace BWOSToolbox.Models;

public sealed class SystemMetrics
{
    public const string NormalTemperatureBrush = "#9AA4B5";
    public const string WarningTemperatureBrush = "#F6C85F";
    public const string CriticalTemperatureBrush = "#F87171";

    public double CpuUsagePercent { get; init; }
    public string CpuUsageText { get; init; } = "Yükleniyor...";
    public string CpuTemperatureText { get; init; } = "CPU bilgisi bekleniyor";
    public string CpuTemperatureBrush { get; init; } = NormalTemperatureBrush;

    public double GpuUsagePercent { get; init; }
    public string GpuUsageText { get; init; } = "Yükleniyor...";
    public string GpuTemperatureText { get; init; } = "GPU bilgisi bekleniyor";
    public string GpuTemperatureBrush { get; init; } = NormalTemperatureBrush;

    public double RamUsagePercent { get; init; }
    public string RamUsageText { get; init; } = "Yükleniyor...";
    public string RamDetailsText { get; init; } = "RAM bilgisi bekleniyor";

    public IReadOnlyList<DiskMetric> Disks { get; init; } = new[]
    {
        new DiskMetric()
    };
    public string DiskSummaryText { get; init; } = "Yükleniyor...";
    public string DiskDetailsText { get; init; } = "Disk bilgisi bekleniyor";

    public string LastUpdatedText { get; init; } = "Yükleniyor";
}


