# DewVPS Studio

A Windows desktop workspace for managing VPS servers over SSH/SFTP, editing remote text files, and running shell commands.

**Current version:** 0.4.2 preview  
**Target OS:** Windows 10 (22H2) / Windows 11  
**Target framework:** .NET 10  
**UI framework:** Avalonia 12  

## What is included in this preview

- Save SSH profiles by display name, host/IP, port and username.
- Connect using a password or an SSH private key (including an optional key passphrase).
- Store credentials encrypted with Windows DPAPI for the current Windows user. Credentials are not written as plain text in `servers.json`.
- Pin the server's SHA-256 SSH host-key fingerprint on first connection. If a previously trusted fingerprint changes, the connection is blocked.
- Browse remote directories over SFTP.
- Create remote text files and folders; delete remote files and empty folders after confirmation.
- Open remote text files in multiple editor tabs.
- Edit files with line numbers, VS Code-compatible Dark+ / Light+ syntax highlighting via TextMate grammars for supported extensions, rectangular selection, undo/redo, standard text selection and clipboard shortcuts.
- Save changes directly to the remote file with `Ctrl+S`.
- Run shell commands through an SSH pseudo-terminal using the terminal input row.
- Close the active editor tab with `Ctrl+W`.
- Customize the application with Dark / Light appearance and Blue / Purple / Teal / Green accents.
- Switch the interface between English and Russian; preferences persist across restarts.
- Run a single bounded GitHub update check at startup. When the latest release is not newer, the app displays an up-to-date status and ends the check without polling or retrying.

The editor accepts text files regardless of their filename extension. Binary data is deliberately not loaded into the text editor, because doing so could corrupt it. UTF-8, UTF-8 with BOM, UTF-16 LE/BE and UTF-32 LE/BE are detected; other valid byte sequences fall back to Latin-1. Existing line endings are preserved when saving.

## Prerequisites

1. Windows 10 22H2 or Windows 11, x64.
2. The .NET 10 SDK (not only the runtime).
3. Internet access during the first restore so NuGet can download the referenced packages.

.NET 10 is used as the current LTS baseline for Avalonia 12. Microsoft currently lists .NET 10 as active LTS through November 14, 2028. Note that Microsoft's current .NET 10 support matrix limits Windows 10 support to LTSC/Enterprise releases; standard Windows 10 22H2 is past its OS support lifecycle. Avalonia itself lists Windows 10 22H2 as a supported desktop target. Check the linked vendor support pages for the exact support matrix in your environment.

## Run from source

Open PowerShell in this folder:

```powershell
dotnet --info
dotnet restore .\VPSStudio.sln
dotnet run --project .\src\VPSStudio\VPSStudio.csproj
```

Or open `VPSStudio.sln` in Visual Studio and run the `VPSStudio` project.

## Publish a Windows build

```powershell
dotnet publish .\src\VPSStudio\VPSStudio.csproj `
  -c Release `
  -r win-x64 `
  --self-contained true `
  -o .\publish\win-x64
```

The first public build is framework-dependent at development time; a self-contained publish includes the .NET runtime. For Windows 10 systems, validate the resulting build on the exact Windows edition and patch level that will be used.

## Local data and credentials

For compatibility with the first preview, the internal data folder is still named `VPSStudio`; this preserves saved profile locations while the app branding changes. Profiles are stored in:

```text
%APPDATA%\VPSStudio\servers.json
```

Encrypted credential blobs are stored separately under:

```text
%APPDATA%\VPSStudio\secrets\
```

Windows DPAPI uses `DataProtectionScope.CurrentUser`. A secret is intended to be decrypted only by the same Windows user profile on the same machine. Do not copy the encrypted secret folder to another PC expecting it to work. The server address and connection metadata are stored in `servers.json`; passwords and key passphrases are not.

If "Remember credentials" is unchecked in the Add Server dialog, the secret is kept only in the current app process and is lost when DewVPS Studio closes.

## Preferences and update checks in 0.4.2

Open **Settings** from the top bar to choose the interface language (English / Russian), application theme (Dark / Light), and accent color (Blue / Purple / Teal / Green). The code editor switches between TextMate Dark+ and Light+ alongside the application theme. Preferences are stored in `%APPDATA%\DewVPS Studio\preferences.json`; they are kept separate from server profiles and DPAPI-encrypted credentials.

The installed build performs one GitHub latest-release metadata check per launch, with a default 12-second timeout. If the stable release tag is the same as or older than the installed version, it reports that the app is up to date and returns immediately without starting a Velopack feed request. There is no timer, polling loop, or automatic retry. If GitHub is unreachable or the check times out, the app continues working normally.

## Current limitations

This is an initial working foundation, not a feature-complete SSH terminal replacement yet:

