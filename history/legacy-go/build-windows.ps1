$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..\Source')
python pack_site.py
if ($LASTEXITCODE -ne 0) { throw 'Offline packaging failed' }
$env:GOOS = 'windows'
$env:GOARCH = 'amd64'
$env:CGO_ENABLED = '0'
go build -trimpath -ldflags='-s -w -H windowsgui' -o '..\Pagkosmia_Logotechnia_0.8.0_Working_Windows_x64.exe' .
if ($LASTEXITCODE -ne 0) { throw 'Go compilation failed' }
Write-Host 'Windows x64 executable compiled.'
