[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [ValidateSet('true', 'false')]
    [string]$SelfContained = 'true',
    [switch]$SkipPublish
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$publishScript = Join-Path $PSScriptRoot 'publish.ps1'
$publishDirectory = Join-Path $projectRoot "release\publish\$Runtime"
$packageDirectory = Join-Path $projectRoot "release\DisplayDock-0.2.0-$Runtime"
$zipPath = Join-Path $projectRoot "release\Tesselware-DisplayDock-0.2.0-$Runtime.zip"

if (-not $SkipPublish) {
    & $publishScript -Configuration $Configuration -Runtime $Runtime -SelfContained $SelfContained
}

if (-not (Test-Path -LiteralPath $publishDirectory)) {
    throw "Publish output was not found: $publishDirectory"
}

if (Test-Path -LiteralPath $packageDirectory) {
    Remove-Item -LiteralPath $packageDirectory -Recurse -Force
}

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}

New-Item -ItemType Directory -Force -Path $packageDirectory | Out-Null
Copy-Item -Path (Join-Path $publishDirectory '*') -Destination $packageDirectory -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $packageDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination $packageDirectory -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'PRIVACY.md') -Destination $packageDirectory -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $packageDirectory,
    $zipPath,
    [System.IO.Compression.CompressionLevel]::Fastest,
    $false)
Write-Host "Portable package created: $zipPath"

