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

Commit and push the source to the official repository. Then create and push a new semantic version tag. The current compatibility hotfix release is `v0.4.1`:

```powershell
git add .
git commit -m "Prepare DewVPS Studio 0.4.1 hotfix"
git push origin main
git tag v0.4.1
git push origin v0.4.1
```

The `Build and publish DewVPS Studio` GitHub Actions workflow builds the self-contained Windows x64 app, packages it with Velopack and publishes a GitHub Release. Future versions should use a new tag such as `v0.4.2` or `v0.5.0`; never reuse an existing release tag.

The `Validate DewVPS Studio` workflow runs restore/build validation on pushes and pull requests to `main`/`master`.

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

If these secrets are absent, releases still build but are explicitly unsigned. Do not create a self-signed certificate for public distribution: Windows does not trust it by default. Never send the PFX or password in chat, issues, commits, or pull requests.

## Open-source signing option

SignPath Foundation advertises free code signing for qualifying open-source projects. Its current eligibility terms require an OSI-approved open-source license, no proprietary components, active maintenance, an existing release, and public documentation. This repository does not currently declare a `LICENSE` file in the prepared source tree, so eligibility is not established. Decide the project's license before applying; do not add a license without making that deliberate project decision.

## SmartScreen expectations

A valid signature identifies the publisher and lets reputation accumulate across releases, but does not guarantee that the first download will be warning-free. Microsoft says SmartScreen reputation depends on both publisher reputation and file reputation; new signed releases can still receive an initial warning. Unsigned releases have to build reputation separately for each file hash.
