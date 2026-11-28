using System.Text;
using Renci.SshNet;
using Renci.SshNet.Common;
using VPSStudio.Models;

namespace VPSStudio.Services;

public sealed class HostKeyNotTrustedException(string fingerprint)
    : Exception($"The SSH server has not been trusted yet. SHA256:{fingerprint}")
{
    public string Fingerprint { get; } = fingerprint;
}

public sealed class HostKeyChangedException(string expected, string actual)
    : Exception($"The SSH host key does not match the saved fingerprint. Expected SHA256:{expected}, received SHA256:{actual}.")
{
    public string ExpectedFingerprint { get; } = expected;
    public string ActualFingerprint { get; } = actual;
}

public sealed class SshSession : IDisposable
{
    private readonly PrivateKeyFile? _privateKeyFile;
    private readonly SshClient _sshClient;
    private readonly SftpClient _sftpClient;
    private ShellStream? _shell;

    private SshSession(SshClient sshClient, SftpClient sftpClient, PrivateKeyFile? privateKeyFile)
    {
        _sshClient = sshClient;
        _sftpClient = sftpClient;
        _privateKeyFile = privateKeyFile;
    }

    public bool IsConnected => _sshClient.IsConnected && _sftpClient.IsConnected;
    public SftpClient Sftp => _sftpClient;

    public static Task<SshSession> ConnectAsync(
        ServerProfile profile,
        ServerSecret secret,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => ConnectCore(profile, secret, cancellationToken), cancellationToken);
    }

    private static SshSession ConnectCore(ServerProfile profile, ServerSecret secret, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PrivateKeyFile? keyFile = null;
        AuthenticationMethod authentication;

        if (profile.AuthenticationMode == SshAuthenticationMode.Password)
        {
            if (string.IsNullOrEmpty(secret.Password))
                throw new InvalidOperationException("No password is saved for this server. Edit the server profile and enter its password.");
            authentication = new PasswordAuthenticationMethod(profile.Username, secret.Password);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(profile.PrivateKeyPath) || !File.Exists(profile.PrivateKeyPath))
                throw new FileNotFoundException("The selected SSH private key file could not be found.", profile.PrivateKeyPath);

            keyFile = string.IsNullOrEmpty(secret.KeyPassphrase)
                ? new PrivateKeyFile(profile.PrivateKeyPath)
                : new PrivateKeyFile(profile.PrivateKeyPath, secret.KeyPassphrase);
            authentication = new PrivateKeyAuthenticationMethod(profile.Username, keyFile);
        }

        var connectionInfo = new ConnectionInfo(profile.Host, profile.Port, profile.Username, authentication)
        {
            Timeout = TimeSpan.FromSeconds(18)
        };

        var ssh = new SshClient(connectionInfo);
        var sftp = new SftpClient(connectionInfo);
        string? observedFingerprint = null;

        void ValidateHostKey(object? sender, HostKeyEventArgs e)
        {
            observedFingerprint = e.FingerPrintSHA256;
            e.CanTrust = !string.IsNullOrWhiteSpace(profile.TrustedHostKeySha256)
                && string.Equals(profile.TrustedHostKeySha256, observedFingerprint, StringComparison.Ordinal);
        }

        ssh.HostKeyReceived += ValidateHostKey;
        sftp.HostKeyReceived += ValidateHostKey;

        try
        {
            ssh.Connect();
            cancellationToken.ThrowIfCancellationRequested();
            sftp.Connect();
            cancellationToken.ThrowIfCancellationRequested();

            return new SshSession(ssh, sftp, keyFile);
        }
        catch
        {
            ssh.Dispose();
            sftp.Dispose();
            keyFile?.Dispose();

            if (!string.IsNullOrWhiteSpace(observedFingerprint))
            {
                if (string.IsNullOrWhiteSpace(profile.TrustedHostKeySha256))
                    throw new HostKeyNotTrustedException(observedFingerprint);

                if (!string.Equals(profile.TrustedHostKeySha256, observedFingerprint, StringComparison.Ordinal))
                    throw new HostKeyChangedException(profile.TrustedHostKeySha256, observedFingerprint);
            }

            throw;
        }
    }

    public void OpenShell()
    {
        if (!_sshClient.IsConnected)
            throw new InvalidOperationException("SSH is not connected.");

        _shell?.Dispose();
        _shell = _sshClient.CreateShellStream("xterm-256color", 120, 35, 960, 720, 16 * 1024);
    }

    public async Task ReadShellAsync(Action<string> onText, CancellationToken cancellationToken)
    {
        if (_shell is null)
            throw new InvalidOperationException("The terminal shell has not been opened.");

        var buffer = new byte[8192];
        while (!cancellationToken.IsCancellationRequested && _shell.CanRead)
        {
            var read = await _shell.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
            if (read <= 0)
                break;
            onText(Encoding.UTF8.GetString(buffer, 0, read));
        }
    }

    public async Task SendShellInputAsync(string input, CancellationToken cancellationToken = default)
    {
        if (_shell is null || !_shell.CanWrite)
            throw new InvalidOperationException("The terminal is not connected.");

        // ShellStream is a PTY stream: normalize pasted Windows/Unix line endings to
        // carriage returns so multi-line shell scripts are interpreted as successive lines.
        var normalized = input.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Replace("\n", "\r", StringComparison.Ordinal);
        if (!normalized.EndsWith('\r'))
            normalized += "\r";
        var bytes = Encoding.UTF8.GetBytes(normalized);
        await _shell.WriteAsync(bytes.AsMemory(), cancellationToken);
        await _shell.FlushAsync(cancellationToken);
    }

    public void Dispose()
    {
        try { _shell?.Dispose(); } catch { /* best-effort cleanup */ }
        try { _sftpClient.Dispose(); } catch { /* best-effort cleanup */ }
        try { _sshClient.Dispose(); } catch { /* best-effort cleanup */ }
        try { _privateKeyFile?.Dispose(); } catch { /* best-effort cleanup */ }
    }
}
