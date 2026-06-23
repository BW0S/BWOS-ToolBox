namespace BWOSToolbox.Models;

public sealed class QuickToolAction
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string IconGlyph { get; init; }
    public bool RequiresAdmin { get; init; }
}

