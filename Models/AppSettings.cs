namespace BWOSToolbox.Models;

public sealed class AppSettings
{
    public CpuTemperatureMode CpuTemperatureMode { get; set; } = CpuTemperatureMode.Safe;
    public LogCleanupMode LogCleanupMode { get; set; } = LogCleanupMode.Off;
}

