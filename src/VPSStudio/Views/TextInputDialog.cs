using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class TextInputDialog : Window
{
    private readonly TextBox _input;

    private TextInputDialog(string title, string prompt, string initialValue)
    {
        Title = UiLocalization.T(title);
        Width = 480;
        Height = 190;
        MinWidth = 420;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ThemeManager.DialogBackground;
        Foreground = ThemeManager.PrimaryText;

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"),
            Margin = new Thickness(20),
            RowSpacing = 12
        };

        root.Children.Add(new TextBlock
        {
            Text = UiLocalization.T(prompt),
            FontSize = 13,
            Foreground = ThemeManager.PrimaryText,
            TextWrapping = TextWrapping.Wrap
        });

        _input = new TextBox
        {
            Text = initialValue,
            PlaceholderText = UiLocalization.T("Name"),
            FontSize = 13
        };
        Grid.SetRow(_input, 1);
        root.Children.Add(_input);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };
        Grid.SetRow(buttons, 3);

        var cancel = new Button { Content = UiLocalization.T("Cancel"), MinWidth = 90 };
        cancel.Click += (_, _) => Close(null);
        var create = new Button { Content = UiLocalization.T("Create"), MinWidth = 100, Classes = { "primary" } };
        create.Click += (_, _) => Close(_input.Text?.Trim());
        buttons.Children.Add(cancel);
        buttons.Children.Add(create);
        root.Children.Add(buttons);

        _input.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                Close(_input.Text?.Trim());
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close(null);
            }
        };

        Opened += (_, _) =>
        {
            _input.Focus();
            _input.SelectAll();
        };
        Content = root;
    }

    public static Task<string?> ShowAsync(Window owner, string title, string prompt, string initialValue = "")
    {
        var dialog = new TextInputDialog(title, prompt, initialValue);
        return dialog.ShowDialog<string?>(owner);
    }
}