- The terminal accepts a command line and writes it to a remote pseudo-terminal. It does not yet emulate the full xterm/VT screen, render ANSI colors, support interactive full-screen programs such as `top`/`vim`, or forward all individual keypresses (arrows, Ctrl+C, tab completion, resize).
- Remote upload/download, rename and drag-and-drop are not yet included. File creation, folder creation, file deletion and empty-folder deletion are supported.
- The first version does not yet include a server-profile edit/delete screen.
- Large-file streaming, remote save conflict detection and atomic remote saves are planned.
- Syntax highlighting depends on the language definitions bundled with AvaloniaEdit. Unknown extensions remain editable as plain text.
- The project has been source-reviewed, but it has not been compiled in the build environment used to prepare this archive because that environment does not have the .NET SDK and cannot reach NuGet. Run the restore/build commands above on Windows before relying on it for production changes.

## Planned next steps

1. Complete remote file operations: upload, download, create, rename, delete and safe overwrite.
2. Replace the first command-input panel with a full xterm.js-based terminal surface.
3. Add a profile manager: edit/delete, groups, favorites, connection tests and key-file picker.
4. Improve editor UX: search/replace, go to line, save indicators, encoding selector, language selection and configurable shortcuts.
5. Add local file tabs and split editor groups.
6. Add reconnect handling, session logging, transfer progress and remote file conflict detection.


## 0.1.1 — hotfix

- Fixed password and SSH key passphrase inputs in the server dialog. Avalonia uses `TextBox` with `PasswordChar` for masked input; it does not provide a `PasswordBox` control.


## 0.1.2 — compile fixes

- Changed the SFTP entry size model to `long`, matching SSH.NET file attributes and removing the implicit `long` to `ulong` conversion error.
- Added the `Avalonia.Layout` namespace for `Orientation`.
- Replaced deprecated `TextBox.Watermark` usages with `PlaceholderText` in C# and AXAML.
- Made the optional private-key path assignment null-safe.


## 0.1.3 — Avalonia XAML fix

- Qualified the terminal TextBox scroll bar settings as `ScrollViewer.VerticalScrollBarVisibility` and `ScrollViewer.HorizontalScrollBarVisibility`, because these are attached properties declared by Avalonia's `ScrollViewer`, not direct `TextBox` properties.

## 0.2.0 — DewVPS Studio identity & workspace improvements

