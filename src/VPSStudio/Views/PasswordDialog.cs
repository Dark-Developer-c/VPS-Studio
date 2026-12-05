using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class PasswordDialog : Window
{
    private readonly TextBox _password = new() { PasswordChar = '●', PlaceholderText = UiLocalization.T("Export passphrase") };
    private readonly TextBox? _confirmation;
    private readonly TextBlock _error = new() { Foreground = Brush.Parse("#F48771"), FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly bool _requireConfirmation;
    private readonly TaskCompletionSource<string?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private PasswordDialog(string title, string prompt, bool requireConfirmation)
    {
        _requireConfirmation = requireConfirmation;
        Title = UiLocalization.T(title);
        Width = 480;
        Height = requireConfirmation ? 300 : 245;
        MinWidth = 420;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ThemeManager.DialogBackground;
        Foreground = ThemeManager.PrimaryText;

        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto"), Margin = new Thickness(22), RowSpacing = 11 };
        root.Children.Add(new TextBlock { Text = UiLocalization.T(prompt), TextWrapping = TextWrapping.Wrap, Foreground = ThemeManager.SecondaryText, FontSize = 12 });
        Grid.SetRow(_password, 1);
        root.Children.Add(_password);

        if (requireConfirmation)
        {
            _confirmation = new TextBox { PasswordChar = '●', PlaceholderText = UiLocalization.T("Confirm passphrase") };
            Grid.SetRow(_confirmation, 2);
            root.Children.Add(_confirmation);
        }

        Grid.SetRow(_error, 3);
        root.Children.Add(_error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var cancel = new Button { Content = UiLocalization.T("Cancel"), MinWidth = 92 };
        cancel.Click += (_, _) => Finish(null);
        var confirm = new Button { Content = UiLocalization.T(requireConfirmation ? "Export" : "Continue"), Classes = { "primary" }, MinWidth = 104 };
        confirm.Click += (_, _) => Confirm();
        buttons.Children.Add(cancel);
        buttons.Children.Add(confirm);
        Grid.SetRow(buttons, 4);
        root.Children.Add(buttons);

        _password.KeyDown += OnKeyDown;
        if (_confirmation is not null)
            _confirmation.KeyDown += OnKeyDown;
        Closed += (_, _) => _completion.TrySetResult(null);
        Opened += (_, _) => _password.Focus();
        Content = root;
    }

    public static async Task<string?> ShowAsync(Window owner, string title, string prompt, bool requireConfirmation)
    {
        var dialog = new PasswordDialog(title, prompt, requireConfirmation);
        _ = dialog.ShowDialog(owner);
        return await dialog._completion.Task;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            Confirm();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Finish(null);
        }
    }

    private void Confirm()
    {
        var value = _password.Text ?? string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            _error.Text = UiLocalization.T("Enter the passphrase.");
            return;
        }
        if (_requireConfirmation && value.Length < 12)
        {
            _error.Text = UiLocalization.T("Use at least 12 characters for a portable export passphrase.");
            return;
        }
        if (_confirmation is not null && !string.Equals(value, _confirmation.Text, StringComparison.Ordinal))
        {
            _error.Text = UiLocalization.T("Passphrases do not match.");
            _confirmation.Focus();
            return;
        }
        Finish(value);
    }

    private void Finish(string? value)
    {
        _completion.TrySetResult(value);
        Close();
    }
}
