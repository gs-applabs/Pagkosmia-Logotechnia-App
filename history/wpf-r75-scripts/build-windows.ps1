param([ValidateRange(30,7200)][int]$TestTimeoutSeconds=1200)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$project=Join-Path $PSScriptRoot 'PGK.Desktop.Wpf\PGK.Desktop.Wpf.csproj'
$artifactRoot=Join-Path $root 'artifacts'
$out=Join-Path $artifactRoot 'pgk-win-x64'
$exportDir=Join-Path $artifactRoot 'export-smoke'
$logDir=Join-Path $artifactRoot 'qa-logs'
$stamp=Join-Path $artifactRoot 'windows-qa-pass.json'
New-Item -ItemType Directory -Path $artifactRoot -Force | Out-Null
# Never allow stale output from an earlier successful build to be published as current.
Remove-Item -LiteralPath $stamp -Force -ErrorAction SilentlyContinue
foreach($path in @($out,$exportDir,$logDir)){
 if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path -Recurse -Force}
 New-Item -ItemType Directory -Path $path -Force | Out-Null
}
if (!(Test-Path (Join-Path $root 'Source\site\wpf-index.json'))) { throw 'Missing prepared unified corpus.' }
function Check-Python([string]$script,[string[]]$arguments=@()){
 & python (Join-Path $PSScriptRoot "tools\$script") @arguments
 if($LASTEXITCODE -ne 0){throw "$script failed"}
}
function Check-App([string]$name,[string[]]$arguments){
 $stdout=Join-Path $logDir "$name.stdout.txt";$stderr=Join-Path $logDir "$name.stderr.txt"
 $watch=[Diagnostics.Stopwatch]::StartNew()
 $p=Start-Process (Join-Path $out 'PGK.Desktop.Wpf.exe') -ArgumentList $arguments -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
 try{
  if(!$p.WaitForExit($TestTimeoutSeconds*1000)){Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue;throw "$name timed out"}
  $p.WaitForExit();if($p.ExitCode -ne 0){Get-Content $stderr -ErrorAction SilentlyContinue;throw "$name failed: $($p.ExitCode)"}
  return @{name=$name;elapsedMs=$watch.ElapsedMilliseconds;exitCode=$p.ExitCode}
 }finally{$p.Dispose()}
}
Check-Python 'test_upgrade.py'
Check-Python 'prepare_corpus.py' @((Join-Path $root 'Source/site'))
Check-Python 'test_static.py' @($root)
Check-Python 'audit_editions.py' @($root,(Join-Path $logDir 'edition-audit.json'))
$sdk=(& dotnet --version);if($LASTEXITCODE -ne 0 -or $sdk -notmatch '^11\.'){throw '.NET 11 SDK required'}
& dotnet build $project -c Release -warnaserror
if($LASTEXITCODE -ne 0){throw 'Build failed'}
& dotnet publish $project -c Release -r win-x64 --self-contained true -warnaserror -o $out
if($LASTEXITCODE -ne 0){throw 'Publish failed'}
$checks=@()
$checks+=Check-App 'corpus' @('--verify-corpus')
$checks+=Check-App 'exports' @('--verify-exports',('"'+$exportDir+'"'))
Check-Python 'verify_exports.py' @($exportDir)
Check-Python 'verify_pdf.py' @($exportDir)
$checks+=Check-App 'state' @('--verify-state')
$checks+=Check-App 'reader' @('--verify-reader')
$checks+=Check-App 'performance' @('--verify-performance',('"'+$logDir+'"'))
if(!(Test-Path (Join-Path $logDir 'reader-performance.json'))){throw 'Missing measured reader performance report'}
# Inventory all published files, including native runtime and offline corpus.
$files=@(Get-ChildItem -LiteralPath $out -Recurse -File | Sort-Object FullName | ForEach-Object {
 @{path=[IO.Path]::GetRelativePath($out,$_.FullName).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant();bytes=$_.Length}
})
@{revision=(Get-Content -LiteralPath (Join-Path $root 'SOURCE-MANIFEST.json') -Raw | ConvertFrom-Json).revision;sdk=$sdk;completedUtc=[DateTime]::UtcNow.ToString('o');checks=$checks;files=$files;scope='Windows automated smoke only; not Office, DPI or distribution certification'} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $stamp -Encoding utf8
Write-Host 'PASS automated Windows smoke. Office, DPI and visual acceptance remain separate.'
