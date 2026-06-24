using System.IO;

namespace BWOSToolbox.Services;

public sealed class AppPaths
{
    public const string DataRootEnvironmentVariable = "BWOS_TOOLBOX_DATA_ROOT";

    public AppPaths(string? baseDirectory = null, string? dataDirectory = null)
    {
        BaseDirectory = Path.GetFullPath(baseDirectory ?? AppContext.BaseDirectory);
        DataDirectory = Path.GetFullPath(dataDirectory ?? ResolveDataDirectory());
        BatDirectory = Path.Combine(DataDirectory, "Batlar");
        SettingsDirectory = Path.Combine(DataDirectory, "Ayarlar");
        LogDirectory = Path.Combine(DataDirectory, "Loglar");
        SensorRuntimeDirectory = Path.Combine(DataDirectory, "SensorRuntime");
        LibDirectory = Path.Combine(BaseDirectory, "Libs");
        ToolsConfigPath = Path.Combine(SettingsDirectory, "tools.json");
    }

    public string BaseDirectory { get; }
    public string DataDirectory { get; }
    public string BatDirectory { get; }
    public string SettingsDirectory { get; }
    public string LogDirectory { get; }
    public string SensorRuntimeDirectory { get; }
    public string LibDirectory { get; }
    public string ToolsConfigPath { get; }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(BatDirectory);
        Directory.CreateDirectory(SettingsDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(LibDirectory);
    }

    public static string ResolveDataDirectory()
    {
        var configuredRoot = Environment.GetEnvironmentVariable(DataRootEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configuredRoot))
        {
            return Path.GetFullPath(AppContext.BaseDirectory);
        }

        try
        {
            return Path.GetFullPath(Environment.ExpandEnvironmentVariables(configuredRoot));
        }
        catch
        {
            return Path.GetFullPath(AppContext.BaseDirectory);
        }
    }
}

