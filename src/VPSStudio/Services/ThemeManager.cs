using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using VPSStudio.Models;

namespace VPSStudio.Services;

public static class ThemeManager
{
    public static bool IsLight { get; private set; }
    public static IBrush DialogBackground => Brush.Parse(IsLight ? "#FFFFFF" : "#17151B");
    public static IBrush PrimaryText => Brush.Parse(IsLight ? "#1C2938" : "#F4EDF0");
    public static IBrush SecondaryText => Brush.Parse(IsLight ? "#52657B" : "#AABBD0");
    public static IBrush MutedText => Brush.Parse(IsLight ? "#687B91" : "#927F88");

    private static readonly IReadOnlyDictionary<string, string> DarkPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#0B0B10",
        ["HeaderBackgroundBrush"] = "#121116",
        ["PanelBackgroundBrush"] = "#17151B",
        ["EditorBackgroundBrush"] = "#101015",
        ["PanelHeaderBackgroundBrush"] = "#1B171E",
        ["TerminalBackgroundBrush"] = "#0C0D11",
        ["BorderBrush"] = "#33242C",
        ["PrimaryTextBrush"] = "#F4EDF0",
        ["SecondaryTextBrush"] = "#D1C2C7",
        ["MutedTextBrush"] = "#927F88",
        ["ControlBackgroundBrush"] = "#211B21",
        ["ControlHoverBrush"] = "#322129",
        ["SelectionBackgroundBrush"] = "#492330"
    };

    private static readonly IReadOnlyDictionary<string, string> LightPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#F2F5FA",
        ["HeaderBackgroundBrush"] = "#FFFFFF",
        ["PanelBackgroundBrush"] = "#FFFFFF",
        ["EditorBackgroundBrush"] = "#F8FAFD",
        ["PanelHeaderBackgroundBrush"] = "#EAF0F7",
        ["TerminalBackgroundBrush"] = "#F8FAFD",
        ["BorderBrush"] = "#D7E1EC",
        ["PrimaryTextBrush"] = "#1C2938",
        ["SecondaryTextBrush"] = "#34465B",
        ["MutedTextBrush"] = "#687B91",
        ["ControlBackgroundBrush"] = "#EAF0F7",
        ["ControlHoverBrush"] = "#DCE7F2",
        ["SelectionBackgroundBrush"] = "#D8E9FA"
    };

    private static readonly IReadOnlyDictionary<string, (string Normal, string Hover, string Border, string Status)> Accents =
        new Dictionary<string, (string, string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["crimson"] = ("#B72E45", "#D13D50", "#E05263", "#48212C"),
            ["red"] = ("#A92335", "#C83245", "#E04D5C", "#451A25"),
            ["purple"] = ("#7252B5", "#8668CA", "#A18BDD", "#513B82"),
            ["teal"] = ("#16858B", "#20A5AB", "#55BFC3", "#11666B"),
            ["green"] = ("#28784B", "#32945B", "#59B879", "#1E5336")
        };

    public static void Apply(AppPreferences preferences)
    {
        if (Application.Current is not { } app)
            return;

        var isLight = preferences.Theme.Equals("light", StringComparison.OrdinalIgnoreCase);
        IsLight = isLight;
        app.RequestedThemeVariant = isLight ? ThemeVariant.Light : ThemeVariant.Dark;
        var palette = isLight ? LightPalette : DarkPalette;

        foreach (var pair in palette)
            app.Resources[pair.Key] = new SolidColorBrush(Color.Parse(pair.Value));

        var accent = Accents.TryGetValue(preferences.Accent, out var selected) ? selected : Accents["crimson"];
        app.Resources["AccentBrush"] = new SolidColorBrush(Color.Parse(accent.Normal));
        app.Resources["AccentHoverBrush"] = new SolidColorBrush(Color.Parse(accent.Hover));
        app.Resources["AccentBorderBrush"] = new SolidColorBrush(Color.Parse(accent.Border));
        app.Resources["StatusBarBrush"] = new SolidColorBrush(Color.Parse(accent.Status));
        app.Resources["AccentForegroundBrush"] = new SolidColorBrush(Colors.White);
    }
}
