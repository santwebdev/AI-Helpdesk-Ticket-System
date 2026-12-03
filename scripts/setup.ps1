. "$PSScriptRoot/common.ps1"
Push-Location $ProjectRoot
try {
    Assert-Node
    $python = Get-ProjectPython
    Invoke-Checked $python @('--version')
    & "$PSScriptRoot/install-dotnet.ps1"
    $dotnet = Get-ProjectDotNet
    # Recreate generated build output, including output copied from another OS.
    foreach ($base in @('src', 'tests')) {
        Get-ChildItem (Join-Path $ProjectRoot $base) -Directory | Where-Object { $_.Name -ne 'smart-helpdesk-ui' } | ForEach-Object {
            foreach ($name in @('bin', 'obj')) {
                $generated = Join-Path $_.FullName $name
                if (Test-Path $generated) { Remove-Item -LiteralPath $generated -Recurse -Force }
            }
        }
    }
    Invoke-Checked $dotnet @('restore', 'SmartHelpdesk.sln', '--locked-mode')
    Invoke-Checked $dotnet @('tool', 'restore')
    Push-Location $UiRoot
    try { Invoke-Checked 'npm.cmd' @('ci', '--no-fund', '--cache', (Join-Path $ProjectRoot '.tools/npm')) }
    finally { Pop-Location }
    & "$PSScriptRoot/train.ps1"
    Invoke-Checked $dotnet @('build', 'SmartHelpdesk.sln', '--no-restore')
    Invoke-Checked $dotnet @('tool', 'run', 'dotnet-ef', 'database', 'update', '--project', 'src/SmartHelpdesk.Api', '--no-build')
    Invoke-Checked $dotnet @('test', 'SmartHelpdesk.sln', '--no-build', '--no-restore')
    Push-Location $UiRoot
    try { Invoke-Checked 'npm.cmd' @('run', 'build') } finally { Pop-Location }
    Write-Host 'Windows setup completed. Run .\scripts\start.ps1'
} finally { Pop-Location }
