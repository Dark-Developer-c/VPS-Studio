namespace VPSStudio.Models;

public sealed class RemoteEntry
{
    public string Name { get; init; } = string.Empty;
    public string FullPath { get; init; } = string.Empty;
    public bool IsDirectory { get; init; }
    public long Size { get; init; }
    public DateTime LastWriteTime { get; init; }

    public string DisplayName => IsDirectory ? $"▸  {Name}" : $"     {Name}";
    public override string ToString() => DisplayName;
}
