# Shared by the Windows entry points. Compatible with Windows PowerShell 5.1 and PowerShell 7.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'This project setup supports Windows only.' }
if (-not [Environment]::Is64BitProcess -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') {
    throw 'Use a 64-bit PowerShell terminal on Windows x64.'
}
$ProjectRoot = Split-Path $PSScriptRoot -Parent
$UiRoot = Join-Path $ProjectRoot 'src/smart-helpdesk-ui'
$env:DOTNET_CLI_HOME = Join-Path $ProjectRoot '.tools/home'
$env:NUGET_PACKAGES = Join-Path $ProjectRoot '.tools/nuget'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:NG_CLI_ANALYTICS = 'false'
function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments = @())
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed with exit code $LASTEXITCODE." }
}
function Get-ProjectDotNet {
    $local = Join-Path $ProjectRoot '.tools/dotnet/dotnet.exe'
    if (Test-Path $local) {
        $env:DOTNET_ROOT = Split-Path $local -Parent
        return $local
    }
    $installed = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if ($null -eq $installed) { throw 'Run .\scripts\install-dotnet.ps1 first.' }
    return $installed.Source
}
function Get-ProjectPython {
    # Avoid depending on the optional Windows Python launcher or Store aliases.
    foreach ($name in @('python.exe', 'python3.exe')) {
        $candidate = Get-Command $name -ErrorAction SilentlyContinue
        if ($null -ne $candidate) {
            & $candidate.Source -c 'import sys; sys.exit(0 if sys.version_info >= (3, 9) else 1)' 2>$null
            if ($LASTEXITCODE -eq 0) { return $candidate.Source }
        }
    }
    throw 'Install Python 3.12 x64 with Add python.exe to PATH selected, then reopen PowerShell.'
}
function Assert-Node {
    Invoke-Checked 'node.exe' @('-e', "const [m,n]=process.versions.node.split('.').map(Number);if(process.arch!=='x64'||!((m===20&&n>=19)||(m===22&&n>=12)||m===24)){console.error('Use Node 24 x64 (or compatible Node 20.19+/22.12+)');process.exit(1)}")
    if ($null -eq (Get-Command npm.cmd -ErrorAction SilentlyContinue)) { throw 'npm.cmd was not found. Reinstall Node.js and reopen PowerShell.' }
}
