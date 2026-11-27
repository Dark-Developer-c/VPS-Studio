using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml;

namespace VPSStudio.Services;

/// <summary>Uses safe built-in formatters for JSON/XML and optional local CLI formatters for other languages.</summary>
public static class DocumentFormatter
{
    public static async Task<(string? Text, string? Message)> FormatAsync(string path, string source, CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        try
        {
            if (ext == ".json")
            {
                using var doc = JsonDocument.Parse(source);
                return (JsonSerializer.Serialize(doc, new JsonSerializerOptions { WriteIndented = true }), null);
            }
            if (ext is ".xml" or ".xaml" or ".axaml" or ".svg" or ".csproj" or ".config")
                return (FormatXml(source), null);
            if (ext == ".conf" && path.Contains("nginx", StringComparison.OrdinalIgnoreCase))
                return (FormatNginx(source), null);

            if (Path.GetFileName(path).Equals("Dockerfile", StringComparison.OrdinalIgnoreCase))
            {
                var dockerFormatter = ("prettier", new[] { "--stdin-filepath", path });
                var dockerResult = await RunFormatterAsync(dockerFormatter, source, path, cancellationToken);
                if (dockerResult.ExitCode != 0) return (null, $"Formatter exited with code {dockerResult.ExitCode}: {dockerResult.Error}");
                return (dockerResult.Output, null);
            }

            var formatter = ResolveFormatter(ext, path);
            if (formatter is null)
                return (null, $"No formatter was detected for '{ext}'. Install a formatter and make it available in PATH. TextMate syntax highlighting and editor indentation remain available.");

            var result = await RunFormatterAsync(formatter.Value, source, path, cancellationToken);
            if (result.ExitCode != 0)
                return (null, $"Formatter exited with code {result.ExitCode}: {result.Error}");
            return (result.Output, null);
        }
        catch (Exception ex) when (ex is JsonException or XmlException)
        {
            return (null, $"The file could not be formatted because it contains invalid syntax: {ex.Message}");
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    private static string FormatXml(string source)
    {
        var doc = new XmlDocument { PreserveWhitespace = false };
        doc.LoadXml(source);
        var hasXmlDeclaration = doc.ChildNodes.OfType<XmlDeclaration>().Any();
        var settings = new XmlWriterSettings
        {
            Indent = true,
            IndentChars = "  ",
            OmitXmlDeclaration = !hasXmlDeclaration,
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace
        };
        using var writer = new StringWriter();
        using (var xmlWriter = XmlWriter.Create(writer, settings)) doc.Save(xmlWriter);
        return writer.ToString();
    }

    // Whitespace-only Nginx formatter: preserves directive order and tokens, changing indentation only.
    private static string FormatNginx(string source)
    {
        var lines = source.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var result = new List<string>();
        var depth = 0;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0) { result.Add(string.Empty); continue; }
            var closing = line.StartsWith('}') || line.StartsWith(']');
            if (closing) depth = Math.Max(0, depth - 1);
            result.Add(new string(' ', depth * 4) + line);
            // Count braces only outside quoted strings and comments, so ordinary comment text does not affect nesting.
            var opens = 0; var closes = 0; var quote = '\0'; var escaped = false;
            foreach (var ch in line)
            {
                if (escaped) { escaped = false; continue; }
                if (quote != '\0') { if (ch == '\\') escaped = true; else if (ch == quote) quote = '\0'; continue; }
                if (ch is '\'' or '\"') { quote = ch; continue; }
                if (ch == '#') break;
                if (ch == '{') opens++;
                else if (ch == '}') closes++;
            }
            depth = Math.Max(0, depth + opens - closes + (closing && closes > 0 ? 1 : 0));
        }
        return string.Join("\n", result).TrimEnd() + "\n";
    }

    private static (string Command, string[] Args)? ResolveFormatter(string ext, string path) => ext switch
    {
        ".py" => ("black", new[] { "--quiet", "-" }),
        ".c" or ".h" or ".cc" or ".cpp" or ".cxx" or ".hpp" or ".cs" or ".java" => ("clang-format", new[] { "--assume-filename", path }),
        ".js" or ".jsx" or ".ts" or ".tsx" or ".html" or ".css" or ".scss" or ".md" or ".yaml" or ".yml" or ".toml" or ".jsonc" or ".dockerfile" => ("prettier", new[] { "--stdin-filepath", path }),
        ".go" => ("gofmt", Array.Empty<string>()),
        ".rs" => ("rustfmt", Array.Empty<string>()),
        ".sh" or ".bash" => ("shfmt", new[] { "-" }),
        _ => null
    };


    private static async Task<(int ExitCode, string Output, string Error)> RunFormatterAsync((string Command, string[] Args) formatter, string source, string filePath, CancellationToken cancellationToken)
    {
        var psi = new ProcessStartInfo(formatter.Command) { RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var arg in formatter.Args) psi.ArgumentList.Add(arg);
        using var process = new Process { StartInfo = psi };
        process.Start();
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            await process.StandardInput.WriteAsync(source.AsMemory(), cancellationToken);
            process.StandardInput.Close();
            await process.WaitForExitAsync(timeout.Token);
        }
        catch
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { /* best-effort */ }
            throw;
        }
        return (process.ExitCode, await outputTask, await errorTask);
    }
}
