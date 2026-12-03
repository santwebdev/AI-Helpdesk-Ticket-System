. "$PSScriptRoot/common.ps1"
Push-Location $ProjectRoot
try {
    $python = Get-ProjectPython
    $dotnet = Get-ProjectDotNet
    $prepare = @('scripts/prepare_data.py')
    if ((Test-Path 'data/raw/train.csv') -and (Test-Path 'data/raw/test.csv')) { $prepare += '--manual' }
    Invoke-Checked $python $prepare
    Invoke-Checked $dotnet @('restore', 'src/SmartHelpdesk.Trainer', '--locked-mode')
    Invoke-Checked $dotnet @('build', 'src/SmartHelpdesk.Trainer', '--no-restore')
    foreach ($command in @('smoke-train', 'smoke-predict', 'train', 'predict', 'evaluate')) {
        Invoke-Checked $dotnet @('run', '--project', 'src/SmartHelpdesk.Trainer', '--no-build', '--', $command, $ProjectRoot)
    }
    Write-Host 'Model and evaluation reports updated. Restart the API to load the model.'
} finally { Pop-Location }
