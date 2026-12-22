# Capture the actual interactive Inno wizard before installation. Only CI Fixture.
param(
    [Parameter(Mandatory=$true)][string]$Setup,
    [Parameter(Mandatory=$true)][string]$Stage,
    [Parameter(Mandatory=$true)][string]$Output
)
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'Wizard capture is CI-only.' }
$Setup = (Resolve-Path -LiteralPath $Setup).Path
$Stage = (Resolve-Path -LiteralPath $Stage).Path
if ([IO.Path]::GetFileName($Setup) -ne 'PGK-CI-Setup.exe' -or
    ![IO.Path]::GetFileName($Stage).StartsWith('PGK-build-',[StringComparison]::Ordinal)) {
    throw 'Wrong isolated installer or stage.'
}
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class PgkWizardNative {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left,Top,Right,Bottom; }
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hwnd);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
  [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr hwnd);
  [DllImport("user32.dll")] public static extern bool IsChild(IntPtr parent,IntPtr child);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int max);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr hwnd,StringBuilder text,int max);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd,out RECT rect);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,uint flags);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd,uint msg,IntPtr wparam,IntPtr lparam);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[void][PgkWizardNative]::SetProcessDPIAware()
if (Test-Path -LiteralPath $Output) { Remove-Item -LiteralPath $Output -Recurse -Force }
New-Item -ItemType Directory -Path $Output | Out-Null
$setupHash = (Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash.ToLowerInvariant()
$records = New-Object System.Collections.Generic.List[object]
function WindowText([IntPtr]$handle) {
    $s = New-Object Text.StringBuilder 512
    [void][PgkWizardNative]::GetWindowText($handle,$s,$s.Capacity)
    return $s.ToString()
}
function Confirm-Wizard([IntPtr]$handle,[IntPtr]$next,[IntPtr]$cancel) {
    $class = New-Object Text.StringBuilder 128
    [void][PgkWizardNative]::GetClassName($handle,$class,$class.Capacity)
    if (![PgkWizardNative]::IsWindow($handle) -or ![PgkWizardNative]::IsWindowVisible($handle) -or
        $class.ToString() -ne 'TWizardForm' -or !(WindowText $handle).Contains('PGK CI TEST - DO NOT DISTRIBUTE') -or
        ![PgkWizardNative]::IsChild($handle,$next) -or ![PgkWizardNative]::IsChild($handle,$cancel)) {
        throw 'Unexpected real wizard or child control identity.'
    }
}
function Click-Control([IntPtr]$handle) {
    if (![PgkWizardNative]::IsWindowVisible($handle) -or ![PgkWizardNative]::IsWindowEnabled($handle)) {
        throw 'Wizard control is not available.'
    }
    # BM_CLICK is the real native button click, not a cursor-coordinate guess.
    if (![PgkWizardNative]::PostMessage($handle,0x00F5,[IntPtr]::Zero,[IntPtr]::Zero)) {
        throw 'Native wizard button click failed.'
    }
}
function Capture-Window([IntPtr]$handle,[string]$path) {
    $rect = New-Object PgkWizardNative+RECT
    if (![PgkWizardNative]::GetWindowRect($handle,[ref]$rect)) { throw 'Cannot get wizard dimensions.' }
    $width=$rect.Right-$rect.Left; $height=$rect.Bottom-$rect.Top
    if ($width -lt 400 -or $height -lt 300 -or $width -gt 4096 -or $height -gt 2160) { throw "Invalid wizard size $width x $height" }
    $bitmap = New-Object Drawing.Bitmap($width,$height,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    try {
        $dc=$graphics.GetHdc()
        try {
            if (![PgkWizardNative]::PrintWindow($handle,$dc,2)) { throw 'Native PrintWindow failed.' }
        } finally { $graphics.ReleaseHdc($dc) }
        # Actual window render must have visible variation; no compositing or
        # background fill is used to turn an empty image into evidence.
        $colors = New-Object 'System.Collections.Generic.HashSet[int]'
        for ($y=0; $y -lt $height; $y+=7) {
            for ($x=0; $x -lt $width; $x+=7) { [void]$colors.Add($bitmap.GetPixel($x,$y).ToArgb()) }
        }
        if ($colors.Count -lt 25) { throw 'Native wizard capture appears blank.' }
        $bitmap.Save($path,[Drawing.Imaging.ImageFormat]::Png)
        return [ordered]@{width=$width;height=$height;sampledColors=$colors.Count;method='Win32 PrintWindow (actual wizard)'}
    } finally { $graphics.Dispose(); $bitmap.Dispose() }
}
foreach ($language in @('english','greek')) {
    $markers=Join-Path $Stage ("wizard-markers-"+$language)
    $target=Join-Path $Stage ("wizard-no-install-"+$language)
    if ((Test-Path -LiteralPath $markers) -or (Test-Path -LiteralPath $target)) { throw 'Visual QA must start from a fresh isolated path.' }
    New-Item -ItemType Directory -Path $markers | Out-Null
    'CI FIXTURE ONLY' | Set-Content -LiteralPath (Join-Path $markers 'fixture-only.marker') -Encoding ascii
    $p=Start-Process -FilePath $Setup -ArgumentList @('/SP-',('/LANG='+$language),('/DIR="'+$target+'"'),('/PGKVisualEvidence="'+$markers+'"'),'/NORESTART') -PassThru
    $null=$p.Handle
    $wizard=[IntPtr]::Zero
    $wizardPid=[uint32]0
    try {
        foreach ($page in @('welcome','directory','tasks','ready')) {
            $marker=Join-Path $markers ($page+'.ready')
            $watch=[Diagnostics.Stopwatch]::StartNew()
            $numbers=@()
            while ($watch.Elapsed.TotalSeconds -lt 35) {
                if ($p.HasExited) { throw "Setup exited before $language/$page" }
                if (Test-Path -LiteralPath $marker) {
                    $numbers=@(Get-Content -LiteralPath $marker -ErrorAction SilentlyContinue)
                    if ($numbers.Count -eq 3 -and @($numbers | Where-Object {$_ -notmatch '^-?[0-9]+$'}).Count -eq 0) {break}
                }
                Start-Sleep -Milliseconds 150
            }
            if ($numbers.Count -ne 3) { throw "Missing actual wizard page: $language/$page" }
            $window=[IntPtr]([long]$numbers[0]);$next=[IntPtr]([long]$numbers[1]);$cancel=[IntPtr]([long]$numbers[2])
            Confirm-Wizard $window $next $cancel
            if ($wizard -ne [IntPtr]::Zero -and $window -ne $wizard) { throw 'Wizard identity changed.' }
            $wizard=$window
            [void][PgkWizardNative]::GetWindowThreadProcessId($wizard,[ref]$wizardPid)
            [void][PgkWizardNative]::SetForegroundWindow($wizard)
            Start-Sleep -Milliseconds 500
            $file=Join-Path $Output ($language+'-'+$page+'.png')
            $image=Capture-Window $wizard $file
            $records.Add([ordered]@{language=$language;page=$page;windowTitle=(WindowText $wizard);nextCaption=(WindowText $next);image=[IO.Path]::GetFileName($file);sha256=(Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant();capture=$image})
            if ($page -eq 'ready') { Click-Control $cancel } else { Click-Control $next }
        }
        if (!$p.WaitForExit(30000)) { throw "Visual-only wizard did not exit: $language" }
        if ($p.ExitCode -ne 2) { throw "Expected cancelled setup exit code 2, actual $($p.ExitCode)" }
        if (Test-Path -LiteralPath $target) {
            if (@(Get-ChildItem -LiteralPath $target -Force -Recurse).Count -ne 0) { throw 'Visual-only wizard wrote installation payload.' }
        }
    } finally {
        if (!$p.HasExited) {
            if ($wizard -ne [IntPtr]::Zero -and [PgkWizardNative]::IsWindow($wizard)) {
                [void][PgkWizardNative]::PostMessage($wizard,0x0010,[IntPtr]::Zero,[IntPtr]::Zero)
            }
            if (!$p.WaitForExit(5000)) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
            if ($wizardPid -gt 0 -and $wizard -ne [IntPtr]::Zero -and [PgkWizardNative]::IsWindow($wizard)) {
                Stop-Process -Id $wizardPid -Force -ErrorAction SilentlyContinue
            }
        }
    }
}
if ($records.Count -ne 8 -or (Get-FileHash -LiteralPath $Setup -Algorithm SHA256).Hash.ToLowerInvariant() -ne $setupHash) {
    throw 'Wrong capture count or exact installer changed.'
}
[ordered]@{schema='pgk-native-installer-visual-v1';source=$env:GITHUB_SHA;scope='actual synthetic QA installer, pre-install only; not production Preview identity';installerSha256=$setupHash;images=$records.ToArray();installed=$false} |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $Output 'wizard-receipt.json') -Encoding UTF8
Write-Host 'PASS 8 actual installer wizard captures, both languages, cancelled before installation'
