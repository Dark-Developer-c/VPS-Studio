param(
    [string]$GitHubRepositoryUrl = 'https://github.com/Dark-Developer-c/VPS-Studio'
)

# Backward-compatible entry point: publishing now creates the actual installer/update bundle.
& (Join-Path $PSScriptRoot 'package-win-x64.ps1') -GitHubRepositoryUrl $GitHubRepositoryUrl
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
