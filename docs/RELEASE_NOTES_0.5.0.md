# DewVPS Studio 0.5.0

## Workspace and window
- Enabled normal window resizing with sensible minimum dimensions and persisted windowed size.
- Replaced the generic Welcome tab with a product home page introducing SSH, SFTP and code workflows.
- Added a rotating DewwBit greeting in 16 languages, including right-to-left layout for Arabic.
- Home page refreshes after language and application-theme changes without creating duplicate Home tabs.

## Code editor preferences
- Added General, Code Format and Updates sections to Preferences.
- Code Format settings include font family, font size, editor color theme, tab width, spaces-versus-tabs, line numbers and word wrap.
- Added a live editor preview for font and color-theme selections.
- Editor preferences are applied to open documents and persisted for future sessions.

## Terminal
- Added a multi-line command/script input area and an Execute action.
- Shift+Enter inserts a line; Ctrl+Enter executes the complete block.
- Multi-line input is normalized to PTY carriage-return line endings and sent through the existing interactive SSH shell.

## SFTP transfers
- Added upload of one or multiple local files through the native Windows file picker.
- Added download of a selected remote file through the native save dialog.
- Added transfer progress in the status bar and overwrite confirmation for existing remote files.

## Updates
- Added an Updates settings page with the installed version, manual update check and recent GitHub release history loaded from the public repository.
- Kept the one-check-per-launch behavior for automatic startup update checks.
