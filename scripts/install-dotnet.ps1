. "$PSScriptRoot/common.ps1"
$version = (Get-Content (Join-Path $ProjectRoot 'global.json') -Raw | ConvertFrom-Json).sdk.version
$installDir = Join-Path $ProjectRoot '.tools/dotnet'
$exe = Join-Path $installDir 'dotnet.exe'
if ((Test-Path $exe) -and ((& $exe --version) -eq $version)) {
    Write-Host "Local Windows SDK $version is already installed."
    return
}
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$metadata = Invoke-RestMethod 'https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json'
$download = $null
foreach ($release in $metadata.releases) {
    foreach ($sdk in $release.sdks) {
        if ($sdk.version -eq $version) {
            $download = $sdk.files | Where-Object { $_.rid -eq 'win-x64' -and $_.url.EndsWith('.zip') } | Select-Object -First 1
        }
    }
}
if ($null -eq $download) { throw "Pinned Windows SDK $version was not found in Microsoft release metadata." }
New-Item -ItemType Directory -Force -Path (Join-Path $ProjectRoot '.tools') | Out-Null
$archive = Join-Path $ProjectRoot '.tools/sdk-win-x64.zip'
try {
    Invoke-WebRequest -UseBasicParsing -Uri $download.url -OutFile $archive
    if ((Get-FileHash $archive -Algorithm SHA512).Hash -ne $download.hash) { throw 'Microsoft SDK SHA512 checksum mismatch.' }
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    Expand-Archive -LiteralPath $archive -DestinationPath $installDir -Force
} finally {
    Remove-Item -LiteralPath $archive -Force -ErrorAction SilentlyContinue
}
$env:DOTNET_ROOT = $installDir
Invoke-Checked $exe @('--info')
Write-Host 'Windows SDK installed locally. Global SDK installations were not changed.'
