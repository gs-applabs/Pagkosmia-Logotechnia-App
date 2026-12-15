param([string]$AppRoot)
$ErrorActionPreference='Stop'
if (!$AppRoot) {
 $AppRoot=Join-Path $env:LOCALAPPDATA 'Programs\PagkosmiaLogotechniaWpfPreview'
 if (!(Test-Path -LiteralPath (Join-Path $AppRoot 'PGK.Desktop.Wpf.exe'))) { $AppRoot=Read-Host 'Enter the R68 application folder (not Corpus)' }
}
$AppRoot=[IO.Path]::GetFullPath($AppRoot.Trim('"'))
if (!(Test-Path -LiteralPath (Join-Path $AppRoot 'PGK.Desktop.Wpf.exe') -PathType Leaf)) { throw 'Application not found.' }
if (Get-Process PGK.Desktop.Wpf -ErrorAction SilentlyContinue) { throw 'Close the application before updating.' }
$manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Raw | ConvertFrom-Json
$allowed=@('lupin/barnett.json','lupin/catalogue.json','wpf-index.json','wpf-inventory.json')
if ($manifest.schema -ne 'pgk-corpus-update-v2' -or $manifest.files.Count -ne 4 -or @($manifest.files.path | Select-Object -Unique).Count -ne 4) { throw 'Unexpected manifest.' }
$corpus=Join-Path $AppRoot 'Corpus'; $backup=Join-Path $AppRoot ('Corpus-before-R74-backup-'+[guid]::NewGuid().ToString('N'))
$changed=@(); $pending=@()
function Hash([string]$path) { (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() }
foreach($entry in $manifest.files) {
 if ($entry.path -cnotin $allowed) { throw 'Unexpected path' }
 $src=Join-Path (Join-Path $PSScriptRoot 'payload') $entry.path; $dst=Join-Path $corpus $entry.path
 if ((Hash $src) -ne $entry.newSha256) { throw "Corrupt update: $($entry.path)" }
 $current=Hash $dst
 if($current -eq $entry.newSha256){continue}
 if($current -notin @($entry.acceptedOldSha256)){throw "Not a supported R68/R70/R71/R72/R73 library: $($entry.path)"}
 $pending+=,$entry
}
if($pending.Count -eq 0){Write-Host 'Already updated to R74.';exit 0}
try {
 foreach($entry in $pending) {
  $src=Join-Path (Join-Path $PSScriptRoot 'payload') $entry.path; $dst=Join-Path $corpus $entry.path; $bak=Join-Path $backup $entry.path
  [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($bak)) | Out-Null
  $tmp=$dst+'.pgk-'+[guid]::NewGuid().ToString('N')+'.tmp'
  try { [IO.File]::Copy($src,$tmp); if((Hash $tmp) -ne $entry.newSha256){throw 'Staging hash mismatch'}; [IO.File]::Replace($tmp,$dst,$bak); $changed+=,$entry } finally { if([IO.File]::Exists($tmp)){[IO.File]::Delete($tmp)} }
 }
 foreach($entry in $manifest.files) { if((Hash (Join-Path $corpus $entry.path)) -ne $entry.newSha256){throw 'Final verification failed'} }
 Write-Host "R74 applied. Previous data backed up in $backup."
} catch {
 foreach($entry in $changed){$dst=Join-Path $corpus $entry.path;$bak=Join-Path $backup $entry.path; if([IO.File]::Exists($bak)){[IO.File]::Copy($bak,$dst,$true)}}
 throw
}
