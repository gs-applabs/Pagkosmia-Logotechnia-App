# One pass: verify data, run contracts, publish, run every Windows gate, build Setup.exe,
# install and uninstall it. Needs .NET 11 SDK, Python 3.12+ (tools/requirements-build.txt)
# and Inno Setup 6. Works with Windows PowerShell 5.1 and PowerShell 7.
# -Fixture uses the synthetic CI library and never produces a distributable installer.
param([switch]$Fixture, [switch]$EditorialQA, [switch]$TriangleEditorial, [switch]$BarnettEditorial, [string]$EditorialDataDirectory, [string]$CorpusDirectory, [string]$RightsManifest, [string]$InnoSetup, [int]$TimeoutSeconds = 1800)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('PGK-build-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
if ($Fixture -and ($EditorialQA -or $TriangleEditorial -or $BarnettEditorial -or $EditorialDataDirectory -or $CorpusDirectory -or $RightsManifest)) { throw 'Fixture must not consume real editorial data.' }
if (!$Fixture) {
    if (!$EditorialDataDirectory -or !$CorpusDirectory) { throw 'Specify explicit local editorial data and corpus directories.' }
    $EditorialDataDirectory = (Resolve-Path -LiteralPath $EditorialDataDirectory).Path
    $CorpusDirectory = (Resolve-Path -LiteralPath $CorpusDirectory).Path
    if (!$EditorialQA -and !$RightsManifest) { throw 'Public installer requires a reviewed exact-content rights manifest. Use -EditorialQA for local QA only.' }
    if ($RightsManifest) { $RightsManifest = (Resolve-Path -LiteralPath $RightsManifest).Path }
}
$qaOnly = $Fixture -or $EditorialQA

function CheckExit([string]$message) { if ($LASTEXITCODE -ne 0) { throw $message } }
function Invoke-Py([string]$script) { & python (Join-Path $stage $script) @args; CheckExit "$script failed" }
function Run-Gate([string]$exe, [string]$label, [string[]]$arguments) {
    Remove-Item "$env:TEMP\PGK-WPF-*.txt" -Force -ErrorAction SilentlyContinue
    $log = Join-Path $stage 'gate-stderr.txt'
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process $exe -ArgumentList $arguments -PassThru -RedirectStandardError $log
    $null = $p.Handle  # keeps ExitCode readable in Windows PowerShell
    if (!$p.WaitForExit($TimeoutSeconds * 1000)) { Stop-Process -Id $p.Id -Force; throw "$label timed out" }
    $p.WaitForExit()
    Get-ChildItem "$env:TEMP\PGK-WPF-*.txt" -ErrorAction SilentlyContinue | Get-Content -Encoding UTF8
    if ($p.ExitCode -ne 0) { Get-Content $log -ErrorAction SilentlyContinue; throw "$label failed: $($p.ExitCode)" }
    Write-Host ("PASS {0} ({1:n1}s)" -f $label, $watch.Elapsed.TotalSeconds)
}

try {
    $env:PYTHONUTF8 = '1'
    if (!$InnoSetup) {
        $InnoSetup = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
            "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    if (!$InnoSetup) { throw 'Inno Setup 6 required (ISCC.exe).' }

    New-Item -ItemType Directory -Path $stage, $dist -Force | Out-Null
    foreach ($item in 'tests', 'tools', 'docs') { Copy-Item "$root\$item" $stage -Recurse }
    Copy-Item "$root\data" $stage -Recurse
    if (!$Fixture) {
        # The public repo owns code and the target/pinned manifests. External data
        # can supply only editorial inputs, never scripts, workflows or application code.
        Invoke-Py 'tools\stage_editorial_data.py' $EditorialDataDirectory "$stage\data"
    }
    New-Item -ItemType Directory -Path "$stage\PGK.Desktop.Wpf" | Out-Null
    Get-ChildItem "$root\PGK.Desktop.Wpf" -Exclude bin, obj, Data | Copy-Item -Destination "$stage\PGK.Desktop.Wpf" -Recurse
    $corpus = "$stage\PGK.Desktop.Wpf\Data\Corpus"
    if ($Fixture) {
        Invoke-Py 'tests\make_ci_fixture.py'
    } else {
        Invoke-Py 'tools\stage_editorial_data.py' --stage-corpus $CorpusDirectory $corpus
        Invoke-Py 'tools\verify_consolidated.py' $corpus
        Invoke-Py 'tools\consolidate_recovery.py' --overlay $corpus
        Invoke-Py 'tools\verify_application_corpus.py' $corpus
        if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' $corpus --report "$dist\triangle-editorial-integration.json" }
        if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' $corpus --report "$dist\barnett-editorial-integration.json" }
        Invoke-Py 'tools\integrate_sholmes_editorial.py' $corpus --report "$dist\sholmes-editorial-integration.json"
        Invoke-Py 'tools\integrate_staged_interior.py' $corpus --report "$dist\interior-integration.json"
        Invoke-Py 'tools\prepare_corpus.py' $corpus
        Invoke-Py 'tools\integrate_synopses.py' $corpus --report "$stage\synopsis-integration.json"
        Invoke-Py 'tools\integrate_synopses.py' $corpus --report "$stage\synopsis-integration.json" --verify-only
        Invoke-Py 'tools\integrate_staged_interior.py' $corpus --report "$dist\interior-integration.json" --verify-only
        Invoke-Py 'tools\verify_application_corpus.py' $corpus --report "$dist\translation-integration.json"
        if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' $corpus --verify-only }
        if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' $corpus --verify-only }
        Invoke-Py 'tools\integrate_sholmes_editorial.py' $corpus --verify-only
        Invoke-Py 'tools\qa_all.py' $corpus
        if (!$EditorialQA) { Invoke-Py 'tools\verify_distribution_rights.py' $corpus $RightsManifest }
        Invoke-Py 'tools\test_static.py' $stage
        Invoke-Py 'tools\audit_editions.py' $stage "$dist\edition-audit.json"
    }
    foreach ($contract in 'check_visual_contract.py', 'check_print_contract.py', 'check_toc_contract.py') { Invoke-Py "tests\$contract" }

    $publish = Join-Path $stage 'publish'
    dotnet publish "$stage\PGK.Desktop.Wpf\PGK.Desktop.Wpf.csproj" -c Release -r win-x64 --self-contained true -p:PGKCorpusMaterialized=true -p:PublishSingleFile=false -p:DebugType=None -p:TreatWarningsAsErrors=true -o $publish
    CheckExit 'Publish failed'
    $app = Join-Path $publish 'PGK.Desktop.Wpf.exe'
    if (!$Fixture) {
        Invoke-Py 'tools\verify_application_corpus.py' (Join-Path $publish 'Corpus')
        if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' (Join-Path $publish 'Corpus') --verify-only }
        if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' (Join-Path $publish 'Corpus') --verify-only }
        Invoke-Py 'tools\integrate_sholmes_editorial.py' (Join-Path $publish 'Corpus') --verify-only
        Invoke-Py 'tools\integrate_synopses.py' (Join-Path $publish 'Corpus') --report "$stage\synopsis-integration.json" --verify-only
        Invoke-Py 'tools\integrate_staged_interior.py' (Join-Path $publish 'Corpus') --report "$dist\interior-integration.json" --verify-only
        if (!$EditorialQA) { Invoke-Py 'tools\verify_distribution_rights.py' (Join-Path $publish 'Corpus') $RightsManifest }
    }

    $exports = Join-Path $stage 'export-smoke'; $logs = Join-Path $dist 'qa-logs'
    New-Item -ItemType Directory -Path $exports, $logs -Force | Out-Null
    foreach ($gate in '--verify-corpus', '--verify-state', '--smoke-ui', '--smoke-reader', '--smoke-print', '--smoke-toc', '--smoke-a5', '--smoke-book-layout', '--smoke-intro', '--verify-reader') {
        Run-Gate $app $gate @($gate)
    }
    Run-Gate $app '--verify-exports' @('--verify-exports', ('"' + $exports + '"'))
    Invoke-Py 'tools\verify_exports.py' $exports
    Invoke-Py 'tools\verify_pdf.py' $exports
    Run-Gate $app '--verify-performance' @('--verify-performance', ('"' + $logs + '"'))
    if ($Fixture) {
        $p = Start-Process $app -ArgumentList '--verify-production' -Wait -PassThru -RedirectStandardError "$stage\reject.txt"
        if ($p.ExitCode -eq 0) { throw 'Production check accepted a fixture' }
        Write-Host 'PASS production check rejects the fixture'
    } else {
        Run-Gate $app '--verify-production' @('--verify-production')
    }

    $revision = (Get-Content "$root\data\application-integration-target.json" -Raw | ConvertFrom-Json).revision
    if ($revision -notmatch '^R[0-9]+$') { throw 'Invalid corpus revision' }
    $setupName = if ($qaOnly) { 'PGK-CI-Setup' } else { "PGK-0.8.0-BETA-$revision-Setup-x64" }
    $flags = @("/DPayloadDir=$publish", "/O$dist", "/DCorpusRevision=$revision")
    if ($qaOnly) { $flags += '/DFixture' }
    & $InnoSetup @flags "$root\installer\PGK.iss" | Out-Null
    CheckExit 'Setup compilation failed'
    $setup = Join-Path $dist "$setupName.exe"
    if (!(Test-Path $setup)) { throw 'Installer missing' }

    # The install test always uses the isolated QA identity, never an existing installation.
    $qaFolder = Join-Path $stage 'qa-setup'
    & $InnoSetup "/DPayloadDir=$publish" "/O$qaFolder" /DFixture "$root\installer\PGK.iss" | Out-Null
    CheckExit 'QA setup compilation failed'
    $target = Join-Path $stage 'installed'
    $repairKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PGK.WPF.InstallQA_is1'
    if (Test-Path -LiteralPath $repairKey) { throw 'Existing QA registration: refuse to modify unrelated installation' }
    Run-Gate "$qaFolder\PGK-CI-Setup.exe" 'silent install' @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', ('/DIR="' + $target + '"'))
    try {
        if ((Get-FileHash "$target\PGK.Desktop.Wpf.exe").Hash -ne (Get-FileHash $app).Hash) { throw 'Installed file mismatch' }
        # Damage only the isolated temporary QA installation, never a production library.
        $repairExe=Join-Path $target 'PGK.Desktop.Wpf.exe'
        $repairDll=Join-Path $target 'Opsis.UI.Wpf.dll'
        $marker=Join-Path $target 'unmanaged-repair-fixture.txt'
        [IO.File]::WriteAllText($marker,'synthetic unmanaged fixture')
        $markerHash=(Get-FileHash -LiteralPath $marker -Algorithm SHA256).Hash
        [IO.File]::AppendAllText($repairExe,'R41 disposable corruption')
        Remove-Item -LiteralPath $repairDll
        if ((Get-FileHash -LiteralPath $repairExe).Hash -eq (Get-FileHash -LiteralPath $app).Hash -or (Test-Path $repairDll)) { throw 'Repair damage fixture failed' }
        foreach ($phase in @('repair','repair-repeat')) {
            Run-Gate "$qaFolder\PGK-CI-Setup.exe" $phase @('/REPAIR','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
            foreach ($owned in (Get-ChildItem -LiteralPath $publish -Recurse -File)) {
                $relative=$owned.FullName.Substring($publish.Length).TrimStart('\')
                $installed=Join-Path $target $relative
                if (!(Test-Path -LiteralPath $installed -PathType Leaf) -or (Get-FileHash -LiteralPath $installed -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $owned.FullName -Algorithm SHA256).Hash) { throw "$phase payload mismatch: $relative" }
            }
            if ((Get-FileHash -LiteralPath $marker).Hash -ne $markerHash) { throw "$phase changed unmanaged fixture" }
            $registered=Get-ItemProperty -LiteralPath $repairKey
            if ($registered.InstallLocation.TrimEnd('\') -ne $target.TrimEnd('\')) { throw "$phase changed registered location" }
        }
        Write-Host 'PASS same-version repair and repeat: exact published payload and unmanaged fixture'
        if (!$Fixture) {
            Invoke-Py 'tools\verify_application_corpus.py' (Join-Path $target 'Corpus')
            if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' (Join-Path $target 'Corpus') --verify-only }
            if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' (Join-Path $target 'Corpus') --verify-only }
            Invoke-Py 'tools\integrate_sholmes_editorial.py' (Join-Path $target 'Corpus') --verify-only
        Invoke-Py 'tools\integrate_synopses.py' (Join-Path $target 'Corpus') --report "$stage\synopsis-integration.json" --verify-only
            Invoke-Py 'tools\integrate_staged_interior.py' (Join-Path $target 'Corpus') --report "$dist\interior-integration.json" --verify-only
            if (!$EditorialQA) { Invoke-Py 'tools\verify_distribution_rights.py' (Join-Path $target 'Corpus') $RightsManifest }
            Run-Gate "$target\PGK.Desktop.Wpf.exe" 'installed production corpus' @('--verify-production')
        }
        foreach ($gate in '--verify-corpus', '--smoke-ui', '--smoke-reader', '--smoke-intro') { Run-Gate "$target\PGK.Desktop.Wpf.exe" "installed $gate" @($gate) }
    } finally {
        Run-Gate "$target\unins000.exe" 'silent uninstall' @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')
    }
    # The uninstaller continues in a copy of itself; allow it to finish.
    for ($i = 0; $i -lt 60 -and (Test-Path "$target\PGK.Desktop.Wpf.exe"); $i++) { Start-Sleep -Milliseconds 500 }
    if (Test-Path "$target\PGK.Desktop.Wpf.exe") { throw 'Uninstall left the executable' }

    (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant() | Set-Content "$setup.sha256" -Encoding ascii
    Write-Host "All gates passed: $setup"
} finally {
    # Uninstaller and compiler subprocesses may still release/delete files while
    # PowerShell enumerates the temporary tree. Retry, but never hide a residual tree.
    for ($cleanupAttempt = 0; $cleanupAttempt -lt 6; $cleanupAttempt++) {
        if (!(Test-Path -LiteralPath $stage)) { break }
        try {
            Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction Stop
        } catch {
            if (!(Test-Path -LiteralPath $stage)) { break }
            Write-Warning "Temporary build cleanup attempt $($cleanupAttempt + 1): $($_.Exception.Message)"
            Start-Sleep -Seconds 2
        }
    }
    if (Test-Path -LiteralPath $stage) { throw "Temporary build directory could not be removed: $stage" }
}
