using System.Text;
using AvaloniaEdit;

namespace VPSStudio.Models;

public sealed class DocumentState
{
    public required string RemotePath { get; init; }
    public required TextEditor Editor { get; init; }
    public required Encoding Encoding { get; init; }
    public required string NewLine { get; init; }
    public required bool HasBom { get; init; }
    public bool IsDirty { get; set; }
    public string DisplayName => Path.GetFileName(RemotePath);
}
