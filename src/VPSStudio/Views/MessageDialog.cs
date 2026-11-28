using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class MessageDialog : Window
{
    private MessageDialog(string title, string message, bool confirm, string acceptLabel = "Continue")
    {
        Title = UiLocalization.T(title);
        Width = 560;
        Height = confirm ? 300 : 250;
        MinWidth = 480;
        MaxWidth = 700;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = ThemeManager.DialogBackground;
        Foreground = ThemeManager.PrimaryText;

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("*,Auto"),
            Margin = new Thickness(22)
        };

        var text = new TextBlock
        {
            Text = UiLocalization.T(message),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 13,
            LineHeight = 19,
            VerticalAlignment = VerticalAlignment.Center
        };
        root.Children.Add(text);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };
        Grid.SetRow(buttons, 1);
        var cancel = new Button { Content = UiLocalization.T(confirm ? "Cancel" : "Close"), MinWidth = 90 };
        cancel.Click += (_, _) => Close(false);
        buttons.Children.Add(cancel);

        if (confirm)
        {
            var accept = new Button { Content = UiLocalization.T(acceptLabel), MinWidth = 130, Classes = { "primary" } };
            accept.Click += (_, _) => Close(true);
            buttons.Children.Add(accept);
        }

        root.Children.Add(buttons);
        Content = root;
    }

    public static Task<bool> ConfirmAsync(Window owner, string title, string message, string acceptLabel = "Continue")
    {
        var dialog = new MessageDialog(title, message, confirm: true, acceptLabel: acceptLabel);
        return dialog.ShowDialog<bool>(owner);
    }

    public static async Task ShowAsync(Window owner, string title, string message)
    {
        var dialog = new MessageDialog(title, message, confirm: false);
        await dialog.ShowDialog<bool>(owner);
    }
}
