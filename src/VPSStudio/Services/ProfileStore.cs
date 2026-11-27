using System.Text.Json;
using VPSStudio.Models;

namespace VPSStudio.Services;

public sealed class ProfileStore
{
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VPSStudio");
    private string FilePath => Path.Combine(_root, "servers.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<ServerProfile>> LoadAsync(CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_root);
        if (!File.Exists(FilePath))
            return Array.Empty<ServerProfile>();

        await using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read,
            16 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var profiles = await JsonSerializer.DeserializeAsync<List<ServerProfile>>(stream, JsonOptions, cancellationToken);
        return profiles ?? new List<ServerProfile>();
    }

    public async Task SaveAsync(IEnumerable<ServerProfile> profiles, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_root);
        var tempPath = FilePath + ".tmp";
        await using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None,
                         16 * 1024, FileOptions.Asynchronous | FileOptions.WriteThrough))
        {
            await JsonSerializer.SerializeAsync(stream, profiles, JsonOptions, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        if (File.Exists(FilePath))
            File.Replace(tempPath, FilePath, null, ignoreMetadataErrors: true);
        else
            File.Move(tempPath, FilePath);
    }
}
