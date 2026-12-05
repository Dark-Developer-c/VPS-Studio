using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Velopack;
using Velopack.Sources;

namespace VPSStudio.Services;

public sealed class UpdateSourceSettings
{
    public string GitHubRepositoryUrl { get; set; } = string.Empty;
    public bool IncludePrereleases { get; set; }
    public bool CheckOnStartup { get; set; } = true;
    public int CheckTimeoutSeconds { get; set; } = 12;
}

public sealed record DownloadedAppUpdate(UpdateManager Manager, UpdateInfo Info)
{
    public string Version => Info.TargetFullRelease.Version.ToString();
}

public sealed class UpdateService
{
    private readonly string _settingsPath = Path.Combine(AppContext.BaseDirectory, "UpdateSource.json");

    /// <summary>
    /// Performs one metadata check for this invocation. If GitHub reports that the latest
    /// release is not newer than the installed version, the method returns immediately and
    /// does not start Velopack feed polling. No timer or retry loop is created here.
    /// </summary>
    public async Task<DownloadedAppUpdate?> CheckAndDownloadAsync(
        Action<string>? status = null,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_settingsPath))
        {
            status?.Invoke("Update source is not configured");
            return null;
        }

        UpdateSourceSettings? settings;
        await using (var stream = new FileStream(_settingsPath, FileMode.Open, FileAccess.Read, FileShare.Read,
                         4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            settings = await JsonSerializer.DeserializeAsync<UpdateSourceSettings>(stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);
        }

        if (settings is null || !settings.CheckOnStartup || !IsValidPublicRepositoryUrl(settings.GitHubRepositoryUrl))
        {
            status?.Invoke("Automatic update checks are disabled or not configured");
            return null;
        }

        var timeoutSeconds = Math.Clamp(settings.CheckTimeoutSeconds, 5, 30);
        var manager = new UpdateManager(new GithubSource(
            settings.GitHubRepositoryUrl.TrimEnd('/'),
            accessToken: null,
            prerelease: settings.IncludePrereleases));

        // The updater can only apply updates to an installed Velopack package.
        if (!manager.IsInstalled)
        {
            status?.Invoke("Update checks are available after installing DewVPS Studio");
            return null;
        }

        status?.Invoke("Checking GitHub for updates…");

        UpdateInfo? update;
        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            LatestReleaseResult latestRelease;
            try
            {
                latestRelease = await GetLatestReleaseAsync(settings.GitHubRepositoryUrl, timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                status?.Invoke("Update check timed out — continuing normally");
                return null;
            }
            catch (HttpRequestException)
            {
                status?.Invoke("GitHub is unavailable — continuing normally");
                throw;
            }

            if (latestRelease.Status == LatestReleaseStatus.NotFound)
            {
                status?.Invoke("No published release was found. The current version will be kept.");
                return null;
            }

            // Do not fall through to the package feed if GitHub returns a release
            // whose tag is missing or is not a valid semantic version.
            if (!TryParseVersion(latestRelease.Tag, out var latestVersion))
            {
                status?.Invoke("Could not read the latest GitHub release version — continuing normally");
                return null;
            }

            if (TryParseVersion(manager.CurrentVersion?.ToString(), out var currentVersion) &&
                latestVersion <= currentVersion)
            {
                status?.Invoke("You are using the latest version of DewVPS Studio.");
                return null;
            }

            // Only a newer GitHub tag reaches this call. WaitAsync bounds this launch's
            // wait even if the feed does not answer. This application does not schedule
            // subsequent checks or retry in the background.
            try
            {
                update = await manager.CheckForUpdatesAsync()
                    .WaitAsync(TimeSpan.FromSeconds(timeoutSeconds), timeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                status?.Invoke("Update check timed out — continuing normally");
                return null;
            }
            catch (TimeoutException)
            {
                status?.Invoke("Update check timed out — continuing normally");
                return null;
            }
        }

        if (update is null)
        {
            status?.Invoke("You are using the latest version of DewVPS Studio.");
            return null;
        }

        status?.Invoke($"Downloading DewVPS Studio {update.TargetFullRelease.Version}…");
        // Package download is intentionally outside the short metadata-check timeout.
        // The caller can still cancel it (for example, when the window is closing).
        await manager.DownloadUpdatesAsync(update,
            progress => status?.Invoke($"Downloading update: {progress}%"), cancellationToken);

        return new DownloadedAppUpdate(manager, update);
    }

    private static async Task<LatestReleaseResult> GetLatestReleaseAsync(
        string repositoryUrl,
        CancellationToken cancellationToken)
    {
        var repository = new Uri(repositoryUrl);
        var segments = repository.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        var apiUrl = $"https://api.github.com/repos/{Uri.EscapeDataString(segments[0])}/{Uri.EscapeDataString(segments[1])}/releases/latest";

        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DewVPS-Studio/0.6.0");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");

        using var response = await client.GetAsync(apiUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return new LatestReleaseResult(LatestReleaseStatus.NotFound, null);

        response.EnsureSuccessStatusCode();
        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var release = await JsonSerializer.DeserializeAsync<GitHubReleaseResponse>(responseStream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);
        return new LatestReleaseResult(LatestReleaseStatus.Available, release?.TagName);
    }

    private static bool TryParseVersion(string? value, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = value.Trim().TrimStart('v', 'V');
        var suffixIndex = normalized.IndexOfAny(new[] { '-', '+' });
        if (suffixIndex >= 0)
            normalized = normalized[..suffixIndex];

        if (Version.TryParse(normalized, out var parsed) && parsed is not null)
        {
            // Normalize an optional fourth build component for consistent SemVer comparison.
            version = new Version(parsed.Major, parsed.Minor, parsed.Build < 0 ? 0 : parsed.Build);
            return true;
        }

        return false;
    }

    private static bool IsValidPublicRepositoryUrl(string? value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return false;

        if (uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            return false;

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length == 2 &&
               segments.All(segment => !segment.Equals("OWNER", StringComparison.OrdinalIgnoreCase) &&
                                       !segment.Equals("REPOSITORY", StringComparison.OrdinalIgnoreCase) &&
                                       !segment.Contains('{') && !segment.Contains('}'));
    }

    private enum LatestReleaseStatus { Available, NotFound }
    private sealed record LatestReleaseResult(LatestReleaseStatus Status, string? Tag);

    private sealed class GitHubReleaseResponse
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }
    }
}