- Rebranded to DewVPS Studio, including the new D icon and Windows window icon.
- Explorer panel is wider and can be resized with the vertical splitter.
- Editor and terminal area can be resized with the horizontal splitter.
- Double-clicking a remote file opens it in a document tab; each document tab has its own close button.
- Format Document supports built-in JSON/XML and Nginx indentation formatting, plus installed CLI formatters (Black for Python, clang-format for C/C++/C#/Java, Prettier for JS/TS/HTML/CSS/YAML/TOML, gofmt, rustfmt, shfmt). Use Ctrl+Shift+I. External formatters run on the Windows PC, must be installed locally and available in PATH; formatting is not guaranteed for every file type.
- Double-click opens remote files; explorer rows are larger and each document tab has an individual close button.


## 0.2.1 — Avalonia/.NET compile fixes

- Fixed XML declaration detection in the built-in XML formatter. `XmlDocument` does not expose an `XmlDeclaration` property; the formatter now checks the document's child nodes for an `XmlDeclaration` node and preserves whether the source included one.
- Fixed remote file row tooltips by assigning the `ToolTip.Tip` attached property through `ToolTip.SetTip(...)`, which is the Avalonia API for tooltips on controls.


## 0.2.2 — startup and XAML loading fix

- Added a public parameterless `MainWindow` constructor while retaining the explicit services constructor. This also addresses Avalonia's runtime-loader reachability warning for the window.
- Corrected the window icon resource URI to use the actual assembly name, `DewVPSStudio` (the assembly was renamed during rebranding, but the XAML URI still referred to `VPSStudio`).
- Added startup exception reporting: fatal startup errors are shown in a Windows message box and appended to `%LOCALAPPDATA%\DewVPS Studio\Logs\startup.log` instead of disappearing without diagnostics.
- The `App` now constructs the window through the parameterless entry point.

## 0.3.0 — remote file operations and install/update pipeline

### Remote SFTP explorer

- Added **New File** and **New Folder** actions in the remote files toolbar.
- Newly created files are empty text files and are opened in the editor automatically.
- Added **Delete** for the selected remote file or empty directory. Deletion is permanent and requires confirmation.
- Non-empty remote directories are not recursively deleted in this preview. This avoids accidentally removing a directory tree with one click.
- If a file is open in the editor, DewVPS Studio closes its tab before deleting it. A dirty document still requires explicit confirmation to discard unsaved changes.
- SFTP server permissions apply: a user without write/delete rights will see the server's error message.

### Installable Windows build and GitHub updates

This version integrates [Velopack](https://docs.velopack.io/) for packaging and updates.

- The Windows release is a per-user installable `Setup.exe` (Velopack installs under `%LOCALAPPDATA%` and creates Start Menu/Desktop shortcuts).
- The installed application checks the configured GitHub repository's **Velopack Releases feed** once on startup.
- If a newer release exists, the app downloads the package, verifies its checksum through Velopack, and asks whether to restart and apply it now.
- If the user postpones the restart, the downloaded update is applied by Velopack at the next launch.
- Update checks are skipped for `dotnet run` / Visual Studio builds. Updates are only active for a real installed Velopack package.
- Server profiles and DPAPI-encrypted credentials remain under `%APPDATA%\VPSStudio`, outside the application install directory, so replacing the app version does not replace those user files.

#### Official GitHub repository

The updater is configured to use the official public repository:

`https://github.com/Dark-Developer-c/VPS-Studio`

The packaged application checks this repository's Velopack GitHub Releases feed on startup. It downloads a newer stable package when available, verifies it through Velopack, then asks whether to restart and apply the update. If postponed, the staged update is applied on the next launch. `dotnet run` development sessions intentionally do not self-update.

The updater requires public GitHub Releases. The unauthenticated GitHub source is suitable for the expected low-volume distribution, but it is subject to GitHub API rate limits. Private repository support is not enabled; do not embed a personal access token in source code or `UpdateSource.json`.

#### First install and release workflow

The compatibility hotfix release from this source set is `v0.4.1`. Push the project to the official repository, then create and push a tag:

```powershell
git add .
git commit -m "Prepare DewVPS Studio 0.4.0"
git push origin main
git tag v0.4.0
git push origin v0.4.0
```

GitHub Actions will build a self-contained `win-x64` application, create the Velopack `Setup.exe` and update package, then publish the GitHub Release. For this source state, publish the annotated tag `v0.4.2` after confirming it does not already exist. The next release must use a higher version, such as `v0.4.3`. See `docs/RELEASES_AND_SIGNING.md` for signing setup.

#### Package locally without publishing

Requirements: .NET 10 SDK and internet access for NuGet/Velopack CLI restore.

```powershell
.\package-win-x64.ps1
```

The script creates `Releases\Setup.exe`. It does not publish to GitHub; publishing is handled by the GitHub Actions release workflow. The official repository URL is preconfigured.

### Security and operational notes

- The app downloads release packages, not arbitrary source files from the default branch. This is intentional: a versioned release feed and package checksums are safer and more reliable than copying raw repository files over an installed program.
- Never store passwords, SSH private keys, GitHub personal access tokens, or other secrets in `UpdateSource.json` or in a public repository.
- Keep user data in AppData, not in the Velopack-managed application directory; the app's `current` install folder is replaced during updates.
- This source preview has not been compiled in the build environment because the .NET SDK is absent there. Run the restore/build/package commands on Windows and report any compiler output before using the installer on production machines.


## 0.4.0 — visual refinement and official release channel

- Refreshed the dark interface with a consistent navy/blue color system, clearer surface hierarchy, rounded panels, modern buttons and larger panel headings.
- Added subtle brush/opacity transitions for button hover/press, list selection, tabs and draggable splitters.
- Improved the explorer, editor and terminal panel spacing and visual grouping without changing their control names or event wiring.
- Configured the startup updater for the official public repository `https://github.com/Dark-Developer-c/VPS-Studio`.
- Added a release-validation GitHub Actions workflow for pushes and pull requests.
- Updated release packaging to v0.4.0 and added optional Authenticode signing through GitHub Actions secrets.
- Added release and code-signing documentation.


## 0.4.1 — Avalonia XAML compatibility hotfix

- Removed the unsupported `TextBlock.CharacterSpacing` setter from the section-title theme style.
- Bumped the application and local Velopack package version to 0.4.1.


## 0.4.2 — preferences, Russian UI and bounded update checks

- Added a Preferences dialog accessible from the top bar.
- Added persistent language selection (English / Russian).
- Added live appearance customization with Dark / Light themes and Blue / Purple / Teal / Green accent colors. Palette resources use Avalonia DynamicResource so the main workspace updates without restarting.
- Preferences are stored separately in `%APPDATA%\DewVPS Studio\preferences.json`; server profiles and DPAPI secrets remain untouched.
- Added a one-check-per-launch updater flow. A completed check that finds no update displays an up-to-date status and returns; it does not poll or retry in a loop.
- Added a bounded GitHub latest-release preflight with a configurable 12-second timeout. If the published tag is not newer than the installed app, the Velopack feed is not queried.
- The update-check timeout is configurable in `UpdateSource.json` (`CheckTimeoutSeconds`, 5–30 seconds).
- Updated the local Windows package script to read the package version from the project file instead of a hard-coded version.

For this source state, publish the annotated tag `v0.4.2` only after confirming that it is not already present. The `release.yml` workflow builds the signed (when certificate secrets exist) Velopack package and publishes the GitHub Release. The following release must use a higher version, such as `v0.4.3`.
