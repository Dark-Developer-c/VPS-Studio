using System.Security.Cryptography;
using System.Text.Json;
using VPSStudio.Models;

namespace VPSStudio.Services;

/// <summary>
/// Portable server bundle. Profiles and their credentials are encrypted with a
/// user-supplied passphrase (PBKDF2-SHA256 + AES-256-GCM). DPAPI blobs are never exported.
/// </summary>
public static class ServerConfigTransferService
{
    private const string BundleFormat = "DewVPS.ServerConfigBundle";
    private const int BundleVersion = 1;
    private const int KdfIterations = 600_000;
    private const int KeySize = 32;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    public const int MaximumBundleBytes = 10 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private sealed class BundleEnvelope
    {
        public string Format { get; set; } = BundleFormat;
        public int Version { get; set; } = BundleVersion;
        public int Iterations { get; set; } = KdfIterations;
        public string Salt { get; set; } = string.Empty;
        public string Nonce { get; set; } = string.Empty;
        public string Tag { get; set; } = string.Empty;
        public string Ciphertext { get; set; } = string.Empty;
    }

    private sealed class BundlePayload
    {
        public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
        public List<ServerProfile> Profiles { get; set; } = new();
        public Dictionary<Guid, ServerSecret> Secrets { get; set; } = new();
    }

    public sealed class ImportedBundle
    {
        public DateTimeOffset CreatedUtc { get; init; }
        public IReadOnlyList<ServerProfile> Profiles { get; init; } = Array.Empty<ServerProfile>();
        public IReadOnlyDictionary<Guid, ServerSecret> Secrets { get; init; } = new Dictionary<Guid, ServerSecret>();
    }

    public static byte[] Export(
        IEnumerable<ServerProfile> profiles,
        IReadOnlyDictionary<Guid, ServerSecret> secrets,
        string passphrase)
    {
        ArgumentNullException.ThrowIfNull(profiles);
        ArgumentNullException.ThrowIfNull(secrets);
        ValidatePassphrase(passphrase);

        var payload = new BundlePayload
        {
            Profiles = profiles.Select(CloneProfile).ToList(),
            Secrets = secrets.ToDictionary(pair => pair.Key, pair => new ServerSecret
            {
                Password = pair.Value.Password ?? string.Empty,
                KeyPassphrase = pair.Value.KeyPassphrase ?? string.Empty
            })
        };

        var plaintext = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        if (plaintext.Length > MaximumBundleBytes)
            throw new InvalidDataException("The server bundle is too large to export.");

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, KdfIterations, HashAlgorithmName.SHA256, KeySize);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
            var envelope = new BundleEnvelope
            {
                Salt = Convert.ToBase64String(salt),
                Nonce = Convert.ToBase64String(nonce),
                Tag = Convert.ToBase64String(tag),
                Ciphertext = Convert.ToBase64String(ciphertext)
            };
            var bundle = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);
            if (bundle.Length > MaximumBundleBytes)
                throw new InvalidDataException("The encrypted server bundle exceeds the 10 MB export limit.");
            return bundle;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(ciphertext);
            CryptographicOperations.ZeroMemory(tag);
        }
    }

    public static ImportedBundle Import(ReadOnlySpan<byte> bundleBytes, string passphrase)
    {
        if (bundleBytes.IsEmpty || bundleBytes.Length > MaximumBundleBytes)
            throw new InvalidDataException("The selected server bundle is empty or exceeds the 10 MB limit.");
        if (string.IsNullOrWhiteSpace(passphrase))
            throw new ArgumentException("Enter the export passphrase.", nameof(passphrase));

        var envelope = JsonSerializer.Deserialize<BundleEnvelope>(bundleBytes, JsonOptions)
            ?? throw new InvalidDataException("The selected file is not a DewVPS server bundle.");
        if (!string.Equals(envelope.Format, BundleFormat, StringComparison.Ordinal)
            || envelope.Version != BundleVersion)
            throw new InvalidDataException("This server bundle format or version is not supported.");
        if (envelope.Iterations is < 300_000 or > 2_000_000)
            throw new InvalidDataException("The server bundle uses an unsupported encryption configuration.");

        byte[] salt, nonce, tag, ciphertext;
        try
        {
            salt = Convert.FromBase64String(envelope.Salt);
            nonce = Convert.FromBase64String(envelope.Nonce);
            tag = Convert.FromBase64String(envelope.Tag);
            ciphertext = Convert.FromBase64String(envelope.Ciphertext);
        }
        catch (FormatException ex)
        {
            throw new InvalidDataException("The server bundle is damaged or malformed.", ex);
        }

        if (salt.Length != SaltSize || nonce.Length != NonceSize || tag.Length != TagSize
            || ciphertext.Length > MaximumBundleBytes)
            throw new InvalidDataException("The server bundle contains invalid encryption data.");

        var key = Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, envelope.Iterations, HashAlgorithmName.SHA256, KeySize);
        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            var payload = JsonSerializer.Deserialize<BundlePayload>(plaintext, JsonOptions)
                ?? throw new InvalidDataException("The decrypted server bundle is empty.");
            if (payload.Profiles.Count > 500)
                throw new InvalidDataException("The bundle contains too many server profiles (maximum 500).");
            return new ImportedBundle
            {
                CreatedUtc = payload.CreatedUtc,
                Profiles = payload.Profiles,
                Secrets = payload.Secrets
            };
        }
        catch (CryptographicException ex)
        {
            throw new CryptographicException("The passphrase is incorrect or the server bundle has been modified.", ex);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
            CryptographicOperations.ZeroMemory(ciphertext);
        }
    }

    private static ServerProfile CloneProfile(ServerProfile profile) => new()
    {
        Id = profile.Id,
        Name = profile.Name,
        Host = profile.Host,
        Port = profile.Port,
        Username = profile.Username,
        AuthenticationMode = profile.AuthenticationMode,
        PrivateKeyPath = profile.PrivateKeyPath,
        RememberCredentials = profile.RememberCredentials,
        TrustedHostKeySha256 = profile.TrustedHostKeySha256,
        DefaultRemotePath = profile.DefaultRemotePath,
        LastConnectedAt = profile.LastConnectedAt
    };

    private static void ValidatePassphrase(string passphrase)
    {
        if (string.IsNullOrWhiteSpace(passphrase) || passphrase.Length < 12)
            throw new ArgumentException("Use an export passphrase of at least 12 characters.", nameof(passphrase));
    }
}
