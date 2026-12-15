param(
 [Parameter(Mandatory=$true)][string]$Source,
 [Parameter(Mandatory=$true)][string]$Stage,
 [Parameter(Mandatory=$true)][string]$ExpectedHash,
 [Parameter(Mandatory=$true)][int]$Count
)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetDirectoryName($Stage)
$zip=[IO.Path]::Combine($root,'PGK-payload.zip')
try {
 if($Count -lt 1 -or $Count -gt 100){throw 'Invalid part count'}
 if([IO.Directory]::Exists($Stage)){[IO.Directory]::Delete($Stage,$true)}
 $output=[IO.File]::Open($zip,[IO.FileMode]::Create,[IO.FileAccess]::Write)
 try {foreach($i in 1..$Count){
  $p=[IO.Path]::Combine($Source,('PGK-R75-Portable.part{0:00}' -f $i))
  if(![IO.File]::Exists($p)){throw "Missing payload: $p"}
  $inputStream=[IO.File]::OpenRead($p)
  try{$inputStream.CopyTo($output)}finally{$inputStream.Dispose()}
 }}finally{$output.Dispose()}
 $sha=[Security.Cryptography.SHA256]::Create()
 $inputStream=[IO.File]::OpenRead($zip)
 try{$actual=[BitConverter]::ToString($sha.ComputeHash($inputStream)).Replace('-','')}finally{$inputStream.Dispose();$sha.Dispose()}
 if(![String]::Equals($actual,$ExpectedHash,[StringComparison]::OrdinalIgnoreCase)){throw 'Payload SHA256 mismatch'}
 [void][Reflection.Assembly]::Load('System.IO.Compression.FileSystem, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089')
 [IO.Compression.ZipFile]::ExtractToDirectory($zip,$Stage)
 if(![IO.File]::Exists([IO.Path]::Combine($Stage,'PGK.Desktop.Wpf.exe')) -or ![IO.File]::Exists([IO.Path]::Combine($Stage,'Corpus','wpf-index.json'))){throw 'Invalid payload'}
 exit 0
} catch {
 [IO.File]::WriteAllText([IO.Path]::Combine($root,'pgk-install-error.txt'),$_.Exception.ToString())
 exit 1
} finally {
 if([IO.File]::Exists($zip)){[IO.File]::Delete($zip)}
}
