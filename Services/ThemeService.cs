using System.Windows;
using System.Windows.Media;
using BWOSToolbox.Models;
using Microsoft.Win32;

namespace BWOSToolbox.Services;

public static class ThemeService
{
    public static void Apply(ResourceDictionary resources, AppThemeMode mode, LogService? log = null)
    {
        try
        {
            var resolvedMode = mode == AppThemeMode.System ? ResolveSystemTheme() : mode;
            ApplyPalette(resources, resolvedMode == AppThemeMode.Light ? LightPalette : DarkPalette);
        }
        catch (Exception exception)
        {
            log?.Error("Tema uygulanamadı; varsayılan koyu tema kullanılacak.", exception);
            TryApplyFallbackDarkTheme(resources, log);
        }
    }

    private static void TryApplyFallbackDarkTheme(ResourceDictionary resources, LogService? log)
    {
        try
        {
            ApplyPalette(resources, DarkPalette);
        }
        catch (Exception exception)
        {
            log?.Error("Varsayılan koyu tema uygulanamadı.", exception);
        }
    }

    private static void ApplyPalette(ResourceDictionary resources, IReadOnlyDictionary<string, string> palette)
    {
        foreach (var (key, color) in palette)
        {
            if (ColorConverter.ConvertFromString(color) is Color convertedColor)
            {
                resources[key] = new SolidColorBrush(convertedColor);
            }
        }
    }

    private static AppThemeMode ResolveSystemTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int lightTheme && lightTheme == 1
                ? AppThemeMode.Light
                : AppThemeMode.Dark;
        }
        catch
        {
            return AppThemeMode.Dark;
        }
    }

    private static readonly IReadOnlyDictionary<string, string> DarkPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#101218",
        ["SidebarBrush"] = "#151922",
        ["PanelBrush"] = "#191E28",
        ["CardBrush"] = "#202633",
        ["CardHoverBrush"] = "#252C3B",
        ["BorderBrushSoft"] = "#303746",
        ["TextPrimaryBrush"] = "#F5F7FB",
        ["TextMutedBrush"] = "#9AA4B5",
        ["AccentBrush"] = "#4CD4B0",
        ["AccentBlueBrush"] = "#6AA9FF",
        ["WarningBrush"] = "#F6C85F",
        ["CriticalBrush"] = "#F87171",
        ["ButtonBrush"] = "#2A3140",
        ["ButtonHoverBrush"] = "#343C4E",
        ["ButtonPressedBrush"] = "#232A38",
        ["AccentButtonBrush"] = "#2A6F62",
        ["AccentButtonHoverBrush"] = "#23836F",
        ["InputBrush"] = "#151A23",
        ["TitleBarBrush"] = "#11151D",
        ["TitleBadgeBrush"] = "#1F2D37",
        ["TitleBadgeBorderBrush"] = "#2E4A4D",
        ["StatusPanelBrush"] = "#10151D",
        ["IconPanelBrush"] = "#24384A",
        ["ComboItemHoverBrush"] = "#263246",
        ["ComboItemSelectedBrush"] = "#2A6F62",
        ["ScrollThumbBrush"] = "#3B4658",
        ["ScrollThumbHoverBrush"] = "#59657A",
        ["SwitchTrackBrush"] = "#343C4E",
        ["SurfaceBrush"] = "#151A23"
    };

    private static readonly IReadOnlyDictionary<string, string> LightPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#F4F6F8",
        ["SidebarBrush"] = "#FFFFFF",
        ["PanelBrush"] = "#F8FAFC",
        ["CardBrush"] = "#FFFFFF",
        ["CardHoverBrush"] = "#F2F5F9",
        ["BorderBrushSoft"] = "#D7DEE8",
        ["TextPrimaryBrush"] = "#111827",
        ["TextMutedBrush"] = "#5F6B7A",
        ["AccentBrush"] = "#0F8A73",
        ["AccentBlueBrush"] = "#2563EB",
        ["WarningBrush"] = "#B7791F",
        ["CriticalBrush"] = "#DC2626",
        ["ButtonBrush"] = "#EEF2F7",
        ["ButtonHoverBrush"] = "#E2E8F0",
        ["ButtonPressedBrush"] = "#CBD5E1",
        ["AccentButtonBrush"] = "#0F8A73",
        ["AccentButtonHoverBrush"] = "#0C6F5D",
        ["InputBrush"] = "#FFFFFF",
        ["TitleBarBrush"] = "#FFFFFF",
        ["TitleBadgeBrush"] = "#EEF6F8",
        ["TitleBadgeBorderBrush"] = "#CDE8E7",
        ["StatusPanelBrush"] = "#F3F6FA",
        ["IconPanelBrush"] = "#EAF2FF",
        ["ComboItemHoverBrush"] = "#EAF2FF",
        ["ComboItemSelectedBrush"] = "#D8F5ED",
        ["ScrollThumbBrush"] = "#C5CEDA",
        ["ScrollThumbHoverBrush"] = "#9AA8BA",
        ["SwitchTrackBrush"] = "#CBD5E1",
        ["SurfaceBrush"] = "#F7F9FC"
    };
}
