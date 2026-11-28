using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using VPSStudio.Models;

namespace VPSStudio.Services;

public static class ThemeManager
{
    public static bool IsLight { get; private set; }
    public static IBrush DialogBackground => Brush.Parse(IsLight ? "#FFFFFF" : "#151F2B");
    public static IBrush PrimaryText => Brush.Parse(IsLight ? "#1C2938" : "#E4EAF2");
    public static IBrush SecondaryText => Brush.Parse(IsLight ? "#52657B" : "#AABBD0");
    public static IBrush MutedText => Brush.Parse(IsLight ? "#66788E" : "#91A2B8");

    private static readonly IReadOnlyDictionary<string, string> DarkPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#101720",
        ["HeaderBackgroundBrush"] = "#141D29",
        ["PanelBackgroundBrush"] = "#151F2B",
        ["EditorBackgroundBrush"] = "#111923",
        ["PanelHeaderBackgroundBrush"] = "#172230",
        ["TerminalBackgroundBrush"] = "#131C27",
        ["BorderBrush"] = "#29384B",
        ["PrimaryTextBrush"] = "#E4EAF2",
        ["SecondaryTextBrush"] = "#D2DFED",
        ["MutedTextBrush"] = "#91A2B8",
        ["ControlBackgroundBrush"] = "#202B3A",
        ["ControlHoverBrush"] = "#2B3B50",
        ["SelectionBackgroundBrush"] = "#263A51"
    };

    private static readonly IReadOnlyDictionary<string, string> LightPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#F3F6FB",
        ["HeaderBackgroundBrush"] = "#FFFFFF",
        ["PanelBackgroundBrush"] = "#FFFFFF",
        ["EditorBackgroundBrush"] = "#F8FAFD",
        ["PanelHeaderBackgroundBrush"] = "#EDF2F8",
        ["TerminalBackgroundBrush"] = "#F8FAFD",
        ["BorderBrush"] = "#D6E0EB",
        ["PrimaryTextBrush"] = "#1C2938",
        ["SecondaryTextBrush"] = "#34465B",
        ["MutedTextBrush"] = "#66788E",
        ["ControlBackgroundBrush"] = "#E8EEF5",
        ["ControlHoverBrush"] = "#DCE7F2",
        ["SelectionBackgroundBrush"] = "#D9E9F8"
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
