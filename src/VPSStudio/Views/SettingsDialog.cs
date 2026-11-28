using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using VPSStudio.Models;
using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class SettingsDialog : Window
{
    private readonly ComboBox _language = new() { MinWidth = 210 };
    private readonly ComboBox _theme = new() { MinWidth = 210 };
    private readonly ComboBox _accent = new() { MinWidth = 210 };
    private readonly ComboBox _editorFont = new() { MinWidth = 210 };
    private readonly ComboBox _editorSize = new() { MinWidth = 210 };
    private readonly ComboBox _editorTheme = new() { MinWidth = 210 };
    private readonly ComboBox _tabSize = new() { MinWidth = 210 };
    private readonly CheckBox _useSpaces = new() { Content = UiLocalization.T("Insert spaces when pressing Tab") };
    private readonly CheckBox _lineNumbers = new() { Content = UiLocalization.T("Show line numbers") };
    private readonly CheckBox _wordWrap = new() { Content = UiLocalization.T("Wrap long lines") };
    private readonly Func<Task>? _checkForUpdates;
    private readonly string _currentVersion;
    private readonly ListBox _releaseList = new() { MinHeight = 120, MaxHeight = 260 };
    private readonly TextBlock _releaseStatus = new() { FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private bool _releaseHistoryLoading;

    private SettingsDialog(AppPreferences current, string currentVersion, Func<Task>? checkForUpdates)
    {
        _checkForUpdates = checkForUpdates;
        _currentVersion = currentVersion;

        Title = UiLocalization.T("Preferences");
        Width = 760;
        Height = 690;
        MinWidth = 680;
        MinHeight = 570;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse(current.Theme == "light" ? "#F3F6FB" : "#151F2B");
        Foreground = Brush.Parse(current.Theme == "light" ? "#1C2938" : "#E4EAF2");

        Fill(_language, "English", "Русский");
        _language.SelectedIndex = current.Language == "ru" ? 1 : 0;
        Fill(_theme, "Dark", "Light");
        _theme.SelectedIndex = current.Theme == "light" ? 1 : 0;
        Fill(_accent, "Blue", "Purple", "Teal", "Green");
        _accent.SelectedIndex = current.Accent switch { "purple" => 1, "teal" => 2, "green" => 3, _ => 0 };

        Fill(_editorFont, "Cascadia Code", "Consolas", "JetBrains Mono", "Fira Code");
        _editorFont.SelectedItem = current.EditorFontFamily;
        Fill(_editorSize, "9", "10", "11", "12", "13", "14", "15", "16", "18", "20", "22", "24", "28");
        _editorSize.SelectedItem = ((int)Math.Round(current.EditorFontSize)).ToString();
        Fill(_editorTheme, "Dark+", "Light+", "Midnight Blue");
        _editorTheme.SelectedIndex = current.EditorTheme switch { "light" => 1, "midnight" => 2, _ => 0 };
        Fill(_tabSize, "2", "4", "8");
        _tabSize.SelectedItem = current.EditorTabSize.ToString();
        _useSpaces.IsChecked = current.EditorUseSpaces;
        _lineNumbers.IsChecked = current.EditorShowLineNumbers;
        _wordWrap.IsChecked = current.EditorWordWrap;

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Margin = new Thickness(22) };
        var heading = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 0, 16) };
        heading.Children.Add(new TextBlock { Text = UiLocalization.T("Preferences"), FontSize = 22, FontWeight = FontWeight.SemiBold });
        heading.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Customize the workspace, code editor and update settings."),
            FontSize = 12,
            Foreground = Brush.Parse(current.Theme == "light" ? "#66788E" : "#91A2B8"),
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(heading);

        var tabs = new TabControl { Margin = new Thickness(0, 2, 0, 0) };
        tabs.Items.Add(new TabItem { Header = UiLocalization.T("General"), Content = BuildGeneralPage() });
        tabs.Items.Add(new TabItem { Header = UiLocalization.T("Code Format"), Content = BuildCodeFormatPage() });
        tabs.Items.Add(new TabItem { Header = UiLocalization.T("Updates"), Content = BuildUpdatesPage() });
        Grid.SetRow(tabs, 1);
        root.Children.Add(tabs);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 9,
            Margin = new Thickness(0, 18, 0, 0)
        };
        var cancel = new Button { Content = UiLocalization.T("Cancel"), MinWidth = 100 };
        cancel.Click += (_, _) => Close(null);
        var save = new Button { Content = UiLocalization.T("Save settings"), MinWidth = 145, Classes = { "primary" } };
        save.Click += (_, _) => Close(BuildPreferences(current));
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);
        Content = root;
        Opened += async (_, _) => await LoadReleaseHistoryAsync();
    }

    private Control BuildGeneralPage()
    {
        var fields = new StackPanel { Spacing = 17, Margin = new Thickness(18) };
        AddField(fields, "Interface language", _language);
        AddField(fields, "Appearance", _theme);
        AddField(fields, "Accent color", _accent);
        return new ScrollViewer { Content = fields, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private Control BuildCodeFormatPage()
    {
        var fields = new StackPanel { Spacing = 14, Margin = new Thickness(18) };
        fields.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Editor appearance and formatting defaults"),
            FontSize = 13,
            FontWeight = FontWeight.SemiBold,
            Foreground = ThemeManager.PrimaryText
        });
        AddField(fields, "Font family", _editorFont);
        AddField(fields, "Font size", _editorSize);
        AddField(fields, "Editor color theme", _editorTheme);
        AddField(fields, "Tab width", _tabSize);
        fields.Children.Add(_useSpaces);
        fields.Children.Add(_lineNumbers);
        fields.Children.Add(_wordWrap);

        var preview = new Border
        {
            BorderBrush = Brush.Parse("#53657A"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 5, 0, 0)
        };
        var previewText = new TextBlock
        {
            Text = "#!/bin/bash\necho \"DewVPS Studio\"\nssh user@server",
            LineHeight = 22
        };
        preview.Child = previewText;
        void UpdatePreview()
        {
            var light = _editorTheme.SelectedIndex == 1;
            var midnight = _editorTheme.SelectedIndex == 2;
            preview.Background = Brush.Parse(light ? "#FFFFFF" : midnight ? "#0B1420" : "#1E1E1E");
            previewText.Foreground = Brush.Parse(light ? "#24364A" : "#D4E5F8");
            previewText.FontFamily = new FontFamily(_editorFont.SelectedItem?.ToString() ?? "Cascadia Code");
            previewText.FontSize = double.TryParse(_editorSize.SelectedItem?.ToString(), out var previewSize) ? previewSize : 13;
        }
        _editorTheme.SelectionChanged += (_, _) => UpdatePreview();
        _editorFont.SelectionChanged += (_, _) => UpdatePreview();
        _editorSize.SelectionChanged += (_, _) => UpdatePreview();
        UpdatePreview();
        fields.Children.Add(new TextBlock { Text = UiLocalization.T("Preview"), FontWeight = FontWeight.SemiBold, FontSize = 11 });
        fields.Children.Add(preview);
        return new ScrollViewer { Content = fields, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private Control BuildUpdatesPage()
    {
        var panel = new StackPanel { Spacing = 12, Margin = new Thickness(18) };
        panel.Children.Add(new TextBlock { Text = UiLocalization.T("Application updates"), FontSize = 16, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(new TextBlock { Text = UiLocalization.T("Installed version"), FontSize = 11, Foreground = ThemeManager.MutedText });
        panel.Children.Add(new TextBlock { Text = $"DewVPS Studio  {_currentVersion}", FontSize = 18, FontWeight = FontWeight.SemiBold });
        panel.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Updates are distributed through the official GitHub Releases page. Automatic update checks run once when the application starts."),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12,
            Foreground = ThemeManager.SecondaryText
        });
        var check = new Button { Content = UiLocalization.T("Check for updates now"), Classes = { "primary" }, HorizontalAlignment = HorizontalAlignment.Left };
        check.Click += async (_, _) =>
        {
            if (_checkForUpdates is not null)
                await _checkForUpdates();
        };
        panel.Children.Add(check);
        panel.Children.Add(new TextBlock { Text = UiLocalization.T("Recent releases from GitHub"), FontSize = 13, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        var historyActions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var refresh = new Button { Content = UiLocalization.T("Refresh release list") };
        refresh.Click += async (_, _) => await LoadReleaseHistoryAsync();
        var history = new Button { Content = UiLocalization.T("View release history on GitHub") };
        history.Click += (_, _) => OpenUrl("https://github.com/Dark-Developer-c/VPS-Studio/releases");
        historyActions.Children.Add(refresh);
        historyActions.Children.Add(history);
        panel.Children.Add(historyActions);
        _releaseStatus.Foreground = ThemeManager.MutedText;
        _releaseStatus.Text = UiLocalization.T("Loading release history…");
        panel.Children.Add(_releaseStatus);
        _releaseList.Background = Brushes.Transparent;
        panel.Children.Add(_releaseList);
        panel.Children.Add(new TextBlock { Text = "github.com/Dark-Developer-c/VPS-Studio", FontSize = 11, Foreground = ThemeManager.MutedText });
        return new ScrollViewer { Content = panel, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
    }

    private async Task LoadReleaseHistoryAsync()
    {
        if (_releaseHistoryLoading)
            return;

        _releaseHistoryLoading = true;
        _releaseStatus.Text = UiLocalization.T("Loading release history…");
        _releaseList.Items.Clear();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DewVPS-Studio", "0.5.0"));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await client.GetAsync(
                "https://api.github.com/repos/Dark-Developer-c/VPS-Studio/releases?per_page=8",
                HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: timeout.Token);

            var count = 0;
            foreach (var release in document.RootElement.EnumerateArray())
            {
                var tag = release.TryGetProperty("tag_name", out var tagElement) ? tagElement.GetString() : null;
                var title = release.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
                var url = release.TryGetProperty("html_url", out var urlElement) ? urlElement.GetString() : null;
                var publishedAt = release.TryGetProperty("published_at", out var dateElement) ? dateElement.GetString() : null;
                if (string.IsNullOrWhiteSpace(tag) || string.IsNullOrWhiteSpace(url))
                    continue;

                var displayName = string.IsNullOrWhiteSpace(title) ? tag : title;
                var dateText = DateTimeOffset.TryParse(publishedAt, out var published)
                    ? $"{UiLocalization.T("Published")}: {published.ToLocalTime():yyyy-MM-dd HH:mm}"
                    : string.Empty;
                var details = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                details.Children.Add(new TextBlock { Text = displayName, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = ThemeManager.PrimaryText });
                details.Children.Add(new TextBlock { Text = $"{tag}  ·  {dateText}", FontSize = 10, Foreground = ThemeManager.MutedText });
                var open = new Button { Content = UiLocalization.T("Open release"), Tag = url, VerticalAlignment = VerticalAlignment.Center };
                open.Click += (_, _) => OpenUrl((string)open.Tag!);
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(8, 6) };
                row.Children.Add(details);
                Grid.SetColumn(open, 1);
                row.Children.Add(open);
                _releaseList.Items.Add(new Border
                {
                    BorderBrush = Brush.Parse("#334155"), BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(2), Child = row
                });
                count++;
            }

            _releaseStatus.Text = count == 0
                ? UiLocalization.T("No published releases were found.")
                : $"{UiLocalization.T("Recent releases from GitHub")}: {count}";
        }
        catch
        {
            _releaseStatus.Text = UiLocalization.T("Could not load release history");
        }
        finally
        {
            _releaseHistoryLoading = false;
        }
    }

    private AppPreferences BuildPreferences(AppPreferences current) => new()
    {
        Language = _language.SelectedIndex == 1 ? "ru" : "en",
        Theme = _theme.SelectedIndex == 1 ? "light" : "dark",
        Accent = _accent.SelectedIndex switch { 1 => "purple", 2 => "teal", 3 => "green", _ => "blue" },
        EditorFontFamily = _editorFont.SelectedItem?.ToString() ?? current.EditorFontFamily,
        EditorFontSize = double.TryParse(_editorSize.SelectedItem?.ToString(), out var size) ? size : current.EditorFontSize,
        EditorTheme = _editorTheme.SelectedIndex switch { 1 => "light", 2 => "midnight", _ => "dark" },
        EditorTabSize = int.TryParse(_tabSize.SelectedItem?.ToString(), out var tabSize) ? tabSize : 4,
        EditorUseSpaces = _useSpaces.IsChecked ?? true,
        EditorShowLineNumbers = _lineNumbers.IsChecked ?? true,
        EditorWordWrap = _wordWrap.IsChecked ?? false,
        WindowWidth = current.WindowWidth,
        WindowHeight = current.WindowHeight
    };

    private static void Fill(ComboBox combo, params string[] values)
    {
        foreach (var value in values)
            combo.Items.Add(UiLocalization.T(value));
    }

    private static void AddField(Panel parent, string label, Control control)
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(new TextBlock
        {
            Text = UiLocalization.T(label),
            FontSize = 11,
            FontWeight = FontWeight.SemiBold,
            Foreground = ThemeManager.MutedText
        });
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        stack.Children.Add(control);
        parent.Children.Add(stack);
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); }
        catch { /* The release page remains available through the copied URL. */ }
    }

    public static Task<AppPreferences?> ShowAsync(Window owner, AppPreferences current,
        string currentVersion = "0.5.0", Func<Task>? checkForUpdates = null)
    {
        var dialog = new SettingsDialog(current, currentVersion, checkForUpdates);
        return dialog.ShowDialog<AppPreferences?>(owner);
    }
}
