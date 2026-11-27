namespace VPSStudio.Models;

public enum SshAuthenticationMode
{
    Password,
    PrivateKey
}

public sealed class ServerProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New server";
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 22;
    public string Username { get; set; } = "root";
    public SshAuthenticationMode AuthenticationMode { get; set; } = SshAuthenticationMode.Password;
    public string? PrivateKeyPath { get; set; }
    public bool RememberCredentials { get; set; } = true;
    public string? TrustedHostKeySha256 { get; set; }
    public string DefaultRemotePath { get; set; } = "/";
    public DateTimeOffset? LastConnectedAt { get; set; }

    public override string ToString() => $"{Name}  ·  {Username}@{Host}:{Port}";
}

public sealed class ServerSecret
{
    public string Password { get; set; } = string.Empty;
    public string KeyPassphrase { get; set; } = string.Empty;
}
