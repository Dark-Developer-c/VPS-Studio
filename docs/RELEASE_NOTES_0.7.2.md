# DewVPS Studio 0.6.0

## Terminal input hotfix

- Fixed the custom terminal input control so Avalonia applies the standard `TextBox` control template and styles.
- Added a dedicated terminal-input style with visible text, caret, border, and placeholder colors.
- Ensured the command field stretches within the terminal layout.
- Preserved keyboard behavior: Enter executes; Ctrl+Enter inserts a newline; the Run button uses the same execution path.

## Notes

This release addresses a UI-template issue in the terminal input control. The SSH shell implementation is retained; no host-key verification or server security checks are bypassed.
