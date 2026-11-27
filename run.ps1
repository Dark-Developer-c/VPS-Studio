$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src\VPSStudio\VPSStudio.csproj'
dotnet restore $project
dotnet run --project $project
