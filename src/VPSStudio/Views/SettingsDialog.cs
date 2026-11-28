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

    private SettingsDialog(AppPreferences current)
    {
        Title = UiLocalization.T("Preferences");
        Width = 520;
        Height = 470;
        MinWidth = 480;
        MaxWidth = 620;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse(current.Theme == "light" ? "#F3F6FB" : "#151F2B");
        Foreground = Brush.Parse(current.Theme == "light" ? "#1C2938" : "#E4EAF2");

        _language.Items.Add(UiLocalization.T("English"));
        _language.Items.Add(UiLocalization.T("Русский"));
        _language.SelectedIndex = current.Language == "ru" ? 1 : 0;

        _theme.Items.Add(UiLocalization.T("Dark"));
        _theme.Items.Add(UiLocalization.T("Light"));
        _theme.SelectedIndex = current.Theme == "light" ? 1 : 0;

        _accent.Items.Add(UiLocalization.T("Blue"));
        _accent.Items.Add(UiLocalization.T("Purple"));
        _accent.Items.Add(UiLocalization.T("Teal"));
        _accent.Items.Add(UiLocalization.T("Green"));
        _accent.SelectedIndex = current.Accent switch
        {
            "purple" => 1,
            "teal" => 2,
            "green" => 3,
            _ => 0
        };

        var root = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Margin = new Thickness(24)
        };

        var heading = new StackPanel { Spacing = 5, Margin = new Thickness(0, 0, 0, 22) };
        heading.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Preferences"),
            FontSize = 21,
            FontWeight = FontWeight.SemiBold
        });
        heading.Children.Add(new TextBlock
        {
            Text = UiLocalization.T("Customize the appearance and language of DewVPS Studio."),
            FontSize = 12,
            Foreground = Brush.Parse(current.Theme == "light" ? "#66788E" : "#91A2B8"),
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(heading);

        var fields = new StackPanel { Spacing = 15 };
        AddField(fields, "Interface language", _language);
        AddField(fields, "Appearance", _theme);
        AddField(fields, "Accent color", _accent);
        Grid.SetRow(fields, 1);
        root.Children.Add(fields);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 9,
            Margin = new Thickness(0, 20, 0, 0)
        };
        var cancel = new Button { Content = UiLocalization.T("Cancel"), MinWidth = 100 };
        cancel.Click += (_, _) => Close(null);
        var save = new Button { Content = UiLocalization.T("Save settings"), MinWidth = 140, Classes = { "primary" } };
        save.Click += (_, _) =>
        {
            var result = new AppPreferences
            {
                Language = _language.SelectedIndex == 1 ? "ru" : "en",
                Theme = _theme.SelectedIndex == 1 ? "light" : "dark",
                Accent = _accent.SelectedIndex switch
                {
                    1 => "purple",
                    2 => "teal",
                    3 => "green",
                    _ => "blue"
                }
            };
            Close(result);
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        Grid.SetRow(buttons, 2);
        root.Children.Add(buttons);

        Content = root;
    }

    private static void AddField(Panel parent, string label, Control control)
    {
        var stack = new StackPanel { Spacing = 6 };
        stack.Children.Add(new TextBlock
        {
            Text = UiLocalization.T(label),
            FontSize = 11,
            FontWeight = FontWeight.SemiBold,
            Foreground = Brush.Parse("#91A2B8")
        });
        control.HorizontalAlignment = HorizontalAlignment.Stretch;
        stack.Children.Add(control);
        parent.Children.Add(stack);
    }

    public static Task<AppPreferences?> ShowAsync(Window owner, AppPreferences current)
    {
        var dialog = new SettingsDialog(current);
        return dialog.ShowDialog<AppPreferences?>(owner);
    }
}
