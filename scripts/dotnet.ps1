# Pass any dotnet command through the project-local Windows SDK.
. "$PSScriptRoot/common.ps1"
$dotnet = Get-ProjectDotNet
Invoke-Checked $dotnet $args
