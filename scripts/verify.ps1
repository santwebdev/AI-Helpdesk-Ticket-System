. "$PSScriptRoot/common.ps1"
Push-Location $ProjectRoot
try {
    $dotnet = Get-ProjectDotNet
    Invoke-Checked $dotnet @('restore', 'SmartHelpdesk.sln', '--locked-mode')
    Invoke-Checked $dotnet @('tool', 'restore')
    Invoke-Checked $dotnet @('build', 'SmartHelpdesk.sln', '--no-restore')
    Invoke-Checked $dotnet @('tool', 'run', 'dotnet-ef', 'migrations', 'has-pending-model-changes', '--project', 'src/SmartHelpdesk.Api', '--no-build')
    Invoke-Checked $dotnet @('test', 'SmartHelpdesk.sln', '--no-build', '--no-restore', '--logger', 'trx;LogFileName=windows-backend.trx', '--results-directory', (Join-Path $ProjectRoot 'artifacts/verification'))
    Push-Location $UiRoot
    try { Invoke-Checked 'npm.cmd' @('run', 'build') } finally { Pop-Location }
    Write-Host 'Checks passed. For browser checks, keep start.ps1 running, then run npm.cmd run e2e in src/smart-helpdesk-ui (Google Chrome required).'
} finally { Pop-Location }
