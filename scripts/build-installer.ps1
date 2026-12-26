[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [ValidateSet('true', 'false')]
    [string]$SelfContained = 'true',
    [switch]$SkipPackage
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$packageScript = Join-Path $PSScriptRoot 'package.ps1'
$installerScript = Join-Path $projectRoot 'installer\DisplayDock.iss'
$installerOutput = Join-Path $projectRoot 'release\installer'

if (-not $SkipPackage) {
    & $packageScript -Configuration $Configuration -Runtime $Runtime -SelfContained $SelfContained
}

$compiler = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
if ($null -eq $compiler) {
    $knownPaths = @(
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe'
    )
    $compilerPath = $knownPaths | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($null -eq $compilerPath) {
        Write-Warning 'Inno Setup compiler was not found. The .iss source and portable ZIP are ready.'
        return
    }
    $compiler = Get-Item -LiteralPath $compilerPath
}

New-Item -ItemType Directory -Force -Path $installerOutput | Out-Null
& $compiler.Source $installerScript "/O$installerOutput"
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}

Write-Host "Installer created in $installerOutput"
