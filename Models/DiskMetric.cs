namespace BWOSToolbox.Models;

public sealed class DiskMetric
{
    public string Name { get; init; } = "";
    public double UsedPercent { get; init; }
    public string UsageText { get; init; } = "Yükleniyor...";
    public string DetailsText { get; init; } = "Disk bilgisi bekleniyor";
}
