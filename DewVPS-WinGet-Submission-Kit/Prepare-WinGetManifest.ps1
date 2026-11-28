[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(?:[-+][0-9A-Za-z.-]+)?$')]
    [string]$Version,

    [Parameter(Mandatory = $true)]
    [string]$InstallerPath,

    [string]$License = 'Proprietary',
    [string]$OutputRoot = '.\winget-manifest',
    [string]$ManifestVersion = '1.28.0'
)

$ErrorActionPreference = 'Stop'
$packageId = 'DewwBit.DewVPSStudio'
$publisher = 'DewwBit'
$packageName = 'DewVPS Studio'
$repoUrl = 'https://github.com/Dark-Developer-c/VPS-Studio'
$installerName = 'DewwBit.DewVPSStudio-win-Setup.exe'
$releaseTag = "v$Version"
$installerUrl = "$repoUrl/releases/download/$releaseTag/$installerName"

$resolvedInstaller = Resolve-Path -LiteralPath $InstallerPath -ErrorAction Stop
$installerItem = Get-Item -LiteralPath $resolvedInstaller.Path
if ($installerItem.Name -ne $installerName) {
    throw "Expected installer '$installerName', but received '$($installerItem.Name)'."
}

$hash = (Get-FileHash -LiteralPath $resolvedInstaller.Path -Algorithm SHA256).Hash.ToUpperInvariant()
$manifestDir = Join-Path (Join-Path (Join-Path (Join-Path $OutputRoot 'd') $publisher) 'DewVPSStudio') $Version
New-Item -ItemType Directory -Path $manifestDir -Force | Out-Null

$versionManifest = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.$ManifestVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
DefaultLocale: en-US
ManifestType: version
ManifestVersion: $ManifestVersion
"@

$localeManifest = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.$ManifestVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
PackageLocale: en-US
Publisher: $publisher
PublisherUrl: https://github.com/Dark-Developer-c
PublisherSupportUrl: $repoUrl/issues
PackageName: $packageName
PackageUrl: $repoUrl
License: $License
ShortDescription: SSH and SFTP client with a remote code editor and terminal for Windows.
Description: DewVPS Studio is a Windows desktop application for managing VPS servers over SSH and SFTP, editing remote files, and using an integrated terminal.
Tags:
  - SSH
  - SFTP
  - VPS
  - Terminal
  - ServerManagement
  - CodeEditor
ManifestType: defaultLocale
ManifestVersion: $ManifestVersion
"@

$installerManifest = @"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.$ManifestVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
InstallerLocale: en-US
Platform:
  - Windows.Desktop
MinimumOSVersion: 10.0.19041.0
InstallModes:
  - interactive
  - silent
  - silentWithProgress
InstallerType: exe
Scope: user
InstallerSwitches:
  Silent: --silent
  SilentWithProgress: --verbose
UpgradeBehavior: install
Installers:
  - Architecture: x64
    InstallerUrl: $installerUrl
    InstallerSha256: $hash
ManifestType: installer
ManifestVersion: $ManifestVersion
"@

$files = @{
    "$packageId.yaml" = $versionManifest
    "$packageId.locale.en-US.yaml" = $localeManifest
    "$packageId.installer.yaml" = $installerManifest
}
foreach ($entry in $files.GetEnumerator()) {
    $path = Join-Path $manifestDir $entry.Key
    Set-Content -LiteralPath $path -Value $entry.Value -Encoding utf8
}

Write-Host ''
Write-Host 'WinGet manifest set generated:' -ForegroundColor Green
Write-Host (Resolve-Path $manifestDir).Path
Write-Host "Package:  $packageId"
Write-Host "Version:  $Version"
Write-Host "Installer: $($installerItem.FullName)"
Write-Host "SHA-256:  $hash"
Write-Host "URL:      $installerUrl"
Write-Host "Schema:   $ManifestVersion"
Write-Host 'Silent: --silent | SilentWithProgress: --verbose'
