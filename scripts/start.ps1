. "$PSScriptRoot/common.ps1"
Push-Location $ProjectRoot
$api = $null
$ui = $null
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
try {
    Assert-Node
    $dotnet = Get-ProjectDotNet
    foreach ($relative in @('artifacts/models/model.zip', 'artifacts/models/metadata.json', 'src/smart-helpdesk-ui/node_modules/@angular/cli/bin/ng.js')) {
        if (-not (Test-Path (Join-Path $ProjectRoot $relative))) { throw 'Setup is incomplete. Run .\scripts\setup.ps1 first.' }
    }
    foreach ($port in @(5080, 4200)) {
        $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $port)
        try { $listener.Start() } catch { throw "Port $port is already in use. Stop the existing service and retry." }
        finally { $listener.Stop() }
    }
    Invoke-Checked $dotnet @('build', 'src/SmartHelpdesk.Api', '--no-restore')
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $dll = Join-Path $ProjectRoot 'src/SmartHelpdesk.Api/bin/Debug/net10.0/SmartHelpdesk.Api.dll'
    $api = Start-Process -FilePath $dotnet -ArgumentList @(('"' + $dll + '"'), '--urls', 'http://127.0.0.1:5080') -WorkingDirectory $ProjectRoot -NoNewWindow -PassThru
    $node = (Get-Command node.exe).Source
    $ui = Start-Process -FilePath $node -ArgumentList @('node_modules/@angular/cli/bin/ng.js', 'serve', '--host', '127.0.0.1', '--port', '4200', '--proxy-config', 'proxy.json') -WorkingDirectory $UiRoot -NoNewWindow -PassThru
    Write-Host 'Open http://127.0.0.1:4200 (API: http://127.0.0.1:5080). Press Ctrl+C to stop both services.'
    while (-not $api.HasExited -and -not $ui.HasExited) {
        $null = $api.WaitForExit(500)
        $api.Refresh()
        $ui.Refresh()
    }
    throw 'A service exited. Review the startup output above.'
} finally {
    foreach ($service in @($api, $ui)) {
        if ($null -ne $service -and -not $service.HasExited) { & taskkill.exe /PID $service.Id /T /F | Out-Null }
    }
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    Pop-Location
}
