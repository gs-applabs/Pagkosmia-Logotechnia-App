# One-pass full-source Windows build, test, installer, installation test and release packaging.
# Requires PowerShell 7, .NET 11 SDK, Python 3.12+, pinned dependencies and Inno Setup 6.
param([string]$InnoCompiler='C:\Program Files (x86)\Inno Setup 6\ISCC.exe',[switch]$VerifyMicrosoftWord)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
foreach($command in @('dotnet','python')){if(!(Get-Command $command -ErrorAction SilentlyContinue)){throw "Missing $command"}}
if(!(Test-Path -LiteralPath $InnoCompiler -PathType Leaf)){throw 'Inno Setup 6 compiler not found.'}
& python -c 'import PIL,pypdf; assert PIL.__version__=="11.3.0" and pypdf.__version__=="5.4.0"'
if($LASTEXITCODE -ne 0){throw 'Run python -m pip install -r Wpf/requirements-build.txt before build.'}
& python (Join-Path $PSScriptRoot 'tools/verify_source.py') $root
if($LASTEXITCODE -ne 0){throw 'Unified source verification failed.'}
& (Join-Path $PSScriptRoot 'build-installer.ps1') -InnoCompiler $InnoCompiler -VerifyMicrosoftWord:$VerifyMicrosoftWord
if(!(Test-Path -LiteralPath (Join-Path $root 'artifacts/release/release-manifest.json'))){throw 'Release manifest missing'}
Write-Host 'PASS one-pass build and installation smoke; outputs in artifacts/release.'
