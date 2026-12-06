using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using VPSStudio.Models;

namespace VPSStudio.Services;

public static class ThemeManager
{
    public static bool IsLight { get; private set; }
    public static IBrush DialogBackground => Brush.Parse(IsLight ? "#FFFFFF" : "#17151B");
    public static IBrush PrimaryText => Brush.Parse(IsLight ? "#281D21" : "#F4EDF0");
    public static IBrush SecondaryText => Brush.Parse(IsLight ? "#514148" : "#D1C2C7");
    public static IBrush MutedText => Brush.Parse(IsLight ? "#846F78" : "#927F88");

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
        ["AppBackgroundBrush"] = "#F8F3F4",
        ["HeaderBackgroundBrush"] = "#FFFFFF",
        ["PanelBackgroundBrush"] = "#FFFFFF",
        ["EditorBackgroundBrush"] = "#FFF9FA",
        ["PanelHeaderBackgroundBrush"] = "#F4E9EC",
        ["TerminalBackgroundBrush"] = "#FFF9FA",
        ["BorderBrush"] = "#E6D3D9",
        ["PrimaryTextBrush"] = "#281D21",
        ["SecondaryTextBrush"] = "#514148",
        ["MutedTextBrush"] = "#846F78",
        ["ControlBackgroundBrush"] = "#F5EAED",
        ["ControlHoverBrush"] = "#EEDDE2",
        ["SelectionBackgroundBrush"] = "#F2D8DF"
    };

    private static readonly IReadOnlyDictionary<string, string> OledPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#030405",
        ["HeaderBackgroundBrush"] = "#08090C",
        ["PanelBackgroundBrush"] = "#0D0F12",
        ["EditorBackgroundBrush"] = "#06080B",
        ["PanelHeaderBackgroundBrush"] = "#111419",
        ["TerminalBackgroundBrush"] = "#020304",
        ["BorderBrush"] = "#242830",
        ["PrimaryTextBrush"] = "#F2F4F7",
        ["SecondaryTextBrush"] = "#BCC4CE",
        ["MutedTextBrush"] = "#7D8794",
        ["ControlBackgroundBrush"] = "#14181E",
        ["ControlHoverBrush"] = "#202831",
        ["SelectionBackgroundBrush"] = "#26313D"
    };

    private static readonly IReadOnlyDictionary<string, string> WarmPalette = new Dictionary<string, string>
    {
        ["AppBackgroundBrush"] = "#15110F",
        ["HeaderBackgroundBrush"] = "#1B1512",
        ["PanelBackgroundBrush"] = "#211A16",
        ["EditorBackgroundBrush"] = "#171310",
        ["PanelHeaderBackgroundBrush"] = "#291E19",
        ["TerminalBackgroundBrush"] = "#100D0B",
        ["BorderBrush"] = "#46332A",
        ["PrimaryTextBrush"] = "#F5EDE6",
        ["SecondaryTextBrush"] = "#D7C6B9",
        ["MutedTextBrush"] = "#A18B7C",
        ["ControlBackgroundBrush"] = "#30231C",
        ["ControlHoverBrush"] = "#423027",
        ["SelectionBackgroundBrush"] = "#553A2B"
    };

    private static readonly IReadOnlyDictionary<string, (string Normal, string Hover, string Border, string Status)> Accents =
        new Dictionary<string, (string, string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["crimson"] = ("#B72E45", "#D13D50", "#E05263", "#48212C"),
            ["red"] = ("#A92335", "#C83245", "#E04D5C", "#451A25"),
            ["green"] = ("#28784B", "#32945B", "#59B879", "#1E5336"),
            ["violet"] = ("#7043A8", "#8454C6", "#B28AF2", "#33234D"),
            ["amber"] = ("#98631A", "#B77B24", "#E4A84B", "#513B1C"),
            ["rose"] = ("#A94362", "#C85678", "#E5849C", "#4B2636")
        };

    public static void Apply(AppPreferences preferences)
    {
        if (Application.Current is not { } app)
            return;

        var theme = (preferences.Theme ?? "dark").ToLowerInvariant();
        IsLight = theme == "light";
        app.RequestedThemeVariant = IsLight ? ThemeVariant.Light : ThemeVariant.Dark;

        var selectedPalette = theme switch
        {
            "light" => LightPalette,
            "oled" => OledPalette,
            "warm" => WarmPalette,
            _ => DarkPalette
        };
        var palette = new Dictionary<string, string>(selectedPalette);

        var contrast = (preferences.SurfaceContrast ?? "normal").ToLowerInvariant();
        if (contrast == "high")
            palette["BorderBrush"] = IsLight ? "#C9B6BE" : theme == "warm" ? "#6A4D3D" : "#59616D";
        else if (contrast == "low")
            palette["BorderBrush"] = IsLight ? "#F0E7EA" : theme == "warm" ? "#352820" : "#252A31";

        foreach (var pair in palette)
            app.Resources[pair.Key] = new SolidColorBrush(Color.Parse(pair.Value));

        var accent = ResolveAccent(preferences);
        SetBrush(app, "AccentBrush", accent.Normal);
        SetBrush(app, "AccentHoverBrush", accent.Hover);
        SetBrush(app, "AccentBorderBrush", accent.Border);
        SetBrush(app, "StatusBarBrush", accent.Status);
        SetBrush(app, "AccentForegroundBrush", IsBright(accent.Normal) ? "#1A1416" : "#FFFFFF");

        SetBrush(app, "DangerBrush", IsLight ? "#BD3043" : "#F08A98");
        SetBrush(app, "DangerHoverBrush", IsLight ? "#FBE7EA" : "#44232B");
        SetBrush(app, "DangerBorderBrush", IsLight ? "#E9B8C0" : "#74404A");

        var scale = Math.Clamp(double.IsFinite(preferences.UiScale) ? preferences.UiScale : 1.0, 0.85, 1.20);
        var baseFontSize = Math.Clamp(double.IsFinite(preferences.UiFontSize) ? preferences.UiFontSize : 12, 10, 16);
        var density = (preferences.UiDensity ?? "comfortable").ToLowerInvariant();

        var buttonHeight = density switch { "compact" => 29d, "spacious" => 37d, _ => 33d };
        var buttonHorizontal = density switch { "compact" => 9d, "spacious" => 14d, _ => 11d };
        var buttonVertical = density switch { "compact" => 5d, "spacious" => 9d, _ => 7d };
        var itemHorizontal = density switch { "compact" => 8d, "spacious" => 13d, _ => 10d };
        var itemVertical = density switch { "compact" => 5d, "spacious" => 10d, _ => 7d };
        var iconSize = density switch { "compact" => 27d, "spacious" => 36d, _ => 31d };

        var cornerStyle = (preferences.CornerStyle ?? "soft").ToLowerInvariant();
        var controlRadius = cornerStyle switch { "sharp" => 4d, "rounded" => 13d, _ => 8d };
        var panelRadius = cornerStyle switch { "sharp" => 7d, "rounded" => 17d, _ => 12d };

        app.Resources["UiFontFamily"] = new FontFamily(string.IsNullOrWhiteSpace(preferences.UiFontFamily) ? "Segoe UI" : preferences.UiFontFamily);
        app.Resources["UiFontSize"] = baseFontSize * scale;
        app.Resources["ButtonFontSize"] = (baseFontSize - 0.2) * scale;
        app.Resources["ControlFontSize"] = (baseFontSize - 0.2) * scale;
        app.Resources["ButtonMinHeight"] = buttonHeight * scale;
        app.Resources["ButtonPadding"] = new Thickness(buttonHorizontal * scale, buttonVertical * scale);
        app.Resources["ToolbarButtonPadding"] = new Thickness((buttonHorizontal + 1) * scale, buttonVertical * scale);
        app.Resources["ControlCornerRadius"] = new CornerRadius(controlRadius * scale);
        app.Resources["PanelCornerRadius"] = new CornerRadius(panelRadius * scale);
        app.Resources["ListItemPadding"] = new Thickness(itemHorizontal * scale, itemVertical * scale);
        app.Resources["IconButtonSize"] = iconSize * scale;

        var buttonStyle = (preferences.ButtonStyle ?? "filled").ToLowerInvariant();
        app.Resources["ButtonDefaultBackgroundBrush"] = buttonStyle == "filled"
            ? new SolidColorBrush(Color.Parse(palette["ControlBackgroundBrush"]))
            : Brushes.Transparent;
        app.Resources["ButtonDefaultBorderBrush"] = buttonStyle == "minimal"
            ? Brushes.Transparent
            : new SolidColorBrush(Color.Parse(palette["BorderBrush"]));
        app.Resources["ButtonDefaultBorderThickness"] = new Thickness(buttonStyle == "minimal" ? 0 : 1);

        var motion = (preferences.MotionStyle ?? "subtle").ToLowerInvariant();
        var duration = motion switch
        {
            "off" => TimeSpan.Zero,
            "expressive" => TimeSpan.FromMilliseconds(220),
            _ => TimeSpan.FromMilliseconds(125)
        };
        app.Resources["AnimationDuration"] = duration;
    }

    private static (string Normal, string Hover, string Border, string Status) ResolveAccent(AppPreferences preferences)
    {
        var accentName = (preferences.Accent ?? "crimson").ToLowerInvariant();
        if (accentName == "custom" && TryParseHex(preferences.CustomAccentHex, out var custom))
        {
            var hover = Lift(custom, 26);
            var border = Lift(custom, 54);
            var status = Color.FromRgb((byte)(custom.R * 0.28), (byte)(custom.G * 0.28), (byte)(custom.B * 0.28));
            return (ToHex(custom), ToHex(hover), ToHex(border), ToHex(status));
        }

        return Accents.TryGetValue(accentName, out var selected) ? selected : Accents["crimson"];
    }

    private static bool TryParseHex(string? value, out Color color)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(value) && value.Length == 7 && value[0] == '#')
            {
                color = Color.Parse(value);
                return true;
            }
        }
        catch { }

        color = Colors.Transparent;
        return false;
    }

    private static Color Lift(Color color, byte amount) => Color.FromRgb(
        (byte)Math.Min(255, color.R + amount),
        (byte)Math.Min(255, color.G + amount),
        (byte)Math.Min(255, color.B + amount));

    private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool IsBright(string hex)
    {
        var color = Color.Parse(hex);
        var luminance = (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;
        return luminance > 0.68;
    }

    private static void SetBrush(Application app, string key, string hex)
        => app.Resources[key] = new SolidColorBrush(Color.Parse(hex));
}
