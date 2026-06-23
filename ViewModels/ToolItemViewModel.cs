using System.IO;
using BWOSToolbox.Models;

namespace BWOSToolbox.ViewModels;

public sealed class ToolItemViewModel : ObservableObject
{
    private readonly string _batDirectory;

    public ToolItemViewModel(ToolDefinition definition, string batDirectory)
    {
        Definition = definition;
        _batDirectory = batDirectory;
    }

    public ToolDefinition Definition { get; }

    public string File => Definition.File;
    public string Name => string.IsNullOrWhiteSpace(Definition.Name) ? Path.GetFileNameWithoutExtension(File) : Definition.Name;
    public string Description => Definition.Description;
    public string Category => Definition.Category;
    public bool AdminRecommended => Definition.AdminRecommended;
    public bool RunInVisibleConsole => Definition.RunInVisibleConsole;
    public string FullPath => Path.Combine(_batDirectory, File);
    public bool Exists => System.IO.File.Exists(FullPath);

    public string AdminHint => AdminRecommended ? "Admin gerekir" : "Normal";
}


