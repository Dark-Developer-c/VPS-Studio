using System.Text.Json;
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
        preferences.Language = preferences.Language.Equals("ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
        preferences.Theme = preferences.Theme.ToLowerInvariant() == "light" ? "light" : "dark";
        preferences.Accent = preferences.Accent.ToLowerInvariant() switch
        {
            "purple" => "purple",
            "teal" => "teal",
            "green" => "green",
            _ => "blue"
        };
    }
}
