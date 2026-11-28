# DewVPS Studio — WinGet submission kit

This package contains a WinGet community manifest set for `DewwBit.DewVPSStudio` version `0.4.2`, plus a PowerShell generator for subsequent releases.

## Important checks before submitting

- The GitHub Release must contain the exact `DewwBit.DewVPSStudio-win-Setup.exe` referenced by the installer manifest.
- The installer SHA-256 below was supplied from the downloaded v0.4.2 release asset. Recalculate it if the release asset changes.
- The manifest uses the currently recommended community schema `1.28.0`.
- The WinGet community repository requires a multi-file manifest with schema headers, one package version per PR, and manifest files only.
- The installer was locally tested in interactive/default and `--silent` modes. SmartScreen may still show an OS-level unknown-publisher warning because the Setup.exe is not Authenticode-signed; that prompt is outside Velopack's installer switches. Test in a clean Windows Sandbox and consider code signing before public distribution.

## Manifest folder

Copy only these three files into `manifests/d/DewwBit/DewVPSStudio/0.4.2/` in your fork of `microsoft/winget-pkgs`:

- `DewwBit.DewVPSStudio.yaml`
- `DewwBit.DewVPSStudio.locale.en-US.yaml`
- `DewwBit.DewVPSStudio.installer.yaml`

Do not submit this README or the generator to `winget-pkgs`. The community repository requires the PR to contain only one version's manifest files.

## Installer switch mapping

- `Silent: --silent` — Velopack documents that this hides all dialogs and automatically answers prompts.
- `SilentWithProgress: --verbose` — Velopack documents that this prints diagnostic messages to the console; it does not suppress the normal Setup experience. Verify on a clean test machine that it completes without user interaction.

Velopack Setup options: https://docs.velopack.io/reference/cli/content/setup-windows

## Validate

From the application repository root, run:

```powershell
winget validate --manifest .\winget-manifest\d\DewwBit\DewVPSStudio\0.4.2
```

Then test both modes separately in a disposable Windows VM or Sandbox:

```powershell
winget install --manifest .\winget-manifest\d\DewwBit\DewVPSStudio\0.4.2
```

```powershell
winget install --manifest .\winget-manifest\d\DewwBit\DewVPSStudio\0.4.2 --silent
```

## Submit

1. Check that no existing PR already submits `DewwBit.DewVPSStudio` version `0.4.2`.
2. Fork `https://github.com/microsoft/winget-pkgs`.
3. Copy only the three YAML files into the folder shown above.
4. Validate the manifest in the fork checkout.
5. Push a branch and open a PR against `microsoft/winget-pkgs`.
6. Complete any Microsoft CLA prompt and respond to validation feedback.

Official first-time checklist: https://github.com/microsoft/winget-pkgs/blob/master/doc/FirstContribution.md

## SHA-256 for the v0.4.2 installer

`2BF0DC478663B160FB808A947EEC8FFFC824FD1B047A2101EA3054E165C4AC3C`
