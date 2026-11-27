using System.Security.Cryptography;
using System.Text.Json;
using VPSStudio.Models;

namespace VPSStudio.Services;

/// <summary>
/// Stores credentials encrypted with Windows DPAPI for the current Windows user.
/// The encrypted blobs cannot be decrypted by another Windows account.
/// </summary>
public sealed class DpapiSecretStore
{
    private readonly string _root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VPSStudio", "secrets");

    private static readonly byte[] Entropy = "VPSStudio.Credentials.v1"u8.ToArray();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public DpapiSecretStore()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DewVPS Studio credential storage uses Windows DPAPI.");
        Directory.CreateDirectory(_root);
    }

    public ServerSecret Load(Guid profileId)
    {
        var path = GetPath(profileId);
        if (!File.Exists(path))
            return new ServerSecret();

        var encrypted = File.ReadAllBytes(path);
        var clear = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
        try
        {
            return JsonSerializer.Deserialize<ServerSecret>(clear, JsonOptions) ?? new ServerSecret();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
        }
    }

    public void Save(Guid profileId, ServerSecret secret)
    {
        var clear = JsonSerializer.SerializeToUtf8Bytes(secret, JsonOptions);
        try
        {
            var encrypted = ProtectedData.Protect(clear, Entropy, DataProtectionScope.CurrentUser);
            var path = GetPath(profileId);
            var tempPath = path + ".tmp";
            File.WriteAllBytes(tempPath, encrypted);
            if (File.Exists(path))
                File.Replace(tempPath, path, null, ignoreMetadataErrors: true);
            else
                File.Move(tempPath, path);
            CryptographicOperations.ZeroMemory(encrypted);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
        }
    }

    public void Delete(Guid profileId)
    {
        var path = GetPath(profileId);
        if (File.Exists(path))
            File.Delete(path);
    }

    private string GetPath(Guid id) => Path.Combine(_root, $"{id:N}.dpapi");
}
