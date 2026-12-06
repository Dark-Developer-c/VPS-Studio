using System.Text.Json;
using System.Text.RegularExpressions;
using VPSStudio.Models;

namespace VPSStudio.Services;

public sealed class AppPreferencesStore
{
    private readonly string _directory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DewVPS Studio");
    private string FilePath => Path.Combine(_directory, "preferences.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public AppPreferences Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppPreferences();

            var json = File.ReadAllText(FilePath);
            var preferences = JsonSerializer.Deserialize<AppPreferences>(json, JsonOptions) ?? new AppPreferences();
            Normalize(preferences);
            return preferences;
        }
        catch
        {
            // Corrupt preferences must never prevent the application from starting.
            return new AppPreferences();
        }
    }

    public void Save(AppPreferences preferences)
    {
        Normalize(preferences);
        Directory.CreateDirectory(_directory);
        var temporaryPath = FilePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(preferences, JsonOptions));

        if (File.Exists(FilePath))
            File.Replace(temporaryPath, FilePath, null, ignoreMetadataErrors: true);
        else
            File.Move(temporaryPath, FilePath);
    }

    private static void Normalize(AppPreferences preferences)
    {
        preferences.Language = string.Equals(preferences.Language ?? "en", "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
        preferences.Theme = (preferences.Theme ?? "dark").ToLowerInvariant() switch
        {
            "light" => "light",
            "oled" => "oled",
            "warm" => "warm",
            _ => "dark"
        };
        preferences.Accent = (preferences.Accent ?? "crimson").ToLowerInvariant() switch
        {
            "red" => "red",
            "green" => "green",
            "violet" => "violet",
            "amber" => "amber",
            "rose" => "rose",
            "custom" => "custom",
            _ => "crimson"
        };
        preferences.CustomAccentHex = Regex.IsMatch(preferences.CustomAccentHex ?? string.Empty, "^#[0-9A-Fa-f]{6}$")
            ? preferences.CustomAccentHex
            : "#E05263";

        preferences.UiFontFamily = preferences.UiFontFamily?.Trim() switch
        {
            "Aptos" => "Aptos",
            "Arial" => "Arial",
            "Tahoma" => "Tahoma",
            _ => "Segoe UI"
        };
        preferences.UiFontSize = double.IsFinite(preferences.UiFontSize)
            ? Math.Clamp(preferences.UiFontSize, 10, 16) : 12;
        preferences.UiScale = double.IsFinite(preferences.UiScale)
            ? Math.Clamp(preferences.UiScale, 0.85, 1.20) : 1.0;
        preferences.UiDensity = (preferences.UiDensity ?? "comfortable").ToLowerInvariant() switch
        {
            "compact" => "compact",
            "spacious" => "spacious",
            _ => "comfortable"
        };
        preferences.CornerStyle = (preferences.CornerStyle ?? "soft").ToLowerInvariant() switch
        {
            "sharp" => "sharp",
            "rounded" => "rounded",
            _ => "soft"
        };
        preferences.ButtonStyle = (preferences.ButtonStyle ?? "filled").ToLowerInvariant() switch
        {
            "outline" => "outline",
            "minimal" => "minimal",
            _ => "filled"
        };
        preferences.MotionStyle = (preferences.MotionStyle ?? "subtle").ToLowerInvariant() switch
        {
            "off" => "off",
            "expressive" => "expressive",
            _ => "subtle"
        };
        preferences.SurfaceContrast = (preferences.SurfaceContrast ?? "normal").ToLowerInvariant() switch
        {
            "low" => "low",
            "high" => "high",
            _ => "normal"
        };

        preferences.EditorFontFamily = preferences.EditorFontFamily?.Trim() switch
        {
            "Consolas" => "Consolas",
            "JetBrains Mono" => "JetBrains Mono",
            "Fira Code" => "Fira Code",
            "Cascadia Code" => "Cascadia Code",
            _ => "Cascadia Code"
        };
        preferences.EditorFontSize = double.IsFinite(preferences.EditorFontSize)
            ? Math.Clamp(preferences.EditorFontSize, 9, 28) : 13;
        preferences.EditorTheme = preferences.EditorTheme?.ToLowerInvariant() switch
        {
            "light" => "light",
            "midnight" => "midnight",
            _ => "dark"
        };
        preferences.EditorTabSize = preferences.EditorTabSize switch { 2 or 4 or 8 => preferences.EditorTabSize, _ => 4 };
        preferences.WindowWidth = double.IsFinite(preferences.WindowWidth) ? Math.Clamp(preferences.WindowWidth, 780, 3840) : 1360;
        preferences.WindowHeight = double.IsFinite(preferences.WindowHeight) ? Math.Clamp(preferences.WindowHeight, 540, 2160) : 900;
        preferences.ExplorerWidth = double.IsFinite(preferences.ExplorerWidth) ? Math.Clamp(preferences.ExplorerWidth, 230, 420) : 280;
        preferences.ServerListHeight = double.IsFinite(preferences.ServerListHeight) ? Math.Clamp(preferences.ServerListHeight, 140, 700) : 320;
        preferences.TerminalHeight = double.IsFinite(preferences.TerminalHeight) ? Math.Clamp(preferences.TerminalHeight, 150, 600) : 250;
    }
}
