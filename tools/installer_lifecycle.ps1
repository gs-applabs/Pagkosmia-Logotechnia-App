#Requires -Version 5.1
<#
Disposable-VM installer lifecycle for the QA identity only: install, run, upgrade, repair,
downgrade (rollback to the previous setup), uninstall and profile preservation.
Run it inside Windows Sandbox or a CI VM, never on a machine with a real installation.
  -Older / -Newer : two PGK-CI-Setup.exe builds (ISCC /DFixture) with different CorpusRevision
  -Payload        : the publish folder both were built from
#>
param(
    [Parameter(Mandatory)][string]$Older,
    [Parameter(Mandatory)][string]$Newer,
    [Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][string]$Result,
    [switch]$DisposableVm
)
$ErrorActionPreference = 'Stop'
if (!$DisposableVm) { throw 'Refusing to run: pass -DisposableVm only inside a disposable VM.' }
$target = Join-Path $env:LOCALAPPDATA 'Programs\PGK-InstallQA'
$app = Join-Path $target 'PGK.Desktop.Wpf.exe'
$profileDir = Join-Path $env:LOCALAPPDATA 'PagkosmiaLogotechnia-1.5-preview'
$steps = New-Object System.Collections.Generic.List[string]

function Step([string]$text) { $steps.Add("PASS $text"); $steps | Set-Content -LiteralPath $Result -Encoding UTF8 }
function Run([string]$exe, [string[]]$arguments, [string]$label) {
    $p = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $null = $p.Handle
    if (!$p.WaitForExit(600000)) { $p.Kill(); throw "$label timed out" }
    if ($p.ExitCode -ne 0) { throw "$label exit $($p.ExitCode)" }
}
function Setup([string]$exe, [string]$label) {
    Run $exe @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') $label
}
function Check-Payload([string]$label) {
    $root = (Resolve-Path -LiteralPath $Payload).Path.TrimEnd('\')
    $count = 0
    foreach ($file in Get-ChildItem -LiteralPath $root -Recurse -File -Force) {
        $copy = Join-Path $target $file.FullName.Substring($root.Length + 1)
        if (!(Test-Path -LiteralPath $copy -PathType Leaf)) { throw "$label missing $copy" }
        if ((Get-FileHash -LiteralPath $copy).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) { throw "$label differs $copy" }
        $count++
    }
    Step "$label payload matches ($count files)"
}
function Check-Profile([hashtable]$expected, [string]$label) {
    foreach ($name in $expected.Keys) {
        if ((Get-FileHash -LiteralPath (Join-Path $profileDir $name)).Hash -ne $expected[$name]) { throw "$label changed profile file $name" }
    }
    Step "$label kept the reading profile"
}
function Check-Version([string]$setup, [string]$label) {
    $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PGK.WPF.InstallQA_is1'
    $version = (Get-ItemProperty -LiteralPath $key).DisplayVersion
    Step "$label registered version: $version"
    return $version
}

try {
    if (Test-Path -LiteralPath $target) { throw 'VM is not clean.' }
    Setup $Older 'clean install'
    Check-Payload 'clean install'
    $first = Check-Version $Older 'clean install'
    foreach ($gate in '--verify-corpus', '--smoke-ui', '--smoke-reader') { Run $app @($gate) "installed $gate"; Step "clean machine $gate" }

    New-Item -ItemType Directory -Force -Path $profileDir | Out-Null
    $expected = @{}
    foreach ($name in 'reader.json', 'reader.json.bak') {
        $path = Join-Path $profileDir $name
        [IO.File]::WriteAllText($path, '{"Theme":"Ivory","Notes":[],"marker":"' + $name + '"}')
        $expected[$name] = (Get-FileHash -LiteralPath $path).Hash
    }

    Setup $Newer 'upgrade'
    Check-Payload 'upgrade'
    $second = Check-Version $Newer 'upgrade'
    if ($first -eq $second) { throw 'Upgrade did not change the registered version.' }
    Check-Profile $expected 'upgrade'

    Remove-Item -LiteralPath (Join-Path $target 'PGK.Desktop.Wpf.dll') -Force
    [IO.File]::WriteAllText((Join-Path $target 'Corpus\wpf-index.json'), 'damaged')
    Setup $Newer 'repair'
    Check-Payload 'repair'
    Run $app @('--verify-corpus') 'repaired app'
    Check-Profile $expected 'repair'

    Setup $Older 'rollback'
    Check-Payload 'rollback'
    if ((Check-Version $Older 'rollback') -ne $first) { throw 'Rollback did not restore the previous version.' }
    Check-Profile $expected 'rollback'

    Run (Join-Path $target 'unins000.exe') @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART') 'uninstall'
    for ($i = 0; $i -lt 60 -and (Test-Path -LiteralPath $target); $i++) { Start-Sleep -Milliseconds 500 }
    $left = @(Get-ChildItem -LiteralPath $target -Recurse -File -Force -ErrorAction SilentlyContinue)
    if ($left.Count) { throw "Uninstall left $($left.Count) files" }
    Step 'uninstall removed the application'
    Check-Profile $expected 'uninstall'
    $steps.Add('RESULT PASS'); $steps | Set-Content -LiteralPath $Result -Encoding UTF8
} catch {
    $steps.Add("RESULT FAIL $($_.Exception.Message)"); $steps | Set-Content -LiteralPath $Result -Encoding UTF8
    exit 1
}
