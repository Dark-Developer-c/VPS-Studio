param(
    [string]$GitHubRepositoryUrl = 'https://github.com/Dark-Developer-c/VPS-Studio',
    [switch]$RequireSigning
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$project = Join-Path $root 'src\VPSStudio\VPSStudio.csproj'
$publish = Join-Path $root 'publish\win-x64'
$releases = Join-Path $root 'Releases'
$icon = Join-Path $root 'src\VPSStudio\Assets\DewVPS.ico'
$configPath = Join-Path $root 'src\VPSStudio\UpdateSource.json'
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$versionNode = $projectXml.Project.PropertyGroup.Version
if ([string]::IsNullOrWhiteSpace($versionNode)) {
    throw 'The Version property was not found in VPSStudio.csproj.'
}
$version = $versionNode.Trim()
$velopackVersion = '1.2.161'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET 10 SDK is required. Install it from https://dotnet.microsoft.com/download/dotnet/10.0'
}

if ($GitHubRepositoryUrl -notmatch '^https://github\.com/[^/]+/[^/]+/?$') {
    throw 'Use the official public GitHub URL, for example https://github.com/Dark-Developer-c/VPS-Studio'
}

$settings = @{
    GitHubRepositoryUrl = $GitHubRepositoryUrl.TrimEnd('/')
    IncludePrereleases = $false
    CheckOnStartup = $true
    CheckTimeoutSeconds = 12
}
$settings | ConvertTo-Json | Set-Content -Path $configPath -Encoding utf8

$toolList = dotnet tool list --global | Out-String
if ($toolList -match '(?m)^vpk\s') {
    dotnet tool update --global vpk --version $velopackVersion
} else {
    dotnet tool install --global vpk --version $velopackVersion
}
if ($LASTEXITCODE -ne 0) { throw 'Could not install the Velopack CLI.' }

$globalToolsPath = Join-Path $env:USERPROFILE '.dotnet\tools'
if ((Test-Path -LiteralPath $globalToolsPath) -and ($env:PATH -notlike "*$globalToolsPath*")) {
    $env:PATH = "$globalToolsPath;$env:PATH"
}

if (Test-Path $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
if (Test-Path $releases) { Remove-Item -LiteralPath $releases -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publish, $releases | Out-Null

dotnet restore (Join-Path $root 'VPSStudio.sln')
if ($LASTEXITCODE -ne 0) { throw 'NuGet restore failed.' }

dotnet publish $project -c Release -r win-x64 --self-contained true -p:Version=$version -o $publish
if ($LASTEXITCODE -ne 0) { throw 'Windows publish failed.' }

$packArgs = @(
    'pack', '--packId', 'DewwBit.DewVPSStudio', '--packVersion', $version,
    '--runtime', 'win-x64', '--packDir', $publish, '--mainExe', 'DewVPSStudio.exe',
    '--packTitle', 'DewVPS Studio', '--icon', $icon, '--outputDir', $releases
)

$signingCertificatePath = $env:WINDOWS_SIGNING_CERTIFICATE_PATH
$signingCertificatePassword = $env:WINDOWS_SIGNING_CERTIFICATE_PASSWORD
if (-not $signingCertificatePath -and $RequireSigning) {
    throw 'A trusted Authenticode certificate is required. Set WINDOWS_SIGNING_CERTIFICATE_PATH and WINDOWS_SIGNING_CERTIFICATE_PASSWORD, or omit -RequireSigning for a local unsigned preview.'
}
if ($signingCertificatePath) {
    if (-not (Test-Path -LiteralPath $signingCertificatePath)) {
        throw 'WINDOWS_SIGNING_CERTIFICATE_PATH does not point to an existing PFX file.'
    }
    if ([string]::IsNullOrWhiteSpace($signingCertificatePassword)) {
        throw 'Set WINDOWS_SIGNING_CERTIFICATE_PASSWORD before creating a signed package.'
    }

    $sdkBin = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $signTool = Get-ChildItem -Path $sdkBin -Filter 'signtool.exe' -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\x64\\signtool\.exe$' } |
        Sort-Object FullName -Descending |
        Select-Object -First 1
    if (-not $signTool) { throw 'Windows SDK signtool.exe was not found. Install the Windows 10/11 SDK or build unsigned.' }
    $env:PATH = "$(Split-Path $signTool.FullName);$env:PATH"

    $absoluteCertificatePath = (Resolve-Path -LiteralPath $signingCertificatePath).Path
    $signParams = "/fd SHA256 /f `"$absoluteCertificatePath`" /p `"$signingCertificatePassword`" /tr http://timestamp.digicert.com /td SHA256"
    $packArgs += @('--signParams', $signParams)
    Write-Host 'Code signing is enabled for this package.' -ForegroundColor Cyan
} else {
    Write-Warning 'No code-signing certificate configured. The installer will be unsigned.'
}

& vpk @packArgs
if ($LASTEXITCODE -ne 0) { throw 'Velopack packaging failed.' }

if ($signingCertificatePath) {
    $setup = Get-ChildItem -LiteralPath $releases -Filter '*Setup.exe' -File | Select-Object -First 1
    if (-not $setup) { throw 'Velopack did not create a Setup.exe.' }
    $signature = Get-AuthenticodeSignature -LiteralPath $setup.FullName
    if ($signature.Status -ne 'Valid') {
        throw "The installer signature is not valid: $($signature.Status) $($signature.StatusMessage)"
    }
    $appExe = Join-Path $publish 'DewVPSStudio.exe'
    $appSignature = Get-AuthenticodeSignature -LiteralPath $appExe
    if ($appSignature.Status -ne 'Valid') {
        throw "The application signature is not valid: $($appSignature.Status) $($appSignature.StatusMessage)"
    }
    Write-Host "Verified signed installer and application: $($signature.SignerCertificate.Subject)" -ForegroundColor Green
}

Write-Host "Installer and update packages created in: $releases" -ForegroundColor Green
Write-Host 'Look for Setup.exe in the Releases folder.' -ForegroundColor Green
