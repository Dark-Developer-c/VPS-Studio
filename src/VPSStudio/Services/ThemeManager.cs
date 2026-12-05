using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using VPSStudio.Models;

namespace VPSStudio.Services;

public static class ThemeManager
{
    public static bool IsLight { get; private set; }
    public static IBrush DialogBackground => Brush.Parse(IsLight ? "#FFFFFF" : "#142033");
    public static IBrush PrimaryText => Brush.Parse(IsLight ? "#1C2938" : "#EAF1FA");
    public static IBrush SecondaryText => Brush.Parse(IsLight ? "#52657B" : "#AABBD0");
    public static IBrush MutedText => Brush.Parse(IsLight ? "#687B91" : "#8FA4BE");

    private static readonly IReadOnlyDictionary<string, string> DarkPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#0D1420",
        ["HeaderBackgroundBrush"] = "#111B29",
        ["PanelBackgroundBrush"] = "#142033",
        ["EditorBackgroundBrush"] = "#0F1826",
        ["PanelHeaderBackgroundBrush"] = "#18263A",
        ["TerminalBackgroundBrush"] = "#0D1724",
        ["BorderBrush"] = "#293B55",
        ["PrimaryTextBrush"] = "#EAF1FA",
        ["SecondaryTextBrush"] = "#C8D6E8",
        ["MutedTextBrush"] = "#8FA4BE",
        ["ControlBackgroundBrush"] = "#1D2B40",
        ["ControlHoverBrush"] = "#2A3D58",
        ["SelectionBackgroundBrush"] = "#254B70"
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
            ["blue"] = ("#246CB4", "#2D82D2", "#3989D7", "#1E5F93"),
            ["purple"] = ("#7252B5", "#8668CA", "#A18BDD", "#513B82"),
            ["teal"] = ("#16858B", "#20A5AB", "#55BFC3", "#11666B"),
            ["green"] = ("#2F8052", "#3B9963", "#67B982", "#245F3D")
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

        var accent = Accents.TryGetValue(preferences.Accent, out var selected) ? selected : Accents["blue"];
        app.Resources["AccentBrush"] = new SolidColorBrush(Color.Parse(accent.Normal));
        app.Resources["AccentHoverBrush"] = new SolidColorBrush(Color.Parse(accent.Hover));
        app.Resources["AccentBorderBrush"] = new SolidColorBrush(Color.Parse(accent.Border));
        app.Resources["StatusBarBrush"] = new SolidColorBrush(Color.Parse(accent.Status));
        app.Resources["AccentForegroundBrush"] = new SolidColorBrush(Colors.White);
    }
}
