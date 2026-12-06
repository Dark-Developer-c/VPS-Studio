namespace VPSStudio.Models;

public sealed class AppPreferences
{
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "dark";
    public string Accent { get; set; } = "crimson";

    // Code editor preferences are independent from the application chrome theme.
    public string EditorFontFamily { get; set; } = "Cascadia Code";
    public double EditorFontSize { get; set; } = 13;
    public string EditorTheme { get; set; } = "dark";
    public int EditorTabSize { get; set; } = 4;
    public bool EditorUseSpaces { get; set; } = true;
    public bool EditorShowLineNumbers { get; set; } = true;
    public bool EditorWordWrap { get; set; }

    public double WindowWidth { get; set; } = 1360;
    public double WindowHeight { get; set; } = 900;
    public double ExplorerWidth { get; set; } = 280;
    public double ServerListHeight { get; set; } = 320;
    public double TerminalHeight { get; set; } = 250;
}
