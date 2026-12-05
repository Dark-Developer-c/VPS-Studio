using System.Globalization;

namespace VPSStudio.Services;

public sealed record AnsiTextSegment(string Text, string Foreground, string? Background, bool Bold, bool Italic);

/// <summary>Converts common ANSI SGR color sequences into styled text segments.</summary>
public static class AnsiTerminalFormatter
{
    private const string DefaultForeground = "#D7E0EA";
    private static readonly string[] BaseColors =
    {
        "#1E1E1E", "#CD3131", "#0DBC79", "#E5E510", "#2472C8", "#BC3FBC", "#11A8CD", "#E5E5E5",
        "#666666", "#F14C4C", "#23D18B", "#F5F543", "#3B8EEA", "#D670D6", "#29B8DB", "#FFFFFF"
    };

    private sealed class Style
    {
        public string Foreground = DefaultForeground;
        public string? Background;
        public bool Bold;
        public bool Italic;
        public Style Clone() => new() { Foreground = Foreground, Background = Background, Bold = Bold, Italic = Italic };
        public void Reset() { Foreground = DefaultForeground; Background = null; Bold = false; Italic = false; }
    }

    public static IReadOnlyList<AnsiTextSegment> Parse(string input)
    {
        var result = new List<AnsiTextSegment>();
        var style = new Style();
        var text = new System.Text.StringBuilder();
        var active = style.Clone();

        void Flush()
        {
            if (text.Length == 0) return;
            result.Add(new AnsiTextSegment(text.ToString(), active.Foreground, active.Background, active.Bold, active.Italic));
            text.Clear();
        }
        void ChangeStyle()
        {
            Flush();
            active = style.Clone();
        }

        for (var i = 0; i < input.Length; i++)
        {
            var ch = input[i];
            if (ch == '\u001b')
            {
                if (i + 1 >= input.Length) break;
                if (input[i + 1] == '[')
                {
                    var end = i + 2;
                    while (end < input.Length && !(input[end] >= '@' && input[end] <= '~')) end++;
                    if (end >= input.Length) break; // An escape sequence split across network chunks is retained in the raw buffer.
                    if (input[end] == 'm')
                    {
                        var parameters = input.Substring(i + 2, end - (i + 2));
                        ApplySgr(style, parameters);
                        ChangeStyle();
                    }
                    i = end;
                    continue;
                }
                if (input[i + 1] == ']')
                {
                    i += 2;
                    while (i < input.Length)
                    {
                        if (input[i] == '\a') break;
                        if (input[i] == '\u001b' && i + 1 < input.Length && input[i + 1] == '\\') { i++; break; }
                        i++;
                    }
                    continue;
                }
                i++; // Ignore other one- or two-character terminal control sequences.
                continue;
            }

            if (ch == '\r')
            {
                if (i + 1 < input.Length && input[i + 1] == '\n') i++;
                text.Append('\n');
                continue;
            }
            if (ch == '\0') continue;
            text.Append(ch);
        }
        Flush();
        return result;
    }

    private static void ApplySgr(Style style, string parameters)
    {
        var values = string.IsNullOrEmpty(parameters)
            ? new[] { 0 }
            : parameters.Split(';').Select(value => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : 0).ToArray();

        for (var i = 0; i < values.Length; i++)
        {
            var code = values[i];
            switch (code)
            {
                case 0: style.Reset(); break;
                case 1: style.Bold = true; break;
                case 2: break; // Dim is intentionally left at the standard terminal palette for legibility.
                case 3: style.Italic = true; break;
                case 22: style.Bold = false; break;
                case 23: style.Italic = false; break;
                case 39: style.Foreground = DefaultForeground; break;
                case 49: style.Background = null; break;
                case >= 30 and <= 37: style.Foreground = BaseColors[code - 30]; break;
                case >= 90 and <= 97: style.Foreground = BaseColors[code - 90 + 8]; break;
                case >= 40 and <= 47: style.Background = BaseColors[code - 40]; break;
                case >= 100 and <= 107: style.Background = BaseColors[code - 100 + 8]; break;
                case 38 when i + 2 < values.Length && values[i + 1] == 5:
                    style.Foreground = Color256(values[i + 2]); i += 2; break;
                case 38 when i + 4 < values.Length && values[i + 1] == 2:
                    style.Foreground = Rgb(values[i + 2], values[i + 3], values[i + 4]); i += 4; break;
                case 48 when i + 2 < values.Length && values[i + 1] == 5:
                    style.Background = Color256(values[i + 2]); i += 2; break;
                case 48 when i + 4 < values.Length && values[i + 1] == 2:
                    style.Background = Rgb(values[i + 2], values[i + 3], values[i + 4]); i += 4; break;
            }
        }
    }

    private static string Rgb(int r, int g, int b) => $"#{Math.Clamp(r, 0, 255):X2}{Math.Clamp(g, 0, 255):X2}{Math.Clamp(b, 0, 255):X2}";

    private static string Color256(int index)
    {
        index = Math.Clamp(index, 0, 255);
        if (index < 16) return BaseColors[index];
        if (index >= 232)
        {
            var gray = 8 + (index - 232) * 10;
            return Rgb(gray, gray, gray);
        }
        var cube = index - 16;
        int[] levels = { 0, 95, 135, 175, 215, 255 };
        return Rgb(levels[cube / 36], levels[(cube / 6) % 6], levels[cube % 6]);
    }
}
