using Avalonia.Controls;
using Avalonia.Input;

namespace VPSStudio.Views;

/// <summary>
/// Multiline command editor that reserves Enter for execution and Ctrl+Enter for inserting a line.
/// The event is raised before TextBox's default Enter handling, so the control never inserts an
/// unintended newline when the user runs a command.
/// </summary>
public sealed class CommandInputTextBox : TextBox
{
    // Avalonia styles controls by StyleKey, which defaults to the concrete type.
    // This derived TextBox must reuse the built-in TextBox template; otherwise it
    // is measured as an empty control and cannot display or receive terminal input.
    protected override Type StyleKeyOverride => typeof(TextBox);

    public event EventHandler<KeyEventArgs>? CommandKeyDown;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Enter && CommandKeyDown is not null)
        {
            CommandKeyDown.Invoke(this, e);
            if (e.Handled)
                return;
        }

        base.OnKeyDown(e);
    }
}
