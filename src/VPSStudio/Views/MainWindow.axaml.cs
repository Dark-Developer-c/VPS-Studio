using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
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
    private bool _updateCheckInProgress;
    private string? _connectedProfileName;
    private DispatcherTimer? _greetingTimer;
    private TextBlock? _greetingText;
    private int _greetingIndex;

    private static readonly string[] InternationalGreetings =
    {
        "Вас приветствует DewwBit!",
        "Welcome to DewwBit!",
        "Willkommen bei DewwBit!",
        "Bienvenue chez DewwBit !",
        "¡Te damos la bienvenida a DewwBit!",
        "Boas-vindas à DewwBit!",
        "Benvenuto su DewwBit!",
        "Witamy w DewwBit!",
        "Вас вітає DewwBit!",
        "欢迎来到 DewwBit！",
        "DewwBitへようこそ！",
        "DewwBit에 오신 것을 환영합니다!",
        "DewwBit'e hoş geldiniz!",
        "مرحبًا بكم في DewwBit!",
        "DewwBit में आपका स्वागत है!",
        "Welkom bij DewwBit!"
    };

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
        Width = Math.Clamp(_preferences.WindowWidth, MinWidth, 3840);
        Height = Math.Clamp(_preferences.WindowHeight, MinHeight, 2160);
        var appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.5.0";
        AppVersionHeader.Text = $"v{appVersion}";
        AppVersionStatus.Text = $"DewVPS Studio {appVersion}";

        AddServerButton.Click += OnAddServerClick;
        AddServerSmallButton.Click += OnAddServerClick;
        ConnectButton.Click += OnConnectClick;
        DisconnectButton.Click += OnDisconnectClick;
        RefreshFilesButton.Click += OnRefreshFilesClick;
        NewFileButton.Click += async (_, _) => await CreateRemoteEntryAsync(isDirectory: false);
        NewFolderButton.Click += async (_, _) => await CreateRemoteEntryAsync(isDirectory: true);
        UploadButton.Click += async (_, _) => await UploadFilesAsync();
        DownloadButton.Click += async (_, _) => await DownloadSelectedRemoteFileAsync();
        DeleteRemoteButton.Click += async (_, _) => await DeleteSelectedRemoteEntryAsync();
        RemoteFilesList.SelectionChanged += (_, _) => UpdateRemoteFileActions();
        GoPathButton.Click += OnGoPathClick;
        SaveButton.Click += OnSaveClick;
        FormatButton.Click += OnFormatDocumentClick;
        CloseTabButton.Click += OnCloseTabClick;
        ClearTerminalButton.Click += (_, _) => TerminalOutput.Clear();
        ExecuteScriptButton.Click += async (_, _) => await ExecuteTerminalInputAsync();
        SettingsButton.Click += OnSettingsClick;
        ServerList.SelectionChanged += OnServerSelectionChanged;
        RemoteFilesList.DoubleTapped += OnRemoteFilesDoubleTapped;
        RemoteFilesList.KeyDown += OnRemoteFilesKeyDown;
        EditorTabs.SelectionChanged += OnEditorTabSelectionChanged;
        KeyDown += OnWindowKeyDown;
        Closed += (_, _) =>
        {
            if (WindowState == Avalonia.Controls.WindowState.Normal)
            {
                _preferences.WindowWidth = Width;
                _preferences.WindowHeight = Height;
                try { _preferencesStore.Save(_preferences); } catch { /* Window close must remain reliable. */ }
            }
            _greetingTimer?.Stop();
            DisconnectSession();
        };
        Opened += (sender, args) => { _ = CheckForUpdatesOnStartupAsync(); };

        AddHomeTab();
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

        var hasMultipleLines = (TerminalInput.Text ?? string.Empty).Contains('\n');
        var shouldExecute = e.KeyModifiers.HasFlag(KeyModifiers.Control) ||
                            (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) && !hasMultipleLines);
        if (!shouldExecute)
            return; // Enter inserts a newline while editing a multi-line command/script.

        e.Handled = true;
        await ExecuteTerminalInputAsync();
    }

    private async Task ExecuteTerminalInputAsync()
    {
        var command = TerminalInput.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(command))
            return;
        if (_session is null)
        {
            AppendTerminalText("[terminal] Connect to a server first.\r\n");
            return;
        }

        ExecuteScriptButton.IsEnabled = false;
        try
        {
            await _session.SendShellInputAsync(command);
            TerminalInput.Clear();
        }
        catch (Exception ex)
        {
            // Preserve the text so the user can retry after a transient SSH error.
            AppendTerminalText($"\r\n[terminal send error] {ex.Message}\r\n");
        }
        finally
        {
            ExecuteScriptButton.IsEnabled = _session is not null;
            TerminalInput.Focus();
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
        ExecuteScriptButton.IsEnabled = connected;
        TerminalInput.PlaceholderText = UiLocalization.T(connected
            ? "Enter a command. Shift+Enter adds a line; Ctrl+Enter runs the script…"
            : "Connect to a server to enter commands…");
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
        DownloadButton.IsEnabled = canManage && selectedEntry is not null && !selectedEntry.IsDirectory && selectedEntry.Name != "..";
        UploadButton.IsEnabled = canManage;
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

    private async Task UploadFilesAsync()
    {
        if (_session is null)
            return;

        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = UiLocalization.T("Select files to upload"),
                AllowMultiple = true
            });
            if (files.Count == 0)
                return;

            var directory = NormalizeRemoteDirectory(RemotePathBox.Text);
            var activeSession = _session;
            foreach (var file in files)
            {
                var remotePath = CombineRemotePath(directory, file.Name);
                var exists = await Task.Run(() => activeSession.Sftp.Exists(remotePath));
                if (exists)
                {
                    var overwrite = await MessageDialog.ConfirmAsync(this, "Overwrite remote file?",
                        $"A file named '{file.Name}' already exists in {directory}. Replace it?", "Overwrite");
                    if (!overwrite)
                        continue;
                }

                using var input = await file.OpenReadAsync();
                var total = input.CanSeek ? input.Length : -1;
                SetStatus($"Uploading {file.Name}…");
                await Task.Run(() => activeSession.Sftp.UploadFile(input, remotePath, true, uploaded =>
                {
                    if (total > 0)
                    {
                        var percent = Math.Clamp((int)(uploaded * 100UL / (ulong)total), 0, 100);
                        Dispatcher.UIThread.Post(() => SetStatus($"Uploading {file.Name}: {percent}%"));
                    }
                }));
                SetStatus($"Uploaded {file.Name}");
            }

            await RefreshRemoteFilesAsync(directory);
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Upload failed", ex.Message);
            SetStatus("Upload failed");
        }
    }

    private async Task DownloadSelectedRemoteFileAsync()
    {
        if (_session is null || RemoteFilesList.SelectedItem is not ListBoxItem item || item.Tag is not RemoteEntry entry || entry.IsDirectory || entry.Name == "..")
            return;

        try
        {
            var destination = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = UiLocalization.T("Save downloaded file"),
                SuggestedFileName = entry.Name
            });
            if (destination is null)
                return;

            var activeSession = _session;
            using var output = await destination.OpenWriteAsync();
            var total = entry.Size;
            SetStatus($"Downloading {entry.Name}…");
            await Task.Run(() => activeSession.Sftp.DownloadFile(entry.FullPath, output, downloaded =>
            {
                if (total > 0)
                {
                    var percent = Math.Clamp((int)(downloaded * 100UL / (ulong)total), 0, 100);
                    Dispatcher.UIThread.Post(() => SetStatus($"Downloading {entry.Name}: {percent}%"));
                }
            }));
            await output.FlushAsync();
            SetStatus($"Downloaded {entry.Name}");
        }
        catch (Exception ex)
        {
            await MessageDialog.ShowAsync(this, "Download failed", ex.Message);
            SetStatus("Download failed");
        }
    }

    private static string NormalizeRemoteDirectory(string? path)
    {
        var value = string.IsNullOrWhiteSpace(path) ? "/" : path.Trim();
        if (!value.StartsWith('/')) value = "/" + value;
        return value.Length > 1 ? value.TrimEnd('/') : value;
    }

    private static string CombineRemotePath(string directory, string fileName)
        => directory == "/" ? "/" + fileName : directory + "/" + fileName;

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
        // Exactly one startup check per process. Manual checks from Preferences are explicit user actions.
        if (_updateCheckStarted)
            return;
        _updateCheckStarted = true;
        await PerformUpdateCheckAsync();
    }

    private async Task CheckForUpdatesManuallyAsync()
    {
        if (_updateCheckInProgress)
        {
            SetStatus("An update check is already running");
            return;
        }
        await PerformUpdateCheckAsync();
    }

    private async Task PerformUpdateCheckAsync()
    {
        if (_updateCheckInProgress)
            return;
        _updateCheckInProgress = true;
        try
        {
            var downloaded = await _updateService.CheckAndDownloadAsync(message =>
                Dispatcher.UIThread.Post(() => SetStatus(message)));
            if (downloaded is null)
                return;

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
        finally
        {
            _updateCheckInProgress = false;
        }
    }

    private (string Background, string Foreground, string LineNumbers, bool IsLight) GetEditorPalette()
        => _preferences.EditorTheme switch
        {
            "light" => ("#FFFFFF", "#1E2937", "#788494", true),
            "midnight" => ("#0B1420", "#DCE7F5", "#60748C", false),
            _ => ("#1E1E1E", "#D4D4D4", "#858585", false)
        };

    private void ApplyEditorThemeToOpenDocuments()
    {
        var palette = GetEditorPalette();
        foreach (var pair in _documents)
        {
            var editor = pair.Key;
            editor.Background = Brush.Parse(palette.Background);
            editor.Foreground = Brush.Parse(palette.Foreground);
            editor.LineNumbersForeground = Brush.Parse(palette.LineNumbers);
            editor.FontFamily = new FontFamily(_preferences.EditorFontFamily);
            editor.FontSize = _preferences.EditorFontSize;
            editor.ShowLineNumbers = _preferences.EditorShowLineNumbers;
            editor.WordWrap = _preferences.EditorWordWrap;
            editor.Options.IndentationSize = _preferences.EditorTabSize;
            editor.Options.ConvertTabsToSpaces = _preferences.EditorUseSpaces;

            if (_textMateThemeActions.TryGetValue(editor, out var changeTheme))
            {
                try { changeTheme(palette.IsLight); }
                catch { /* Keep the editor usable with its current theme if TextMate fails. */ }
            }
        }
    }

    private async void OnSettingsClick(object? sender, RoutedEventArgs e)
    {
        var appVersion = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3) ?? "0.5.0";
        var updated = await SettingsDialog.ShowAsync(this, _preferences, appVersion, CheckForUpdatesManuallyAsync);
        if (updated is null)
            return;

        try
        {
            _preferencesStore.Save(updated);
            var refreshHome = !string.Equals(_preferences.Language, updated.Language, StringComparison.OrdinalIgnoreCase)
                              || !string.Equals(_preferences.Theme, updated.Theme, StringComparison.OrdinalIgnoreCase);
            var selectedTab = EditorTabs.SelectedItem;
            _preferences = updated;
            UiLocalization.SetLanguage(_preferences.Language);
            ThemeManager.Apply(_preferences);
            ApplyEditorThemeToOpenDocuments();
            UiLocalization.Apply(this);
            if (refreshHome)
            {
                AddHomeTab();
                if (selectedTab is TabItem previousTab && EditorTabs.Items.Contains(previousTab))
                    EditorTabs.SelectedItem = previousTab;
            }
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

            var editorPalette = GetEditorPalette();
            var editor = new TextEditor
            {
                Text = decoded.Text,
                ShowLineNumbers = _preferences.EditorShowLineNumbers,
                FontFamily = new FontFamily(_preferences.EditorFontFamily),
                FontSize = _preferences.EditorFontSize,
                LineNumbersForeground = Brush.Parse(editorPalette.LineNumbers),
                Background = Brush.Parse(editorPalette.Background),
                Foreground = Brush.Parse(editorPalette.Foreground),
                WordWrap = _preferences.EditorWordWrap,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
            };
            editor.Options.IndentationSize = _preferences.EditorTabSize;
            editor.Options.ConvertTabsToSpaces = _preferences.EditorUseSpaces;
            editor.Options.EnableRectangularSelection = true;

            try
            {
                var initialTheme = editorPalette.IsLight ? ThemeName.LightPlus : ThemeName.DarkPlus;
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
            AddHomeTab();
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

    private void AddHomeTab()
    {
        var root = new StackPanel { Spacing = 22, Margin = new Thickness(30), HorizontalAlignment = HorizontalAlignment.Stretch };
        var hero = new Border
        {
            CornerRadius = new CornerRadius(18),
            Padding = new Thickness(34, 30),
            BorderThickness = new Thickness(1),
            BorderBrush = Brush.Parse("#31577C"),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#173B5E"), 0),
                    new GradientStop(Color.Parse("#17283D"), 0.58),
                    new GradientStop(Color.Parse("#1B2434"), 1)
                }
            }
        };
        var heroContent = new StackPanel { Spacing = 13, HorizontalAlignment = HorizontalAlignment.Center };
        var brand = new Border
        {
            Width = 62, Height = 62, CornerRadius = new CornerRadius(17),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#55B6FF"), 0),
                    new GradientStop(Color.Parse("#1F5E9D"), 1)
                }
            },
            Child = new TextBlock { Text = "D", FontSize = 36, FontWeight = FontWeight.Bold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
        };
        heroContent.Children.Add(brand);
        heroContent.Children.Add(new TextBlock
        {
            Text = "DewVPS Studio", FontSize = 28, FontWeight = FontWeight.Bold,
            Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center
        });
        _greetingText = new TextBlock
        {
            Text = InternationalGreetings[0], FontSize = 19, FontWeight = FontWeight.SemiBold,
            Foreground = Brush.Parse("#9BD3FF"), HorizontalAlignment = HorizontalAlignment.Center,
            Classes = { "heroGreeting" }
        };
        heroContent.Children.Add(_greetingText);
        heroContent.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("A focused workspace for secure server access, remote files and code."),
            FontSize = 13, Foreground = Brush.Parse("#D0DFED"), TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Center
        });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 10, Margin = new Thickness(0, 9, 0, 0) };
        var add = new Button { Content = UiLocalization.T("＋  Add server"), Classes = { "primary" }, Padding = new Thickness(16, 9) };
        add.Click += OnAddServerClick;
        var connect = new Button { Content = UiLocalization.T("↗  Connect selected server"), Padding = new Thickness(16, 9) };
        connect.Click += async (_, _) =>
        {
            if (_selectedProfile is null && _profiles.Count > 0)
            {
                ServerList.SelectedIndex = 0;
                _selectedProfile = _profiles[0];
                ConnectButton.IsEnabled = true;
            }
            await ConnectSelectedAsync();
        };
        actions.Children.Add(add);
        actions.Children.Add(connect);
        heroContent.Children.Add(actions);
        hero.Child = heroContent;
        root.Children.Add(hero);

        var features = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*") };
        features.Children.Add(CreateHomeFeature("SSH CONNECTIONS", "Manage saved VPS profiles and connect securely with passwords or SSH keys.", "◈"));
        var files = CreateHomeFeature("SFTP FILES", "Browse remote directories, upload and download files, and edit text directly on the server.", "▤");
        files.Margin = new Thickness(5, 0);
        Grid.SetColumn(files, 1); features.Children.Add(files);
        var code = CreateHomeFeature("CODE & TERMINAL", "Work in a syntax-highlighted editor and run single or multi-line shell scripts.", "›_");
        code.Margin = new Thickness(5, 0, 0, 0);
        features.Children.Add(code); Grid.SetColumn(code, 2);
        root.Children.Add(features);

        var quick = new StackPanel { Spacing = 7, Margin = new Thickness(2, 0) };
        quick.Children.Add(new TextBlock { Text = UiLocalization.T("GETTING STARTED"), FontSize = 10, FontWeight = FontWeight.Bold, Foreground = ThemeManager.MutedText });
        quick.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Add a server, select its profile in the left panel and connect. Double-click remote files to open them in the editor. Use the terminal to run commands or multi-line scripts. Drag the panel dividers to customize your workspace."),
            FontSize = 12, LineHeight = 20, Foreground = ThemeManager.SecondaryText, TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(quick);

        var scroll = new ScrollViewer { Content = root, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        var homeTab = EditorTabs.Items.OfType<TabItem>().FirstOrDefault(tab => Equals(tab.Tag, "dewvps-home"));
        if (homeTab is null)
        {
            homeTab = new TabItem { Header = UiLocalization.T("Home"), Tag = "dewvps-home" };
            EditorTabs.Items.Insert(0, homeTab);
        }
        homeTab.Header = UiLocalization.T("Home");
        homeTab.Content = scroll;
        if (EditorTabs.SelectedItem is null)
            EditorTabs.SelectedItem = homeTab;

        _greetingTimer?.Stop();
        _greetingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(3200) };
        _greetingTimer.Tick += async (_, _) =>
        {
            var greeting = _greetingText;
            if (greeting is null) return;
            greeting.Opacity = 0;
            await Task.Delay(210);
            if (!ReferenceEquals(greeting, _greetingText)) return;
            _greetingIndex = (_greetingIndex + 1) % InternationalGreetings.Length;
            greeting.Text = InternationalGreetings[_greetingIndex];
            greeting.FlowDirection = _greetingIndex == 13 ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            greeting.Opacity = 1;
        };
        _greetingTimer.Start();
    }

    private Border CreateHomeFeature(string title, string description, string symbol)
    {
        var panel = new StackPanel { Spacing = 9 };
        panel.Children.Add(new TextBlock { Text = symbol, FontSize = 22, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#69B9F5") });
        panel.Children.Add(new TextBlock { Text = UiLocalization.T(title), FontSize = 10, FontWeight = FontWeight.Bold, Foreground = ThemeManager.SecondaryText });
        panel.Children.Add(new TextBlock { Text = UiLocalization.T(description), FontSize = 12, LineHeight = 18, TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.MutedText });
        return new Border
        {
            Background = (IBrush)(Application.Current?.Resources["PanelBackgroundBrush"] ?? Brush.Parse("#151F2B")),
            BorderBrush = (IBrush)(Application.Current?.Resources["BorderBrush"] ?? Brush.Parse("#29384B")),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16), Child = panel
        };
    }

    private static string GetRemoteParent(string path)
    {
        var trimmed = path.TrimEnd('/');
        var index = trimmed.LastIndexOf('/');
        return index <= 0 ? "/" : trimmed[..index];
    }

    private void SetStatus(string message) => StatusText.Text = UiLocalization.T(message);
}
