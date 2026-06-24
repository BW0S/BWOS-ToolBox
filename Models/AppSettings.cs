namespace BWOSToolbox.Models;

public sealed class AppSettings
{
    public CpuTemperatureMode CpuTemperatureMode { get; set; } = CpuTemperatureMode.Safe;
    public LogCleanupMode LogCleanupMode { get; set; } = LogCleanupMode.Off;
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.Dark;
    public bool AdvancedSensorConsent { get; set; }
    public bool SensorDebugEnabled { get; set; }
    public double WindowWidth { get; set; } = 1280;
    public double WindowHeight { get; set; } = 820;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public bool WindowMaximized { get; set; }
}

