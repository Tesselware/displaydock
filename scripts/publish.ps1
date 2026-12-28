[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [ValidateSet('true', 'false')]
    [string]$SelfContained = 'true'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $projectRoot 'src\DisplayDock.App\DisplayDock.App.csproj'
$publishDirectory = Join-Path $projectRoot "release\publish\$Runtime"

if (-not (Test-Path -LiteralPath $projectFile)) {
    throw "Project file was not found: $projectFile"
}

New-Item -ItemType Directory -Force -Path $publishDirectory | Out-Null

$arguments = @(
    'publish',
    $projectFile,
    '--configuration', $Configuration,
    '--runtime', $Runtime,
    '--self-contained', $SelfContained,
    '--output', $publishDirectory,
    '--nologo',
    '/p:Version=0.2.0',
    '/p:AssemblyVersion=0.2.0.0',
    '/p:FileVersion=0.2.0.0',
    '/p:InformationalVersion=0.2.0'
)

Write-Host "Publishing DisplayDock 0.2.0 for $Runtime to $publishDirectory"
& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$metadata = [ordered]@{
    product = 'DisplayDock'
    publisher = 'Tesselware Labs'
    version = '0.2.0'
    runtime = $Runtime
    configuration = $Configuration
    selfContained = [bool]::Parse($SelfContained)
    publishedAtUtc = [DateTime]::UtcNow.ToString('O')
}

$metadataPath = Join-Path $publishDirectory 'release-metadata.json'
$metadata | ConvertTo-Json | Set-Content -LiteralPath $metadataPath -Encoding utf8
Write-Host "Publish complete: $publishDirectory"

