# Authenticode signing

DewVPS Studio is configured to sign public Velopack releases when a trusted Windows code-signing certificate is supplied. The repository does **not** contain a certificate or private key. A self-signed certificate is not a substitute for a publicly trusted publisher certificate and will not remove SmartScreen's unknown-publisher warning on other computers.

## GitHub Actions

Add these repository Actions secrets after obtaining a trusted PFX code-signing certificate:

- `WINDOWS_SIGNING_PFX_BASE64` — Base64-encoded PFX bytes.
- `WINDOWS_SIGNING_PFX_PASSWORD` — PFX password.

The release workflow is configured to fail closed if either secret is missing, then sign and verify the application and Velopack setup bundle before publishing.

## Local packaging

Set the following environment variables in the PowerShell process before running `package-win-x64.ps1`:

- `WINDOWS_SIGNING_CERTIFICATE_PATH` — full path to the PFX file.
- `WINDOWS_SIGNING_CERTIFICATE_PASSWORD` — PFX password.

The package script verifies the resulting application and setup signatures. Keep the PFX file and password out of Git, issue trackers and chat.
