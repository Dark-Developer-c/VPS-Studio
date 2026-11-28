using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using VPSStudio.Models;
using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class ServerDialog : Window
{
    private readonly TextBox _name = new() { PlaceholderText = UiLocalization.T("Production VPS"), Text = "" };
    private readonly TextBox _host = new() { PlaceholderText = "203.0.113.10" };
    private readonly TextBox _port = new() { Text = "22" };
    private readonly TextBox _username = new() { Text = "root" };
    private readonly ComboBox _authMode = new() { MinWidth = 180 };
    private readonly TextBox _password = new() { PasswordChar = '●', PlaceholderText = UiLocalization.T("SSH password") };
    private readonly TextBox _keyPath = new() { PlaceholderText = "C:\\Users\\You\\.ssh\\id_ed25519" };
    private readonly TextBox _keyPassphrase = new() { PasswordChar = '●', PlaceholderText = UiLocalization.T("Key passphrase") };
    private readonly CheckBox _remember = new() { Content = UiLocalization.T("Remember credentials (encrypted with Windows DPAPI)"), IsChecked = true };
    private readonly TextBlock _error = new() { Foreground = Brush.Parse("#F48771"), FontSize = 11, TextWrapping = TextWrapping.Wrap };

    public ServerProfile? Result { get; private set; }
    public ServerSecret Secret { get; private set; } = new();

    public ServerDialog()
    {
        Title = UiLocalization.T("Add SSH server");
        Width = 570;
        Height = 670;
        MinWidth = 520;
        MaxWidth = 650;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ThemeManager.DialogBackground;
        Foreground = ThemeManager.PrimaryText;

        _authMode.Items.Add(UiLocalization.T("Password"));
        _authMode.Items.Add(UiLocalization.T("SSH private key"));
        _authMode.SelectedIndex = 0;
        _authMode.SelectionChanged += (_, _) => UpdateAuthFields();

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Margin = new Thickness(22)
        };
        var heading = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 0, 18) };
        heading.Children.Add(new TextBlock { Text = UiLocalization.T("New server connection"), FontSize = 19, FontWeight = FontWeight.SemiBold });
        heading.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Save an SSH profile to reconnect without re-entering the server details."),
            Foreground = ThemeManager.MutedText, FontSize = 12
        });
        root.Children.Add(heading);

        var form = new StackPanel { Spacing = 11 };
        AddField(form, UiLocalization.T("Display name"), _name);
        AddField(form, UiLocalization.T("IP address or hostname"), _host);
        var addressGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,120") };
        var portPanel = new StackPanel { Spacing = 5 };
        portPanel.Children.Add(Label(UiLocalization.T("SSH port")));
        portPanel.Children.Add(_port);
        var userPanel = new StackPanel { Spacing = 5 };
        userPanel.Children.Add(Label(UiLocalization.T("Username")));
        userPanel.Children.Add(_username);
        Grid.SetColumn(userPanel, 0);
        Grid.SetColumn(portPanel, 1);
        addressGrid.Children.Add(userPanel);
        addressGrid.Children.Add(portPanel);
        form.Children.Add(addressGrid);
        AddField(form, UiLocalization.T("Authentication"), _authMode);
        AddField(form, UiLocalization.T("Password"), _password);
        AddField(form, UiLocalization.T("Private key file path"), _keyPath);
        AddField(form, UiLocalization.T("Private key passphrase (optional)"), _keyPassphrase);
        form.Children.Add(_remember);
        form.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("For the first connection, DewVPS Studio will show the server's SHA-256 host-key fingerprint and ask you to trust it. A changed fingerprint is blocked."),
            Foreground = ThemeManager.SecondaryText, FontSize = 11, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0)
        });
        form.Children.Add(_error);
        Grid.SetRow(form, 1);
        root.Children.Add(form);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(0, 18, 0, 0)
        };
        var cancel = new Button { Content = UiLocalization.T("Cancel"), MinWidth = 90 };
        cancel.Click += (_, _) => Close();
        var save = new Button { Content = UiLocalization.T("Save server"), MinWidth = 110, Classes = { "primary" } };
        save.Click += (_, _) => SaveProfile();
        actions.Children.Add(cancel);
        actions.Children.Add(save);
        Grid.SetRow(actions, 2);
        root.Children.Add(actions);

        Content = root;
        UpdateAuthFields();
    }

    private static TextBlock Label(string text) => new()
    {
        Text = UiLocalization.T(text),
        FontSize = 11,
        Foreground = ThemeManager.MutedText
    };

    private static void AddField(Panel parent, string label, Control control)
    {
        var block = new StackPanel { Spacing = 5 };
        block.Children.Add(Label(label));
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        block.Children.Add(control);
        parent.Children.Add(block);
    }

    private void UpdateAuthFields()
    {
        var useKey = _authMode.SelectedIndex == 1;
        _password.IsVisible = !useKey;
        _keyPath.IsVisible = useKey;
        _keyPassphrase.IsVisible = useKey;
        // Hide labels by toggling the corresponding field wrappers is deliberately avoided so the form stays compact.
        if (_password.Parent is StackPanel passwordPanel)
            passwordPanel.IsVisible = !useKey;
        if (_keyPath.Parent is StackPanel keyPanel)
            keyPanel.IsVisible = useKey;
        if (_keyPassphrase.Parent is StackPanel phrasePanel)
            phrasePanel.IsVisible = useKey;
    }

    private void SaveProfile()
    {
        _error.Text = string.Empty;
        if (string.IsNullOrWhiteSpace(_name.Text) || string.IsNullOrWhiteSpace(_host.Text)
            || string.IsNullOrWhiteSpace(_username.Text))
        {
            _error.Text = UiLocalization.T("Name, host and username are required.");
            return;
        }

        if (!int.TryParse(_port.Text, out var port) || port is < 1 or > 65535)
        {
            _error.Text = UiLocalization.T("Enter a valid TCP port between 1 and 65535.");
            return;
        }

        var mode = _authMode.SelectedIndex == 1 ? SshAuthenticationMode.PrivateKey : SshAuthenticationMode.Password;
        if (mode == SshAuthenticationMode.Password && string.IsNullOrEmpty(_password.Text))
        {
            _error.Text = UiLocalization.T("Enter the SSH password, or choose private-key authentication.");
            return;
        }

        if (mode == SshAuthenticationMode.PrivateKey && string.IsNullOrWhiteSpace(_keyPath.Text))
        {
            _error.Text = UiLocalization.T("Select the path to an SSH private key.");
            return;
        }

        Result = new ServerProfile
        {
            Name = _name.Text.Trim(),
            Host = _host.Text.Trim(),
            Port = port,
            Username = _username.Text.Trim(),
            AuthenticationMode = mode,
            PrivateKeyPath = mode == SshAuthenticationMode.PrivateKey ? _keyPath.Text?.Trim() : null,
            RememberCredentials = _remember.IsChecked == true
        };
        Secret = new ServerSecret
        {
            Password = _password.Text ?? string.Empty,
            KeyPassphrase = _keyPassphrase.Text ?? string.Empty
        };
        Close(Result);
    }
}
