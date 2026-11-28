using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.TextMate;
using TextMateSharp.Grammars;
using VPSStudio.Models;
using VPSStudio.Services;

namespace VPSStudio.Views;

public partial class MainWindow : Window
{
    private readonly ProfileStore _profileStore;
    private readonly DpapiSecretStore _secretStore;
    private readonly ObservableCollection<ServerProfile> _profiles = new();
    private readonly Dictionary<Guid, ServerSecret> _sessionSecrets = new();
    private readonly Dictionary<TextEditor, DocumentState> _documents = new();
    private readonly Dictionary<TextEditor, Action<bool>> _textMateThemeActions = new();
    private SshSession? _session;
    private ServerProfile? _selectedProfile;
    private CancellationTokenSource? _shellCancellation;
    private bool _isRefreshingProfiles;
    private readonly UpdateService _updateService = new();
    private readonly AppPreferencesStore _preferencesStore = new();
    private AppPreferences _preferences = new();
    private bool _updateCheckStarted;
    private string? _connectedProfileName;

    private static readonly Regex AnsiEscapeRegex = new(
        @"\x1B(?:\[[0-?]*[ -/]*[@-~]|\][^\x07]*(?:\x07|\x1B\\))",
        RegexOptions.Compiled);

    // Avalonia's XAML runtime loader expects a public parameterless construction path.
    // Keep the explicit constructor for tests and future dependency injection.
    public MainWindow() : this(new ProfileStore(), new DpapiSecretStore())
    {
    }

    public MainWindow(ProfileStore profileStore, DpapiSecretStore secretStore)
    {
        _profileStore = profileStore;
        _secretStore = secretStore;
        _preferences = _preferencesStore.Load();
        UiLocalization.SetLanguage(_preferences.Language);
        ThemeManager.Apply(_preferences);
        InitializeComponent();
        var appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.4.2";
        AppVersionHeader.Text = $"v{appVersion}";
        AppVersionStatus.Text = $"DewVPS Studio {appVersion}";

        AddServerButton.Click += OnAddServerClick;
        AddServerSmallButton.Click += OnAddServerClick;
        ConnectButton.Click += OnConnectClick;
        DisconnectButton.Click += OnDisconnectClick;
        RefreshFilesButton.Click += OnRefreshFilesClick;
        NewFileButton.Click += async (_, _) => await CreateRemoteEntryAsync(isDirectory: false);
        NewFolderButton.Click += async (_, _) => await CreateRemoteEntryAsync(isDirectory: true);
        DeleteRemoteButton.Click += async (_, _) => await DeleteSelectedRemoteEntryAsync();
        RemoteFilesList.SelectionChanged += (_, _) => UpdateRemoteFileActions();
        GoPathButton.Click += OnGoPathClick;
        SaveButton.Click += OnSaveClick;
        FormatButton.Click += OnFormatDocumentClick;
        CloseTabButton.Click += OnCloseTabClick;
        ClearTerminalButton.Click += (_, _) => TerminalOutput.Clear();
        SettingsButton.Click += OnSettingsClick;
        ServerList.SelectionChanged += OnServerSelectionChanged;
        RemoteFilesList.DoubleTapped += OnRemoteFilesDoubleTapped;
        RemoteFilesList.KeyDown += OnRemoteFilesKeyDown;
        EditorTabs.SelectionChanged += OnEditorTabSelectionChanged;
        KeyDown += OnWindowKeyDown;
        Closed += (_, _) => DisconnectSession();
        Opened += (sender, args) => { _ = CheckForUpdatesOnStartupAsync(); };

        AddWelcomeTab();
        UiLocalization.Apply(this);
        _ = LoadProfilesAsync();
    }

