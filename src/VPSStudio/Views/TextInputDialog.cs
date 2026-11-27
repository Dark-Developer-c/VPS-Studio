using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace VPSStudio.Views;

public sealed class TextInputDialog : Window
{
    private readonly TextBox _input;

    private TextInputDialog(string title, string prompt, string initialValue)
    {
        Title = title;
        Width = 480;
        Height = 190;
        MinWidth = 420;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#252526");
        Foreground = Brush.Parse("#D4D4D4");

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"),
            Margin = new Thickness(20),
            RowSpacing = 12
        };

        root.Children.Add(new TextBlock
        {
            Text = prompt,
            FontSize = 13,
            Foreground = Brush.Parse("#D4D4D4"),
            TextWrapping = TextWrapping.Wrap
        });

        _input = new TextBox
        {
            Text = initialValue,
            PlaceholderText = "Name",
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

        var cancel = new Button { Content = "Cancel", MinWidth = 90 };
        cancel.Click += (_, _) => Close(null);
        var create = new Button { Content = "Create", MinWidth = 100, Classes = { "primary" } };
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
