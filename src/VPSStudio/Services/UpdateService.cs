using System.Text.Json;
using Velopack;
using Velopack.Sources;

namespace VPSStudio.Services;

public sealed class UpdateSourceSettings
{
    public string GitHubRepositoryUrl { get; set; } = string.Empty;
    public bool IncludePrereleases { get; set; }
    public bool CheckOnStartup { get; set; } = true;
}

public sealed record DownloadedAppUpdate(UpdateManager Manager, UpdateInfo Info)
{
    public string Version => Info.TargetFullRelease.Version.ToString();
}

public sealed class UpdateService
{
    private readonly string _settingsPath = Path.Combine(AppContext.BaseDirectory, "UpdateSource.json");

    public async Task<DownloadedAppUpdate?> CheckAndDownloadAsync(
        Action<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
            return null;

        await using var stream = new FileStream(_settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var settings = await JsonSerializer.DeserializeAsync<UpdateSourceSettings>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);

        if (settings is null || !settings.CheckOnStartup || !IsValidPublicRepositoryUrl(settings.GitHubRepositoryUrl))
            return null;

        var manager = new UpdateManager(new GithubSource(
            settings.GitHubRepositoryUrl,
            accessToken: null,
            prerelease: settings.IncludePrereleases));

        // Update operations are intentionally enabled only for an installed Velopack build.
        // A dotnet run / Visual Studio development session should never try to replace its own files.
        if (!manager.IsInstalled)
            return null;

        status?.Invoke("Checking GitHub for updates…");
        var update = await manager.CheckForUpdatesAsync();
        if (update is null)
            return null;

        status?.Invoke($"Downloading DewVPS Studio {update.TargetFullRelease.Version}…");
        await manager.DownloadUpdatesAsync(update, progress =>
            status?.Invoke($"Downloading update: {progress}%"), cancellationToken);

        return new DownloadedAppUpdate(manager, update);
    }

    private static bool IsValidPublicRepositoryUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return false;

        if (uri.Scheme != Uri.UriSchemeHttps || !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            return false;

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 2
               && segments.All(segment => !segment.Equals("OWNER", StringComparison.OrdinalIgnoreCase)
                                          && !segment.Equals("REPOSITORY", StringComparison.OrdinalIgnoreCase)
                                          && !segment.Contains('{') && !segment.Contains('}'));
    }
}
