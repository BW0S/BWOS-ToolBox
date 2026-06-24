using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly AppPaths _paths;
    private readonly LogService _log;
    private readonly string _settingsPath;

    public AppSettingsService(AppPaths paths, LogService log)
    {
        _paths = paths;
        _log = log;
        _settingsPath = Path.Combine(_paths.SettingsDirectory, "appsettings.json");
        Current = Load();
    }

    public event Action? SettingsChanged;

    public AppSettings Current { get; private set; }

    public void SetCpuTemperatureMode(CpuTemperatureMode mode)
    {
        if (Current.CpuTemperatureMode == mode)
        {
            return;
        }

        Current.CpuTemperatureMode = mode;
        Save();
        SettingsChanged?.Invoke();
    }

    public void SetLogCleanupMode(LogCleanupMode mode)
    {
        if (Current.LogCleanupMode == mode)
        {
            return;
        }

        Current.LogCleanupMode = mode;
        Save();
        SettingsChanged?.Invoke();
    }

    public void SetThemeMode(AppThemeMode mode)
    {
        if (Current.ThemeMode == mode)
        {
            return;
        }

        Current.ThemeMode = mode;
        Save();
        SettingsChanged?.Invoke();
    }

    public void SetAdvancedSensorConsent(bool value)
    {
        if (Current.AdvancedSensorConsent == value)
        {
            return;
        }

        Current.AdvancedSensorConsent = value;
        Save();
        SettingsChanged?.Invoke();
    }

    public void SetSensorDebugEnabled(bool value)
    {
        if (Current.SensorDebugEnabled == value)
        {
            return;
        }

        Current.SensorDebugEnabled = value;
        Save();
        SettingsChanged?.Invoke();
    }

    public void SaveWindowPlacement(
        double width,
        double height,
        double left,
        double top,
        bool maximized)
    {
        Current.WindowWidth = Math.Clamp(width, 1100, 3840);
        Current.WindowHeight = Math.Clamp(height, 720, 2160);
        Current.WindowLeft = left;
        Current.WindowTop = top;
        Current.WindowMaximized = maximized;
        Save();
    }

    public void DisableCpuTemperatureMode(string reason)
    {
        Current.CpuTemperatureMode = CpuTemperatureMode.Off;
        Save();
        _log.Warning($"CPU sıcaklığı modu kapatıldı: {reason}");
        SettingsChanged?.Invoke();
    }

    private AppSettings Load()
    {
        _paths.EnsureDirectories();

        if (!File.Exists(_settingsPath))
        {
            var defaults = new AppSettings();
            Save(defaults);
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch (Exception exception)
        {
            _log.Error("appsettings.json okunamadı, güvenli varsayılanlar kullanılacak.", exception);
            return new AppSettings();
        }
    }

    private void Save()
    {
        Save(Current);
    }

    private void Save(AppSettings settings)
    {
        _paths.EnsureDirectories();
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(_settingsPath, json);
    }
}


