using System.IO;

namespace BWOSToolbox.Services;

public sealed class AppPaths
{
    public AppPaths(string? baseDirectory = null)
    {
        BaseDirectory = Path.GetFullPath(baseDirectory ?? AppContext.BaseDirectory);
        BatDirectory = Path.Combine(BaseDirectory, "Batlar");
        SettingsDirectory = Path.Combine(BaseDirectory, "Ayarlar");
        LogDirectory = Path.Combine(BaseDirectory, "Loglar");
        LibDirectory = Path.Combine(BaseDirectory, "Libs");
        ToolsConfigPath = Path.Combine(SettingsDirectory, "tools.json");
    }

    public string BaseDirectory { get; }
    public string BatDirectory { get; }
    public string SettingsDirectory { get; }
    public string LogDirectory { get; }
    public string LibDirectory { get; }
    public string ToolsConfigPath { get; }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(BatDirectory);
        Directory.CreateDirectory(SettingsDirectory);
        Directory.CreateDirectory(LogDirectory);
        Directory.CreateDirectory(LibDirectory);
    }
}

