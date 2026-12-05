# DewVPS Studio: installation, updates and signing

Official source repository:

`https://github.com/Dark-Developer-c/VPS-Studio`

## Automatic updates

The installed app checks the GitHub Releases feed on startup through Velopack. The release channel is public and stable-only. Development runs (`dotnet run`) do not self-update; update application is enabled only for a Velopack-installed copy.

The repository URL is embedded in `src/VPSStudio/UpdateSource.json`. The release workflow writes the current repository URL again at build time, so packages created by GitHub Actions always point to the official repository.

Updates are versioned packages attached to GitHub Releases, not files copied from the repository's default branch. Velopack verifies package integrity before applying the update. Keep application data and credentials in AppData, never in the install directory.

## Local Windows package

Install the .NET 10 SDK and make sure the machine can reach NuGet. From the repository root:

```powershell
.\package-win-x64.ps1
```

The script creates `Releases\Setup.exe` and the Velopack package assets. It does not publish to GitHub.

## Publish an update

Use a new semantic version and never reuse a release tag. For example, for the next release:

```powershell
git fetch --tags origin
git ls-remote --tags origin "refs/tags/v0.6.0"
```

If the tag does not exist, review the working tree before committing. Do not commit generated installers, `.nupkg` files, publish output, private certificates, passwords, or local WinGet download artifacts. The `.gitignore` excludes the common build and transfer directories.

```powershell
git status
git add .
git status
git commit -m "Release DewVPS Studio 0.6.0"
git push origin HEAD
git tag -a v0.6.0 -m "DewVPS Studio 0.6.0"
git push origin v0.6.0
```

The `Build and publish DewVPS Studio` GitHub Actions workflow builds a self-contained Windows x64 app, explicitly packages it for `win-x64`, signs the PE files and Velopack installer, verifies the signatures, then publishes a GitHub Release. It is triggered by tags matching `v*`. The workflow intentionally fails before publication if the trusted code-signing secrets are not configured.

The `Validate DewVPS Studio` workflow runs restore/build validation on pushes and pull requests to `Main`, `main` or `master`.

## Optional Authenticode signing with a PFX certificate

The release workflow supports a Windows code-signing certificate without putting the private key in source control.

1. Obtain a genuine Authenticode code-signing certificate from a trusted certificate authority. Keep the PFX and password private.
2. In GitHub, open **Settings → Secrets and variables → Actions** for the repository.
3. Add repository secrets:
   - `WINDOWS_SIGNING_PFX_BASE64` — Base64 text of the PFX file.
   - `WINDOWS_SIGNING_PFX_PASSWORD` — the PFX password.
4. A release tag pushed after the secrets are configured will pass the signing parameters to Velopack during packaging. Velopack signs the app's PE files and its installer as part of the package operation.

To encode a PFX file locally (do not commit the result):

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes(".\codesign.pfx")) | Set-Clipboard
```

If either secret is absent, the public release workflow fails closed and does not publish an unsigned release. Local packaging can still be performed unsigned for development, but it will not have a trusted publisher identity. Do not create a self-signed certificate for public distribution: Windows does not trust it by default. Never send the PFX or password in chat, issues, commits, or pull requests.

## Open-source signing option

SignPath Foundation advertises free code signing for qualifying open-source projects. Its current eligibility terms require an OSI-approved open-source license, no proprietary components, active maintenance, an existing release, and public documentation. This repository does not currently declare a `LICENSE` file in the prepared source tree, so eligibility is not established. Decide the project's license before applying; do not add a license without making that deliberate project decision.

## SmartScreen expectations

A valid signature identifies the publisher and lets reputation accumulate across releases, but does not guarantee that the first download will be warning-free. Microsoft says SmartScreen reputation depends on both publisher reputation and file reputation; new signed releases can still receive an initial warning. Unsigned releases have to build reputation separately for each file hash.


## Updater behavior

The application performs a single check per launch. It first queries the public GitHub `releases/latest` API with a 12-second timeout. If the latest stable tag is not newer than the installed version, the UI reports that the application is up to date and returns without asking Velopack to enumerate the update feed. There is no polling or retry timer. If the GitHub request times out, the check ends and the app continues normally. When a newer tag is found, Velopack validates the release feed and downloads the package. `CheckTimeoutSeconds` in `src/VPSStudio/UpdateSource.json` may be set from 5 to 30 seconds.

## Preferences

- Interface language: English or Russian.
- Application appearance: Dark or Light. Open editor tabs switch between TextMate Dark+ and Light+ as well.
- Accent color: Blue, Purple, Teal or Green.
- Preferences are saved in `%APPDATA%\DewVPS Studio\preferences.json`, separate from server profiles and DPAPI-encrypted credentials.


## Authenticode signing (release pipeline)

The Windows release workflow reads `WINDOWS_SIGNING_PFX_BASE64` and `WINDOWS_SIGNING_PFX_PASSWORD` from GitHub Actions Secrets. The base64 value must be the full contents of a trusted code-signing PFX file. The workflow writes the PFX to the ephemeral runner, passes absolute certificate paths to Velopack `--signParams`, verifies the generated Setup.exe signature, and deletes the temporary PFX in a `finally` block.

For local packaging, set `WINDOWS_SIGNING_CERTIFICATE_PATH` and `WINDOWS_SIGNING_CERTIFICATE_PASSWORD` in the current PowerShell session before running `package-win-x64.ps1`. The script explicitly packages for `win-x64` and verifies the installer signature when a certificate is supplied.

A genuine publicly trusted certificate must be obtained independently. A self-signed certificate is suitable only for controlled testing and will not remove SmartScreen/unknown-publisher warnings for general users. Signing does not guarantee immediate SmartScreen reputation.

## Portable server configuration

Use Import/Export in the Servers section. Export creates a `.dewvps` encrypted bundle. The passphrase is used with PBKDF2-SHA256 and AES-256-GCM; it is not stored in the bundle. On import, credentials are re-encrypted by Windows DPAPI for the current Windows account. SSH private-key files are not embedded; only their configured paths are transferred.

## Release 0.6.0 terminal and server tools

- Enter executes the current terminal input. Ctrl+Enter inserts a newline. Multi-line scripts are submitted as one input block.
- ANSI SGR output colors include the standard 16-color palette, 256-color and true-color foreground/background, bold and italic. The terminal remains a shell-stream view, not a complete VT/xterm emulator; full-screen TUI applications may not render correctly.
- Portable server profiles use a user-selected passphrase and AES-256-GCM encryption. Windows DPAPI remains the at-rest protection for saved credentials on each computer. SSH private-key files are not included in portable bundles.
- SFTP actions include creating, deleting, renaming, uploading and downloading remote entries. Folder deletion is restricted to empty folders.

## Repository hygiene

If a large installer or local WinGet bundle was committed by mistake, remove it from Git tracking without deleting the local copy, then commit the removal:

```powershell
git rm --cached -r winget-download winget-manifest DewVPS-WinGet-Submission-Kit
git add .gitignore
git commit -m "Keep local release artifacts out of source control"
```

Run the `git rm --cached` command only for paths that are currently tracked and should remain local. The paths are ignored by `.gitignore` for future commits.
