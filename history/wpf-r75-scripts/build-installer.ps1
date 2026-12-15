# Produce a single full offline Inno Setup EXE only after fresh Windows QA.
param([string]$InnoCompiler='C:\Program Files (x86)\Inno Setup 6\ISCC.exe',[switch]$VerifyMicrosoftWord,[ValidateRange(60,7200)][int]$TestTimeoutSeconds=1800)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$artifactRoot=Join-Path $root 'artifacts'
$release=Join-Path $artifactRoot 'release'
$stage=Join-Path $artifactRoot 'release-staging'
foreach($p in @($release,$stage)){if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Recurse -Force}}
if(!(Test-Path -LiteralPath $InnoCompiler -PathType Leaf)){throw 'Inno Setup 6 required.'}
& (Join-Path $PSScriptRoot 'build-windows.ps1') -TestTimeoutSeconds $TestTimeoutSeconds
$stamp=Join-Path $artifactRoot 'windows-qa-pass.json'
if(!(Test-Path -LiteralPath $stamp)){throw 'No fresh Windows QA pass'}
$qa=Get-Content -LiteralPath $stamp -Raw | ConvertFrom-Json
$manifest=Get-Content -LiteralPath (Join-Path $root 'SOURCE-MANIFEST.json') -Raw | ConvertFrom-Json
if($qa.revision -ne $manifest.revision){throw 'QA revision differs from source'}
$publish=Join-Path $artifactRoot 'pgk-win-x64'
function Verify-Published([string]$folder){
 foreach($entry in $qa.files){
  $f=Join-Path $folder $entry.path
  if(!(Test-Path -LiteralPath $f -PathType Leaf)){throw "Missing file: $($entry.path)"}
  if((Get-Item -LiteralPath $f).Length -ne $entry.bytes -or (Get-FileHash -LiteralPath $f -Algorithm SHA256).Hash -ne $entry.sha256){throw "Payload integrity error: $($entry.path)"}
 }
}
Verify-Published $publish
if(@(Get-ChildItem -LiteralPath $publish -Recurse -File).Count -ne @($qa.files).Count){throw 'Unexpected files in publish folder'}
$wordResult='Not run (requires desktop Microsoft Word)'
if($VerifyMicrosoftWord){& (Join-Path $PSScriptRoot 'tools/verify_word_office.ps1') -ExportDir (Join-Path $artifactRoot 'export-smoke');$wordResult='Passed physical page parity and Word checks'}
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$buildName="PGK-0.8.0-WPF-$($manifest.revision)-Setup-x64"
$iss=Join-Path $PSScriptRoot 'installer.iss'
function Compile-Setup([string]$name,[string]$appId,[string]$displayName){
 & $InnoCompiler "/DPublishDir=$publish" "/DBuildName=$name" "/DAppIdentity=$appId" "/DDisplayName=$displayName" "/DRevision=$($manifest.revision)" "/O$stage" $iss | Out-Host
 if($LASTEXITCODE -ne 0){throw "Inno build failed: $name"}
 $exe=Join-Path $stage ($name+'.exe');if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw "Missing compiled setup: $exe"};return $exe
}
# Keep QA entirely isolated from any existing installed application and personal settings.
$production=Compile-Setup $buildName 'PGK.WPF.Preview' 'Pagkosmia Logotechnia WPF'
$qaExe=Compile-Setup 'PGK-InstallQA' 'PGK.WPF.InstallQA' 'PGK Install QA'
$testRoot=Join-Path $artifactRoot ('install-qa-'+[guid]::NewGuid().ToString('N'))
$log=Join-Path $artifactRoot 'qa-logs/install-smoke.log'
function Run-Checked([string]$exe,[string[]]$arguments,[string]$label){
 $p=Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
 try{
  if(!$p.WaitForExit($TestTimeoutSeconds*1000)){& taskkill.exe /PID $p.Id /T /F | Out-Null;throw "$label timed out"}
  if($p.ExitCode -ne 0){throw "$label failed: $($p.ExitCode)"}
 }finally{$p.Dispose()}
}
$installed=$false
try{
 Run-Checked $qaExe @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART',('/DIR="'+$testRoot+'"'),('/LOG="'+$log+'"')) 'Install smoke'
 $installed=$true
 Verify-Published $testRoot
 $app=Join-Path $testRoot 'PGK.Desktop.Wpf.exe'
 foreach($flag in @('--verify-corpus','--verify-state','--verify-reader')){Run-Checked $app @($flag) "Installed app $flag"}
 Run-Checked (Join-Path $testRoot 'unins000.exe') @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART') 'Uninstall smoke'
 $installed=$false
 if(Test-Path -LiteralPath $app){throw 'Uninstall left application executable'}
 Verify-Published $publish
 $sha=(Get-FileHash -LiteralPath $production -Algorithm SHA256).Hash.ToLowerInvariant()
 $report=@{revision=$manifest.revision;installer=(Split-Path $production -Leaf);sha256=$sha;bytes=(Get-Item -LiteralPath $production).Length;windowsQa='Fresh full corpus and export smoke';installQa='Full published payload install, hashes, reader/state/corpus, uninstall';wordQa=$wordResult;limitations='No multi-DPI visual certification or final literary certification; unsigned preview';completedUtc=[DateTime]::UtcNow.ToString('o')}
 Remove-Item -LiteralPath $qaExe -Force
 $report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $stage 'release-manifest.json') -Encoding utf8
 Move-Item -LiteralPath $stage -Destination $release
 Write-Host 'PASS full installer QA. Release files in artifacts/release.'
}finally{
 if($installed -and (Test-Path -LiteralPath (Join-Path $testRoot 'unins000.exe'))){try{Run-Checked (Join-Path $testRoot 'unins000.exe') @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART') 'QA cleanup'}catch{Write-Warning $_}}
 # Never delete a user folder: only the unique QA directory under artifacts.
 if(Test-Path -LiteralPath $testRoot){Remove-Item -LiteralPath $testRoot -Recurse -Force}
}
