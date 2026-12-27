#Requires -Version 5.1
<#
Download the Microsoft Edge WebView2 Evergreen standalone installer (x64, about 280 MB)
and accept it only with a valid Microsoft Authenticode signature. Evergreen bytes change
with every Microsoft release, so the signature is the pin, not a hash.
#>
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
function Test-Signed([string]$path) {
    $signature = Get-AuthenticodeSignature -LiteralPath $path
    return $signature.Status -eq 'Valid' -and $signature.SignerCertificate.Subject.StartsWith('CN=Microsoft Corporation,')
}
if ((Test-Path -LiteralPath $Destination -PathType Leaf) -and (Test-Signed $Destination)) { return }
New-Item -ItemType Directory -Force -Path (Split-Path -Parent ([IO.Path]::GetFullPath($Destination))) | Out-Null
$temporary = "$Destination.download.exe"
try {
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    Invoke-WebRequest -UseBasicParsing -Uri 'https://go.microsoft.com/fwlink/?linkid=2124701' -OutFile $temporary
    if (!(Test-Signed $temporary)) { throw 'Downloaded WebView2 installer has no valid Microsoft signature.' }
    Move-Item -LiteralPath $temporary -Destination $Destination -Force
} finally {
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
}
