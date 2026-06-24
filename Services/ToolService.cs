using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class ToolService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly AppPaths _paths;
    private readonly LogService _log;

    public ToolService(AppPaths paths, LogService log)
    {
        _paths = paths;
        _log = log;
    }

    public IReadOnlyList<ToolDefinition> LoadTools()
    {
        _paths.EnsureDirectories();

        var batFiles = Directory
            .EnumerateFiles(_paths.BatDirectory, "*.bat", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(file => !string.IsNullOrWhiteSpace(file))
            .Cast<string>()
            .OrderBy(file => file, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var definitions = LoadConfiguredTools();
        var byFile = definitions
            .GroupBy(tool => tool.File, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var merged = new List<ToolDefinition>();
        var changed = !File.Exists(_paths.ToolsConfigPath);

        foreach (var file in batFiles)
        {
            if (byFile.TryGetValue(file, out var configured))
            {
                merged.Add(Normalize(configured, file));
            }
            else
            {
                merged.Add(CreateDefaultDefinition(file));
                changed = true;
            }
        }

        if (changed)
        {
            SaveTools(merged);
            _log.Technical("tools.json güncellendi.");
        }

        return merged;
    }

    public void SaveTools(IReadOnlyList<ToolDefinition> tools)
    {
        _paths.EnsureDirectories();
        var json = JsonSerializer.Serialize(tools, JsonOptions);
        File.WriteAllText(_paths.ToolsConfigPath, json);
    }

    private List<ToolDefinition> LoadConfiguredTools()
    {
        if (!File.Exists(_paths.ToolsConfigPath))
        {
            return new List<ToolDefinition>();
        }

        try
        {
            var json = File.ReadAllText(_paths.ToolsConfigPath);
            return JsonSerializer.Deserialize<List<ToolDefinition>>(json, JsonOptions) ?? new List<ToolDefinition>();
        }
        catch (Exception exception)
        {
            _log.Error("tools.json okunamadı, BAT dosyalarından yeni liste hazırlanıyor.", exception);
            return new List<ToolDefinition>();
        }
    }

    private static ToolDefinition Normalize(ToolDefinition tool, string actualFile)
    {
        tool.File = actualFile;
        tool.Name = string.IsNullOrWhiteSpace(tool.Name) ? Path.GetFileNameWithoutExtension(actualFile) : tool.Name.Trim();
        tool.Description = string.IsNullOrWhiteSpace(tool.Description) ? "Bu araç için açıklama eklenmedi." : tool.Description.Trim();
        tool.Category = string.IsNullOrWhiteSpace(tool.Category) ? GuessCategory(actualFile) : tool.Category.Trim();
        return tool;
    }

    private static ToolDefinition CreateDefaultDefinition(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file).Replace('_', ' ');
        var lower = file.ToLowerInvariant();

        if (lower.Contains("cleaner"))
        {
            return new ToolDefinition
            {
                File = file,
                Name = "Windows Cleaner",
                Description = "Temp, Windows Temp, Windows Update indirme önbelleği ve hata raporu kalıntılarını temizler.",
                Category = "Sistem Bakım",
                AdminRecommended = true
            };
        }

        if (lower.Contains("sistem") || lower.Contains("dism") || lower.Contains("sfc"))
        {
            return new ToolDefinition
            {
                File = file,
                Name = "Windows Sistem Dosya Düzeltici",
                Description = "DISM RestoreHealth ve SFC Scannow ile Windows sistem dosyalarını onarır.",
                Category = "Sistem Bakım",
                AdminRecommended = true
            };
        }

        if (lower.Contains("tracert"))
        {
            return new ToolDefinition
            {
                File = file,
                Name = "Tracert Test",
                Description = "8.8.8.8 adresine sürekli tracert testi atar. Durdurmak için açılan pencereyi kapat.",
                Category = "Ağ Testleri",
                AdminRecommended = false,
                RunInVisibleConsole = true
            };
        }

        return new ToolDefinition
        {
            File = file,
            Name = name,
            Description = "Batlar klasöründen otomatik eklenen araç.",
            Category = GuessCategory(file),
            AdminRecommended = false
        };
    }

    private static string GuessCategory(string file)
    {
        var lower = file.ToLowerInvariant();
        return lower.Contains("dns") || lower.Contains("tracert") || lower.Contains("ping") || lower.Contains("network")
            ? "Ağ Testleri"
            : "Sistem Bakım";
    }
}


