[CmdletBinding()]
param(
    [ValidateSet("win-x64", "linux-x64")]
    [string]$Runtime = "win-x64",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",
    [switch]$SkipTests,
    [switch]$Package
)

$ErrorActionPreference = "Stop"
$Root = $PSScriptRoot
$Solution = Join-Path $Root "upstream/ModsOfMistriaInstaller.sln"
$NugetConfig = Join-Path $Root "NuGet.Config"
$GuiProject = Join-Path $Root "upstream/ModsOfMistriaGUI/ModsOfMistriaGUI.csproj"
$CliProject = Join-Path $Root "upstream/ModsOfMistriaCommandLine/ModsOfMistriaCommandLine.csproj"
$Output = Join-Path $Root "dist/$Runtime"
$DotnetCommand = "dotnet"
$ProfileDotnet = Join-Path $HOME ".dotnet/dotnet.exe"
if (Test-Path $ProfileDotnet) {
    $DotnetCommand = $ProfileDotnet
}

function Invoke-Dotnet {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arguments)
    & $script:DotnetCommand @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet exited with code $LASTEXITCODE"
    }
}

if (-not $SkipTests) {
    Write-Host "Running MOMI - GML Edition tests on $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)..."
    Invoke-Dotnet -Arguments @("restore", $Solution, "--configfile", $NugetConfig)
    Invoke-Dotnet -Arguments @("test", $Solution, "-c", $Configuration, "--no-restore")
}

if (Test-Path $Output) {
    Remove-Item $Output -Recurse -Force
}
New-Item $Output -ItemType Directory -Force | Out-Null

Write-Host "Publishing GUI for $Runtime..."
Invoke-Dotnet -Arguments @("restore", $GuiProject, "-r", $Runtime, "--configfile", $NugetConfig)
Invoke-Dotnet -Arguments @(
    "publish", $GuiProject, "-c", $Configuration, "-r", $Runtime,
    "--self-contained", "false", "--no-restore", "-o", (Join-Path $Output "gui")
)

Write-Host "Publishing CLI for $Runtime..."
Invoke-Dotnet -Arguments @("restore", $CliProject, "-r", $Runtime, "--configfile", $NugetConfig)
Invoke-Dotnet -Arguments @(
    "publish", $CliProject, "-c", $Configuration, "-r", $Runtime,
    "--self-contained", "false", "--no-restore", "-o", (Join-Path $Output "cli")
)

if ($Package) {
    $ReleaseDirectory = Join-Path $Root "release"
    $Version = (& $DotnetCommand msbuild $GuiProject -nologo -verbosity:quiet -getProperty:Version).Trim()
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to read the release version from $GuiProject"
    }
    New-Item $ReleaseDirectory -ItemType Directory -Force | Out-Null
    if ($Runtime -eq "win-x64") {
        $Source = Join-Path $Output "gui/MOMI-GML-Edition.exe"
        $Asset = Join-Path $ReleaseDirectory "MOMI-GML-Edition-$Version-$Runtime.exe"
    } else {
        $Source = Join-Path $Output "gui/MOMI-GML-Edition-linux"
        $Asset = Join-Path $ReleaseDirectory "MOMI-GML-Edition-$Version-$Runtime"
    }
    Copy-Item -LiteralPath $Source -Destination $Asset -Force
    Write-Host "Created $Asset"
}

Write-Host "Build complete: $Output"
