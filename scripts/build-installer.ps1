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
$bootstrapperProject = Join-Path $projectRoot 'src\DisplayDock.Installer\DisplayDock.Installer.csproj'
$zipPath = Join-Path $projectRoot "release\Tesselware-DisplayDock-0.2.0-$Runtime.zip"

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
        Write-Warning 'Inno Setup compiler was not found. Building the reproducible .NET bootstrapper instead.'
        if (-not (Test-Path -LiteralPath $bootstrapperProject)) {
            throw "Installer bootstrapper project was not found: $bootstrapperProject"
        }
        if (-not (Test-Path -LiteralPath $zipPath)) {
            throw "Portable payload was not found: $zipPath"
        }

        $bootstrapperOutput = Join-Path $projectRoot 'release\installer-build'
        if (Test-Path -LiteralPath $bootstrapperOutput) {
            Remove-Item -LiteralPath $bootstrapperOutput -Recurse -Force
        }

        New-Item -ItemType Directory -Force -Path $installerOutput | Out-Null
        & dotnet publish $bootstrapperProject `
            --configuration $Configuration `
            --runtime $Runtime `
            --self-contained true `
            --output $bootstrapperOutput `
            --nologo `
            "/p:PublishSingleFile=true" `
            "/p:IncludeNativeLibrariesForSelfExtract=true" `
            "/p:PayloadPath=$zipPath"
        if ($LASTEXITCODE -ne 0) {
            throw "Installer bootstrapper publish failed with exit code $LASTEXITCODE"
        }

        $bootstrapperExe = Join-Path $bootstrapperOutput 'DisplayDockInstaller.exe'
        $customInstaller = Join-Path $installerOutput 'Tesselware-DisplayDock-0.2.0-Setup.exe'
        Copy-Item -LiteralPath $bootstrapperExe -Destination $customInstaller -Force
        Write-Host "Bootstrapper installer created: $customInstaller"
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