    private async Task LoadProfilesAsync()
    {
        try
        {
            var loaded = await _profileStore.LoadAsync();
            _profiles.Clear();
            foreach (var profile in loaded.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase))
                _profiles.Add(profile);
            RefreshServerList();
            SetStatus($"Loaded {_profiles.Count} saved server profile(s)");
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Could not load saved servers", ex.Message);
            SetStatus("Failed to load server profiles");
        }
    }

    private void RefreshServerList()
    {
        _isRefreshingProfiles = true;
        ServerList.Items.Clear();
        foreach (var profile in _profiles)
        {
            var itemContent = new StackPanel { Spacing = 2 };
            itemContent.Children.Add(new TextBlock
            {
                Text = profile.Name,
                FontSize = 12,
                FontWeight = FontWeight.SemiBold,
                Foreground = ThemeManager.PrimaryText
            });
            itemContent.Children.Add(new TextBlock
            {
                Text = $"{profile.Username}@{profile.Host}:{profile.Port}",
                FontSize = 10,
                Foreground = ThemeManager.MutedText
            });
            ServerList.Items.Add(new ListBoxItem { Content = itemContent, Tag = profile });
        }

        if (_selectedProfile is not null)
        {
            ServerList.SelectedItem = ServerList.Items
                .OfType<ListBoxItem>()
                .FirstOrDefault(item => item.Tag is ServerProfile profile && profile.Id == _selectedProfile.Id);
        }
        _isRefreshingProfiles = false;
    }

    private void OnServerSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_isRefreshingProfiles)
            return;

        _selectedProfile = (ServerList.SelectedItem as ListBoxItem)?.Tag as ServerProfile;
        HeaderConnectionName.Text = _session is not null
            ? $"{_connectedProfileName} · connected"
            : _selectedProfile?.Name ?? UiLocalization.T("No server selected");
        ConnectButton.IsEnabled = _selectedProfile is not null && _session is null;
    }

    private async void OnAddServerClick(object? sender, RoutedEventArgs e)
    {
        var dialog = new ServerDialog();
        var profile = await dialog.ShowDialog<ServerProfile?>(this);
        if (profile is null)
            return;

        if (_profiles.Any(p => string.Equals(p.Host, profile.Host, StringComparison.OrdinalIgnoreCase)
                               && p.Port == profile.Port && string.Equals(p.Username, profile.Username, StringComparison.Ordinal)))
        {
            await MessageDialog.ShowAsync(this, "Server already exists",
                "A server with the same host, port and username is already saved. Select the existing profile in the server list instead.");
            return;
        }

        _profiles.Add(profile);
        if (profile.RememberCredentials)
            _secretStore.Save(profile.Id, dialog.Secret);
        else
            _sessionSecrets[profile.Id] = dialog.Secret;

        await _profileStore.SaveAsync(_profiles);
        _selectedProfile = profile;
        RefreshServerList();
        HeaderConnectionName.Text = profile.Name;
        ConnectButton.IsEnabled = _session is null;
        SetStatus($"Saved server profile: {profile.Name}");
    }

    private async void OnConnectClick(object? sender, RoutedEventArgs e) => await ConnectSelectedAsync();

    private async Task ConnectSelectedAsync()
    {
        if (_selectedProfile is null)
        {
            await MessageDialog.ShowAsync(this, "Select a server", "Choose a saved server profile in the left panel, or add a new one.");
            return;
        }
        if (_session is not null)
            return;

        var profile = _selectedProfile;
        ServerSecret secret;
        try
        {
            secret = profile.RememberCredentials
                ? _secretStore.Load(profile.Id)
                : _sessionSecrets.GetValueOrDefault(profile.Id) ?? new ServerSecret();
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Could not decrypt saved credentials",
                $"Windows DPAPI could not decrypt the saved secret for this Windows account. Re-add the server credentials.\n\n{ex.Message}");
            return;
        }

        SetBusy(true);
        SetStatus($"Connecting to {profile.Host}:{profile.Port}…");
        AppendTerminalText($"\r\n[connection] Connecting to {profile.Username}@{profile.Host}:{profile.Port}\r\n");

        try
        {
            try
            {
                _session = await SshSession.ConnectAsync(profile, secret);
            }
            catch (HostKeyNotTrustedException ex)
            {
                var accepted = await MessageDialog.ConfirmAsync(this, "Verify SSH host key",
                    $"This is the first connection to {profile.Host}. Verify this SHA-256 fingerprint using a trusted source or your VPS provider's console before accepting it:\n\nSHA256:{ex.Fingerprint}\n\nOnly accept it if the fingerprint matches the server you intended to reach.",
                    "Trust and connect");
                if (!accepted)
                {
                    AppendTerminalText("[security] Host key was not accepted. Connection cancelled.\r\n");
                    SetStatus("Connection cancelled — host key not trusted");
                    return;
                }

                profile.TrustedHostKeySha256 = ex.Fingerprint;
                await _profileStore.SaveAsync(_profiles);
                _session = await SshSession.ConnectAsync(profile, secret);
            }
            catch (HostKeyChangedException ex)
            {
                throw new InvalidOperationException(
                    "SECURITY WARNING: the server's SSH host key changed. DewVPS Studio blocked the connection. " +
                    "Verify the change through a trusted channel before resetting the saved fingerprint.\n\n" + ex.Message, ex);
            }

            _session.OpenShell();
            profile.LastConnectedAt = DateTimeOffset.UtcNow;
            await _profileStore.SaveAsync(_profiles);
            _connectedProfileName = profile.Name;
            UpdateConnectionUi(true);
            AppendTerminalText("[connection] SSH and SFTP connected. Remote shell is ready.\r\n");
            SetStatus($"Connected to {profile.Name}");
            await RefreshRemoteFilesAsync(profile.DefaultRemotePath);
            StartShellReader();
        }
        catch (Exception ex)
        {
            _session?.Dispose();
            _session = null;
            UpdateConnectionUi(false);
            AppendTerminalText($"[connection error] {ex.Message}\r\n");
            SetStatus("Connection failed");
            await MessageDialog.ShowAsync(this, "SSH connection failed", ex.Message);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void StartShellReader()
    {
        _shellCancellation?.Cancel();
        _shellCancellation?.Dispose();
        _shellCancellation = new CancellationTokenSource();
        var token = _shellCancellation.Token;
        var activeSession = _session;
        if (activeSession is null)
            return;

        _ = Task.Run(async () =>
        {
            try
            {
                await activeSession.ReadShellAsync(AppendTerminalText, token);
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (Exception ex)
            {
                AppendTerminalText($"\r\n[terminal] {ex.Message}\r\n");
            }
        }, token);
    }

    private async void OnTerminalInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        var command = TerminalInput.Text ?? string.Empty;
        TerminalInput.Clear();
        if (string.IsNullOrWhiteSpace(command))
            return;
        if (_session is null)
        {
            AppendTerminalText("[terminal] Connect to a server first.\r\n");
            return;
        }

        try
        {
            await _session.SendShellInputAsync(command);
        }
        catch (Exception ex)
        {
            AppendTerminalText($"\r\n[terminal send error] {ex.Message}\r\n");
        }
    }

    private void AppendTerminalText(string text)
    {
        var sanitized = AnsiEscapeRegex.Replace(text, string.Empty);
        Dispatcher.UIThread.Post(() =>
        {
            var current = TerminalOutput.Text ?? string.Empty;
            var combined = current + sanitized;
            if (combined.Length > 180_000)
                combined = combined[^140_000..];
            TerminalOutput.Text = combined;
            TerminalOutput.CaretIndex = combined.Length;
        });
    }

    private void OnDisconnectClick(object? sender, RoutedEventArgs e)
    {
        DisconnectSession();
        SetStatus("Disconnected");
    }

    private void DisconnectSession()
    {
        _shellCancellation?.Cancel();
        _shellCancellation?.Dispose();
        _shellCancellation = null;
        _session?.Dispose();
        _session = null;
        _connectedProfileName = null;
        UpdateConnectionUi(false);
        RemoteFilesList.Items.Clear();
        RemotePathBox.Text = "/";
        UpdateRemoteFileActions();
        TerminalSessionLabel.Text = UiLocalization.T("No active SSH session");
        AppendTerminalText("\r\n[connection] Disconnected.\r\n");
    }

    private void UpdateConnectionUi(bool connected)
    {
        ConnectButton.IsEnabled = !connected && _selectedProfile is not null;
        DisconnectButton.IsEnabled = connected;
        RefreshFilesButton.IsEnabled = connected;
        GoPathButton.IsEnabled = connected;
        NewFileButton.IsEnabled = connected;
        NewFolderButton.IsEnabled = connected;
        UpdateRemoteFileActions();
        TerminalInput.IsEnabled = connected;
        TerminalInput.PlaceholderText = UiLocalization.T(connected ? "Type a shell command and press Enter…" : "Connect to a server to enter commands…");
        TerminalSessionLabel.Text = connected ? $"{_selectedProfile?.Username}@{_selectedProfile?.Host}" : UiLocalization.T("No active SSH session");
        HeaderConnectionName.Text = connected
            ? UiLocalization.T($"{_connectedProfileName} · connected")
            : _selectedProfile?.Name ?? UiLocalization.T("No server selected");
        ServerList.IsEnabled = !connected;
        AddServerButton.IsEnabled = !connected;
        AddServerSmallButton.IsEnabled = !connected;
    }

    private void SetBusy(bool busy)
    {
        ConnectButton.IsEnabled = !busy && _session is null && _selectedProfile is not null;
        AddServerButton.IsEnabled = !busy && _session is null;
        AddServerSmallButton.IsEnabled = !busy && _session is null;
        ServerList.IsEnabled = !busy && _session is null;
    }

    private async void OnRefreshFilesClick(object? sender, RoutedEventArgs e)
        => await RefreshRemoteFilesAsync(RemotePathBox.Text);

    private async void OnGoPathClick(object? sender, RoutedEventArgs e)
        => await RefreshRemoteFilesAsync(RemotePathBox.Text);

    private async Task RefreshRemoteFilesAsync(string? path)
    {
        if (_session is null)
            return;

        path = string.IsNullOrWhiteSpace(path) ? "/" : path.Trim();
        if (!path.StartsWith('/'))
            path = "/" + path;

        try
        {
            var activeSession = _session;
            var entries = await Task.Run(() => activeSession.Sftp.ListDirectory(path)
                .Where(file => file.Name is not "." and not "..")
                .Select(file => new RemoteEntry
                {
                    Name = file.Name,
                    FullPath = file.FullName,
                    IsDirectory = file.IsDirectory,
                    Size = file.Attributes.Size,
                    LastWriteTime = file.LastWriteTime
                })
                .OrderByDescending(entry => entry.IsDirectory)
                .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray());

            RemoteFilesList.Items.Clear();
            if (path != "/")
            {
                var parent = GetRemoteParent(path);
                RemoteFilesList.Items.Add(CreateRemoteListItem(new RemoteEntry
                {
                    Name = "..",
                    FullPath = parent,
                    IsDirectory = true
                }));
            }

            foreach (var entry in entries)
                RemoteFilesList.Items.Add(CreateRemoteListItem(entry));

            RemotePathBox.Text = path;
            UpdateRemoteFileActions();
            SetStatus($"Loaded {entries.Length} item(s) from {path}");
        }
        catch (Exception ex)
        {
            SetStatus("Could not read remote directory");
            await MessageDialog.ShowAsync(this, "SFTP directory error", ex.Message);
        }
    }

    private static ListBoxItem CreateRemoteListItem(RemoteEntry entry)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        line.Children.Add(new TextBlock
        {
            Text = entry.IsDirectory ? "▰" : "▤",
            Foreground = entry.IsDirectory ? Brush.Parse("#D7BA7D") : Brush.Parse("#75BEFF"),
            FontSize = 14,
            Width = 18,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
        });
        var name = new TextBlock { Text = entry.Name, FontSize = 12, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis };
        line.Children.Add(name);
        var row = new Border
        {
            Padding = new Thickness(9, 7),
            CornerRadius = new CornerRadius(6),
            Background = Brushes.Transparent,
            Child = line
        };
        var item = new ListBoxItem { Content = row, Tag = entry, Padding = new Thickness(0), MinHeight = 32 };
        ToolTip.SetTip(item, entry.FullPath);
        return item;
    }

    private void UpdateRemoteFileActions()
    {
        var selectedEntry = (RemoteFilesList.SelectedItem as ListBoxItem)?.Tag as RemoteEntry;
        var canManage = _session is not null;
        DeleteRemoteButton.IsEnabled = canManage && selectedEntry is not null && selectedEntry.Name != "..";
        NewFileButton.IsEnabled = canManage;
        NewFolderButton.IsEnabled = canManage;
    }

    private async Task CreateRemoteEntryAsync(bool isDirectory)
    {
        if (_session is null)
            return;

        var kind = isDirectory ? "folder" : "file";
        var name = await TextInputDialog.ShowAsync(this,
            isDirectory ? "Create remote folder" : "Create remote file",
            $"Enter the name of the new {kind} in {RemotePathBox.Text}:");

        if (name is null)
            return;

        name = name.Trim();
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.Contains('/') || name.Contains('\\'))
        {
            await MessageDialog.ShowAsync(this, "Invalid name",
                "Enter a single file or folder name. Names cannot be empty, '.' or '..', and cannot contain path separators.");
            return;
        }

        var directory = string.IsNullOrWhiteSpace(RemotePathBox.Text) ? "/" : RemotePathBox.Text.Trim();
        if (!directory.StartsWith('/'))
            directory = "/" + directory;
        var remotePath = directory == "/" ? "/" + name : directory.TrimEnd('/') + "/" + name;

        try
        {
            var activeSession = _session;
            await Task.Run(() =>
            {
                if (activeSession.Sftp.Exists(remotePath))
                    throw new IOException($"An entry named '{name}' already exists in this directory.");

                if (isDirectory)
                {
                    activeSession.Sftp.CreateDirectory(remotePath);
                }
                else
                {
                    using var stream = activeSession.Sftp.Create(remotePath);
                }
            });

            await RefreshRemoteFilesAsync(directory);
            SetStatus($"Created remote {kind}: {remotePath}");

            if (!isDirectory)
            {
                await OpenRemoteFileAsync(new RemoteEntry
                {
                    Name = name,
                    FullPath = remotePath,
                    IsDirectory = false,
                    Size = 0
                });
            }
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, $"Could not create remote {kind}", ex.Message);
            SetStatus($"Create {kind} failed");
        }
    }

    private async Task DeleteSelectedRemoteEntryAsync()
    {
        if (_session is null || RemoteFilesList.SelectedItem is not ListBoxItem item || item.Tag is not RemoteEntry entry)
            return;

        if (entry.Name == "..")
            return;

        var description = entry.IsDirectory
            ? "Only empty remote folders can be deleted in this version."
            : "This permanently removes the remote file.";
        var accepted = await MessageDialog.ConfirmAsync(this, "Delete remote entry?",
            $"Delete '{entry.Name}' from the server?\n\n{description}\n\nThis action cannot be undone.", "Delete permanently");
        if (!accepted)
            return;

        var openTab = EditorTabs.Items.OfType<TabItem>().FirstOrDefault(tab =>
            tab.Tag is DocumentState state && string.Equals(state.RemotePath, entry.FullPath, StringComparison.Ordinal));
        if (openTab is not null)
        {
            await CloseTabAsync(openTab);
            if (EditorTabs.Items.OfType<TabItem>().Any(tab =>
                    tab.Tag is DocumentState state && string.Equals(state.RemotePath, entry.FullPath, StringComparison.Ordinal)))
                return; // The user cancelled discarding unsaved edits.
        }

        try
        {
            var activeSession = _session;
            await Task.Run(() =>
            {
                if (entry.IsDirectory)
                    activeSession.Sftp.DeleteDirectory(entry.FullPath);
                else
                    activeSession.Sftp.DeleteFile(entry.FullPath);
            });

            var currentPath = string.IsNullOrWhiteSpace(RemotePathBox.Text) ? "/" : RemotePathBox.Text;
            await RefreshRemoteFilesAsync(currentPath);
            SetStatus($"Deleted remote entry: {entry.FullPath}");
        }
        catch (Exception ex)
        {
            var detail = entry.IsDirectory
                ? "The folder may not be empty. This command only removes empty folders.\n\n"
                : string.Empty;
            await MessageDialog.ShowAsync(this, "Could not delete remote entry", detail + ex.Message);
            SetStatus("Delete failed");
        }
    }

    private async Task CheckForUpdatesOnStartupAsync()
    {
        // Exactly one update check per process launch. A null result is a completed,
        // successful check with no update; it is not a request to retry in a loop.
        if (_updateCheckStarted)
            return;
        _updateCheckStarted = true;

        try
        {
            var downloaded = await _updateService.CheckAndDownloadAsync(message =>
                Dispatcher.UIThread.Post(() => SetStatus(message)));
            if (downloaded is null)
            {
                // UpdateService reports the precise terminal state (up-to-date, timeout,
                // not installed, or updates disabled) through the status callback.
                return;
            }

            var restart = await MessageDialog.ConfirmAsync(this, "DewVPS Studio update ready",
                $"Version {downloaded.Version} has been downloaded and verified.\n\nRestart DewVPS Studio now to install the update? If you choose later, the prepared update will be applied on the next launch.",
                "Restart and update");

            if (restart)
            {
                downloaded.Manager.ApplyUpdatesAndRestart(downloaded.Info.TargetFullRelease);
                return;
            }

            SetStatus($"Update {downloaded.Version} ready — will apply next launch");
        }
        catch (Exception ex)
        {
            WriteUpdateLog(ex);
            SetStatus("Update check unavailable — continuing normally");
        }
    }

    private void ApplyEditorThemeToOpenDocuments()
    {
        var isLight = ThemeManager.IsLight;
        foreach (var pair in _documents)
        {
            var editor = pair.Key;
            editor.Background = Brush.Parse(isLight ? "#FFFFFF" : "#1E1E1E");
            editor.Foreground = Brush.Parse(isLight ? "#1E2937" : "#D4D4D4");
            editor.LineNumbersForeground = Brush.Parse(isLight ? "#788494" : "#858585");

            if (_textMateThemeActions.TryGetValue(editor, out var changeTheme))
            {
                try { changeTheme(isLight); }
                catch { /* Keep the editor usable with its current theme if TextMate fails. */ }
            }
        }
    }

    private async void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        var updated = await SettingsDialog.ShowAsync(this, _preferences);
        if (updated is null)
            return;

        try
        {
            _preferencesStore.Save(updated);
            _preferences = updated;
            UiLocalization.SetLanguage(_preferences.Language);
            ThemeManager.Apply(_preferences);
            ApplyEditorThemeToOpenDocuments();
            UiLocalization.Apply(this);
            SetStatus("Settings saved");
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Could not save settings", ex.Message);
        }
    }

    private static void WriteUpdateLog(Exception exception)
    {
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DewVPS Studio", "Logs");
            Directory.CreateDirectory(directory);
            File.AppendAllText(Path.Combine(directory, "updates.log"),
                $"[{DateTimeOffset.Now:O}] Update check failed{Environment.NewLine}{exception}{Environment.NewLine}{new string('-', 72)}{Environment.NewLine}");
        }
        catch
        {
            // Update failures must never prevent the main application from starting.
        }
    }

    private async void OnRemoteFilesDoubleTapped(object? sender, TappedEventArgs e)
        => await OpenSelectedRemoteEntryAsync();

    private async void OnRemoteFilesKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            await OpenSelectedRemoteEntryAsync();
        }
        else if (e.Key == Key.Delete)
        {
            e.Handled = true;
            await DeleteSelectedRemoteEntryAsync();
        }
    }

    private async Task OpenSelectedRemoteEntryAsync()
    {
        if (_session is null || RemoteFilesList.SelectedItem is not ListBoxItem item || item.Tag is not RemoteEntry entry)
            return;

        if (entry.IsDirectory)
        {
            await RefreshRemoteFilesAsync(entry.FullPath);
            return;
        }

        await OpenRemoteFileAsync(entry);
    }

    private async Task OpenRemoteFileAsync(RemoteEntry entry)
    {
        if (_session is null)
            return;

        try
        {
            var activeSession = _session;
            var bytes = await Task.Run(() => activeSession.Sftp.ReadAllBytes(entry.FullPath));
            var decoded = TextFileCodec.Decode(bytes);
            var existing = _documents.Values.FirstOrDefault(document =>
                string.Equals(document.RemotePath, entry.FullPath, StringComparison.Ordinal));
            if (existing is not null)
            {
                EditorTabs.SelectedItem = EditorTabs.Items.OfType<TabItem>()
                    .FirstOrDefault(tab => ReferenceEquals(tab.Tag, existing));
                return;
            }

            var editor = new TextEditor
            {
                Text = decoded.Text,
                ShowLineNumbers = true,
                FontFamily = new FontFamily("Cascadia Code, Consolas, monospace"),
                FontSize = 13,
                LineNumbersForeground = Brush.Parse(ThemeManager.IsLight ? "#788494" : "#858585"),
                Background = Brush.Parse(ThemeManager.IsLight ? "#FFFFFF" : "#1E1E1E"),
                Foreground = Brush.Parse(ThemeManager.IsLight ? "#1E2937" : "#D4D4D4"),
                WordWrap = false,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
            };
            editor.Options.IndentationSize = 4;
            editor.Options.ConvertTabsToSpaces = true;
            editor.Options.EnableRectangularSelection = true;

            try
            {
                var initialTheme = ThemeManager.IsLight ? ThemeName.LightPlus : ThemeName.DarkPlus;
                var registryOptions = new RegistryOptions(initialTheme);
                var installation = editor.InstallTextMate(registryOptions);
                var language = registryOptions.GetLanguageByExtension(Path.GetExtension(entry.Name));
                if (language is not null)
                {
                    var scope = registryOptions.GetScopeByLanguageId(language.Id);
                    installation.SetGrammar(scope);
                }
                _textMateThemeActions[editor] = isLight =>
                    installation.SetTheme(registryOptions.LoadTheme(isLight ? ThemeName.LightPlus : ThemeName.DarkPlus));
            }
            catch
            {
                // If TextMate has no matching grammar, fall back to any legacy XSHD definition.
                try
                {
                    var highlighting = HighlightingManager.Instance.GetDefinitionByExtension(Path.GetExtension(entry.Name));
                    if (highlighting is not null)
                        editor.SyntaxHighlighting = highlighting;
                }
                catch { /* Plain-text editing remains available for unknown extensions. */ }
            }

            var state = new DocumentState
            {
                RemotePath = entry.FullPath,
                Editor = editor,
                Encoding = decoded.Encoding,
                NewLine = decoded.NewLine,
                HasBom = decoded.HasBom
            };
            var tab = new TabItem
            {
                Header = state.DisplayName,
                Content = editor,
                Tag = state
            };
            tab.Header = CreateTabHeader(state.DisplayName, tab);
            editor.Document.TextChanged += (_, _) =>
            {
                if (state.IsDirty)
                    return;
                state.IsDirty = true;
                Dispatcher.UIThread.Post(() => tab.Header = CreateTabHeader(state.DisplayName + "  ●", tab));
                UpdateEditorActions();
            };

            _documents[editor] = state;
            EditorTabs.Items.Add(tab);
            EditorTabs.SelectedItem = tab;
            UpdateEditorActions();
            SetStatus($"Opened {entry.FullPath}");
        }
        catch (InvalidDataException ex)
        {
            await MessageDialog.ShowAsync(this, "Cannot edit this file", ex.Message + "\n\nBinary-file transfer will be available through the file manager workflow.");
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Could not open remote file", ex.Message);
        }
    }

    private async void OnFormatDocumentClick(object? sender, RoutedEventArgs e)
    {
        if (EditorTabs.SelectedItem is not TabItem tab || tab.Tag is not DocumentState state)
            return;
        var formatted = await DocumentFormatter.FormatAsync(state.RemotePath, state.Editor.Text ?? string.Empty);
        if (formatted.Text is null)
        {
            await MessageDialog.ShowAsync(this, "Formatter unavailable", formatted.Message ?? "No suitable formatter was found.");
            return;
        }
        state.Editor.Text = formatted.Text;
        SetStatus($"Formatted {state.DisplayName}");
    }


    private async void OnSaveClick(object? sender, RoutedEventArgs e) => await SaveCurrentDocumentAsync();

    private async Task SaveCurrentDocumentAsync()
    {
        if (_session is null || EditorTabs.SelectedItem is not TabItem tab || tab.Tag is not DocumentState state)
            return;

        try
        {
            var bytes = TextFileCodec.Encode(state.Editor.Text ?? string.Empty, state.Encoding, state.NewLine, state.HasBom);
            var activeSession = _session;
            await Task.Run(() => activeSession.Sftp.WriteAllBytes(state.RemotePath, bytes));
            state.IsDirty = false;
            tab.Header = CreateTabHeader(state.DisplayName, tab);
            SetStatus($"Saved {state.RemotePath}");
            UpdateEditorActions();
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Could not save remote file", ex.Message);
            SetStatus("Save failed");
        }
    }

    private async void OnCloseTabClick(object? sender, RoutedEventArgs e) => await CloseCurrentTabAsync();

    private async Task CloseCurrentTabAsync()
    {
        if (EditorTabs.SelectedItem is not TabItem tab) return;
        await CloseTabAsync(tab);
    }

    private async Task CloseTabAsync(TabItem tab)
    {

        if (tab.Tag is DocumentState state && state.IsDirty)
        {
            var discard = await MessageDialog.ConfirmAsync(this, "Unsaved changes",
                $"Discard unsaved changes to {state.DisplayName}? The remote file has not been changed.", "Discard");
            if (!discard)
                return;
        }

        if (tab.Content is TextEditor editor)
        {
            _documents.Remove(editor);
            _textMateThemeActions.Remove(editor);
        }
        EditorTabs.Items.Remove(tab);
        if (EditorTabs.Items.Count == 0)
            AddWelcomeTab();
        UpdateEditorActions();
    }

    private void OnEditorTabSelectionChanged(object? sender, SelectionChangedEventArgs e) => UpdateEditorActions();

    private void UpdateEditorActions()
    {
        var activeDocument = (EditorTabs.SelectedItem as TabItem)?.Tag as DocumentState;
        SaveButton.IsEnabled = activeDocument is not null && activeDocument.IsDirty && _session is not null;
        FormatButton.IsEnabled = activeDocument is not null;
        CloseTabButton.IsEnabled = EditorTabs.SelectedItem is TabItem tab && tab.Tag is DocumentState;
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.S)
        {
            e.Handled = true;
            _ = SaveCurrentDocumentAsync();
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.Key == Key.W)
        {
            e.Handled = true;
            _ = CloseCurrentTabAsync();
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.KeyModifiers.HasFlag(KeyModifiers.Shift) && e.Key == Key.I)
        {
            e.Handled = true;
            OnFormatDocumentClick(this, new RoutedEventArgs());
        }
    }

    private StackPanel CreateTabHeader(string title, TabItem targetTab)
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        header.Children.Add(new TextBlock { Text = title, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        var close = new Button { Content = "×", Tag = targetTab, Padding = new Thickness(3, 0), MinWidth = 18, MinHeight = 18, FontSize = 12, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
        close.Click += async (_, _) => await CloseTabAsync((TabItem)close.Tag!);
        header.Children.Add(close);
        return header;
    }

    private void AddWelcomeTab()
    {
        var content = new StackPanel
        {
            Spacing = 12,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            Width = 500
        };
        content.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("DewVPS Studio"),
            FontSize = 30,
            FontWeight = FontWeight.SemiBold,
            Foreground = ThemeManager.PrimaryText,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
        });
        content.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Your servers. Your files. Your control."),
            FontSize = 14,
            Foreground = ThemeManager.SecondaryText,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center
        });
        var shortcuts = new TextBlock
        {
            Text = UiLocalization.T("Add a server from the top bar, select it in the explorer and connect.\n\n" +
                   "Once connected, browse remote files, double-click a text file to edit it,\n" +
                   "and use the terminal panel to run commands.\n\n" +
                   "Ctrl + S   Save remote file\nCtrl + W   Close active tab\nCtrl + A   Select all text in the editor"),
            FontSize = 12,
            LineHeight = 21,
            Foreground = ThemeManager.MutedText,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap
        };
        content.Children.Add(shortcuts);
        EditorTabs.Items.Add(new TabItem { Header = UiLocalization.T("Welcome"), Content = content });
        EditorTabs.SelectedIndex = 0;
    }

    private static string GetRemoteParent(string path)
    {
        var trimmed = path.TrimEnd('/');
        var index = trimmed.LastIndexOf('/');
        return index <= 0 ? "/" : trimmed[..index];
    }

    private void SetStatus(string message) => StatusText.Text = UiLocalization.T(message);
}
