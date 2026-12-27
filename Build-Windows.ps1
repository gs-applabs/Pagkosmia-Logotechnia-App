# One pass: verify data, run contracts, publish, run every Windows gate, build Setup.exe,
# install and uninstall it. Needs .NET 11 SDK, Python 3.12+ (tools/requirements-build.txt)
# and Inno Setup 6. Works with Windows PowerShell 5.1 and PowerShell 7.
# -Fixture uses the synthetic CI library and never produces a distributable installer.
param([switch]$Fixture, [switch]$EditorialQA, [switch]$PreviewPackage, [switch]$TriangleEditorial, [switch]$BarnettEditorial, [string]$EditorialDataDirectory, [string]$CorpusDirectory, [string]$RightsManifest, [string]$InnoSetup, [string]$WebView2Setup, [int]$TimeoutSeconds = 1800)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dist = Join-Path $root 'dist'
$stage = Join-Path ([IO.Path]::GetTempPath()) ('PGK-build-' + [Guid]::NewGuid().ToString('N').Substring(0, 8))
if ($PreviewPackage -and (!$EditorialQA -or $Fixture -or !$RightsManifest)) { throw 'PreviewPackage requires explicit local EditorialQA, a reviewed rights manifest and real corpus; never Fixture.' }
if ($Fixture -and ($EditorialQA -or $TriangleEditorial -or $BarnettEditorial -or $EditorialDataDirectory -or $CorpusDirectory -or $RightsManifest)) { throw 'Fixture must not consume real editorial data.' }
if (!$Fixture) {
    if (!$EditorialDataDirectory -or !$CorpusDirectory) { throw 'Specify explicit local editorial data and corpus directories.' }
    $EditorialDataDirectory = (Resolve-Path -LiteralPath $EditorialDataDirectory).Path
    $CorpusDirectory = (Resolve-Path -LiteralPath $CorpusDirectory).Path
    if (!$EditorialQA -and !$RightsManifest) { throw 'Public installer requires a reviewed exact-content rights manifest. Use -EditorialQA for local QA only.' }
    if ($RightsManifest) { $RightsManifest = (Resolve-Path -LiteralPath $RightsManifest).Path }
}
$qaOnly = $Fixture -or $EditorialQA
$requireRights = !$Fixture -and (!$EditorialQA -or $PreviewPackage)
[xml]$project = Get-Content -LiteralPath "$root\PGK.Desktop.Wpf\PGK.Desktop.Wpf.csproj" -Raw
$projectVersion = @($project.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })
if ($projectVersion.Count -ne 1) { throw 'Missing or ambiguous application version.' }
if (!$qaOnly -and ([string]$projectVersion[0] -match '^1\.5\.')) { throw '1.5 preview source must not produce a legacy 0.8 production installer. Use local EditorialQA; distribution is not approved.' }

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

function Verify-InstalledPayload([string]$published,[string]$installed,[string]$receipt) {
    $from = (Resolve-Path -LiteralPath $published).Path.TrimEnd('\')
    $to = (Resolve-Path -LiteralPath $installed).Path.TrimEnd('\')
    $entries = @(Get-ChildItem -LiteralPath $from -Force -Recurse)
    $targetEntries = @(Get-ChildItem -LiteralPath $to -Force -Recurse)
    foreach ($entry in ($entries + $targetEntries)) {
        if (($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Unexpected reparse point in QA payload.' }
    }
    $files = @($entries | Where-Object { !$_.PSIsContainer })
    if ($files.Count -eq 0) { throw 'Empty published payload.' }
    [long]$bytes = 0
    $manifest = New-Object System.Collections.Generic.List[object]
    $expectedPaths = New-Object "System.Collections.Generic.HashSet[string]" ([StringComparer]::OrdinalIgnoreCase)
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($from.Length + 1)
        $copy = Join-Path $to $relative
        if (!(Test-Path -LiteralPath $copy -PathType Leaf)) { throw "Missing installed payload file: $relative" }
        $installedFile = Get-Item -LiteralPath $copy
        $sourceHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        if ($installedFile.Length -ne $file.Length -or (Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash -ne $sourceHash) { throw "Installed payload differs: $relative" }
        if (!$expectedPaths.Add($relative)) { throw "Ambiguous published payload path: $relative" }
        $manifest.Add([ordered]@{path=$relative.Replace('\','/');bytes=$file.Length;sha256=$sourceHash.ToLowerInvariant()})
        $bytes += $file.Length
    }
    # Accept only Inno's root-level uninstaller files beyond the published payload.
    $uninstaller = @()
    foreach ($entry in ($targetEntries | Where-Object { !$_.PSIsContainer })) {
        $relative = $entry.FullName.Substring($to.Length + 1)
        if ($expectedPaths.Contains($relative)) { continue }
        if ($relative -notmatch '^unins[0-9]{3}\.(exe|dat|msg)$') { throw "Unexpected installed file: $relative" }
        $uninstaller += $relative
    }
    [ordered]@{scope=if($Fixture){'synthetic isolated install QA'}else{'local installed payload QA'};source=$env:GITHUB_SHA;files=$files.Count;bytes=$bytes;algorithm='SHA256';matched=$files.Count;applicationVersion=[string]$projectVersion[0];entries=@($manifest | Sort-Object -Property { $_.path });uninstallerFiles=@($uninstaller | Sort-Object)} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $receipt -Encoding UTF8
    Write-Host "PASS exact installed payload: $($files.Count) files / $bytes bytes"
}


# Test the installed-payload contract against controlled bytes, not real user files.
function Test-InstalledPayloadGuard {
    $testRoot = Join-Path $stage 'payload-guard-test'
    $source = Join-Path $testRoot 'source'
    $target = Join-Path $testRoot 'target'
    New-Item -ItemType Directory -Path $source,$target -Force | Out-Null
    $sourceFile = Join-Path $source 'payload.txt'
    $targetFile = Join-Path $target 'payload.txt'
    $receipt = Join-Path $testRoot 'receipt.json'
    [IO.File]::WriteAllText($sourceFile,'test-bytes')
    Copy-Item -LiteralPath $sourceFile -Destination $targetFile
    [IO.File]::WriteAllText((Join-Path $target 'unins000.dat'),'fixture metadata')
    Verify-InstalledPayload $source $target $receipt
    $proof = Get-Content -LiteralPath $receipt -Raw | ConvertFrom-Json
    if ($proof.matched -ne 1 -or @($proof.entries).Count -ne 1 -or $proof.entries[0].path -ne 'payload.txt' -or
        $proof.entries[0].sha256 -ne (Get-FileHash -LiteralPath $sourceFile -Algorithm SHA256).Hash.ToLowerInvariant() -or
        @($proof.uninstallerFiles).Count -ne 1) { throw 'Incorrect installed payload receipt.' }
    function Expect-PayloadRejection([string]$reason) {
        Remove-Item -LiteralPath $receipt -Force -ErrorAction SilentlyContinue
        $refused = $false
        try { Verify-InstalledPayload $source $target $receipt }
        catch {
            if ($_.Exception.Message -notlike "$reason*") { throw }
            $refused = $true
        }
        if (!$refused -or (Test-Path -LiteralPath $receipt)) { throw "Payload guard failed: $reason" }
    }
    [IO.File]::WriteAllText($targetFile,'TEST-BYTES')
    Expect-PayloadRejection 'Installed payload differs:'
    Remove-Item -LiteralPath $targetFile
    Expect-PayloadRejection 'Missing installed payload file:'
    Copy-Item -LiteralPath $sourceFile -Destination $targetFile
    $extra = Join-Path $target 'unexpected.exe'
    [IO.File]::WriteAllText($extra,'fixture')
    Expect-PayloadRejection 'Unexpected installed file:'
    Remove-Item -LiteralPath $extra
    $nested = Join-Path $target 'nested'
    New-Item -ItemType Directory -Path $nested | Out-Null
    [IO.File]::WriteAllText((Join-Path $nested 'unins000.dat'),'not root uninstaller')
    Expect-PayloadRejection 'Unexpected installed file:'
    Remove-Item -LiteralPath $nested -Recurse -Force
    Verify-InstalledPayload $source $target $receipt
    Write-Host 'PASS installed payload contract: positive, tampered, missing, unexpected and nested uninstaller fixtures'
}

# Direct ISCC invocation must refuse a fixture outside the QA route.
# Any unintended output stays in the disposable stage and is never published.
function Test-InstallerRefusal([string]$published,[string]$script,[string]$expected,[string]$label) {
    $output = Join-Path $stage ("reject-setup-" + $label)
    New-Item -ItemType Directory -Path $output | Out-Null
    $stdout = Join-Path $stage ("reject-" + $label + ".out")
    $stderr = Join-Path $stage ("reject-" + $label + ".err")
    $p = Start-Process -FilePath $InnoSetup -ArgumentList @(
        ('"/DPayloadDir=' + $published + '"'), ('"/O' + $output + '"'), ('"' + $script + '"')
    ) -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
    $null = $p.Handle
    if (!$p.WaitForExit($TimeoutSeconds * 1000)) { Stop-Process -Id $p.Id -Force; throw "Installer refusal test timed out: $label" }
    $p.WaitForExit()
    $log = (Get-Content -LiteralPath $stdout,$stderr -Raw -ErrorAction SilentlyContinue) -join "\n"
    if ($p.ExitCode -eq 0 -or !$log.Contains($expected) -or @(Get-ChildItem -LiteralPath $output -Filter '*.exe' -Recurse).Count -ne 0) {
        throw "Installer refusal not verified ($label): $log"
    }
    Write-Host "PASS direct ISCC refuses $label fixture: $expected"
}

try {
    $env:PYTHONUTF8 = '1'
    if (!$InnoSetup) {
        $InnoSetup = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
            "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    }
    if (!$InnoSetup) { throw 'Inno Setup 6 required (ISCC.exe).' }

    New-Item -ItemType Directory -Path $stage, $dist -Force | Out-Null
    if ($Fixture) { Test-InstalledPayloadGuard }
    # Real setups carry the WebView2 Runtime; the synthetic CI setup only when one is passed.
    if (!$WebView2Setup -and !$Fixture) {
        $WebView2Setup = Join-Path $dist 'cache\MicrosoftEdgeWebView2RuntimeInstallerX64.exe'
        & (Join-Path $root 'tools\fetch_webview2.ps1') -Destination $WebView2Setup
    }
    $webViewFlags = @()
    if ($WebView2Setup) { $webViewFlags = @("/DWebView2Setup=$((Resolve-Path -LiteralPath $WebView2Setup).Path)") }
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
        if ($requireRights) { Invoke-Py 'tools\verify_distribution_rights.py' $corpus $RightsManifest }
        Invoke-Py 'tools\test_static.py' $stage
        Invoke-Py 'tools\audit_editions.py' $stage "$dist\edition-audit.json"
    }
    foreach ($contract in 'check_visual_contract.py', 'check_print_contract.py', 'check_toc_contract.py') { Invoke-Py "tests\$contract" }

    $publish = Join-Path $stage 'publish'
    dotnet publish "$stage\PGK.Desktop.Wpf\PGK.Desktop.Wpf.csproj" -c Release -r win-x64 --self-contained true -p:PGKCorpusMaterialized=true -p:PublishSingleFile=false -p:DebugType=None -p:TreatWarningsAsErrors=true -o $publish
    CheckExit 'Publish failed'
    $app = Join-Path $publish 'PGK.Desktop.Wpf.exe'
    if ($Fixture) {
        Test-InstallerRefusal $publish "$root\installer\PGK.iss" 'Legacy production installer requires 0.8.0 application and real corpus' 'legacy'
        Test-InstallerRefusal $publish "$root\installer\PGK-1.5-Preview.iss" 'Real library payload required; CI fixture cannot be packaged as preview' 'preview15'
    }
    if (!$Fixture) {
        Invoke-Py 'tools\verify_application_corpus.py' (Join-Path $publish 'Corpus')
        if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' (Join-Path $publish 'Corpus') --verify-only }
        if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' (Join-Path $publish 'Corpus') --verify-only }
        Invoke-Py 'tools\integrate_sholmes_editorial.py' (Join-Path $publish 'Corpus') --verify-only
        Invoke-Py 'tools\integrate_synopses.py' (Join-Path $publish 'Corpus') --report "$stage\synopsis-integration.json" --verify-only
        Invoke-Py 'tools\integrate_staged_interior.py' (Join-Path $publish 'Corpus') --report "$dist\interior-integration.json" --verify-only
        if ($requireRights) { Invoke-Py 'tools\verify_distribution_rights.py' (Join-Path $publish 'Corpus') $RightsManifest }
    }

    $exports = Join-Path $stage 'export-smoke'; $logs = Join-Path $dist 'qa-logs'
    New-Item -ItemType Directory -Path $exports, $logs -Force | Out-Null
    foreach ($receipt in 'installed-payload.json','repair-payload.json','uninstall-payload.json','software-bom.cdx.json','distribution-evidence.json') { Remove-Item -LiteralPath (Join-Path $logs $receipt) -Force -ErrorAction SilentlyContinue }
    foreach ($gate in '--verify-corpus', '--verify-state', '--smoke-ui', '--smoke-reader', '--smoke-print', '--smoke-toc', '--smoke-a5', '--smoke-book-layout', '--smoke-intro', '--verify-reader') {
        Run-Gate $app $gate @($gate)
    }
    foreach ($capture in 'PGK-WPF-intro.png','PGK-WPF-intro-reduced.png') {
        $path = Join-Path $env:TEMP $capture
        if (!(Test-Path -LiteralPath $path) -or (Get-Item -LiteralPath $path).Length -lt 1000) { throw "Missing actual intro capture: $capture" }
        Copy-Item -LiteralPath $path -Destination $logs -Force
        Remove-Item -LiteralPath $path -Force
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
    $flags += $webViewFlags
    & $InnoSetup @flags "$root\installer\PGK.iss" | Out-Null
    CheckExit 'Setup compilation failed'
    $setup = Join-Path $dist "$setupName.exe"
    if (!(Test-Path $setup)) { throw 'Installer missing' }

    # The install test always uses the isolated QA identity, never an existing installation.
    if ($qaOnly) {
        # Install the exact QA output whose hash is recorded, not a second compilation.
        $qaSetup = $setup
    } else {
        $qaFolder = Join-Path $stage 'qa-setup'
        & $InnoSetup "/DPayloadDir=$publish" "/O$qaFolder" /DFixture "$root\installer\PGK.iss" | Out-Null
        CheckExit 'QA setup compilation failed'
        $qaSetup = Join-Path $qaFolder 'PGK-CI-Setup.exe'
    }
    $repairKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PGK.WPF.InstallQA_is1'
    if (Test-Path -LiteralPath $repairKey) { throw 'Existing QA registration: refuse to modify unrelated installation' }
    $qaSetupHash = (Get-FileHash -LiteralPath $qaSetup -Algorithm SHA256).Hash
    if ($Fixture -and $env:GITHUB_ACTIONS -eq 'true') {
        & (Join-Path $root 'tools\capture_installer_wizard.ps1') -Setup $qaSetup -Stage $stage -Output (Join-Path $logs 'wizard-native')
    }
    $target = Join-Path $stage 'installed'
    Run-Gate $qaSetup 'silent install' @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', ('/DIR="' + $target + '"'))
    try {
        Verify-InstalledPayload $publish $target (Join-Path $logs 'installed-payload.json')
        # Confirm the registered location before intentionally damaging disposable files.
        $registered = Get-ItemProperty -LiteralPath $repairKey
        if ($registered.InstallLocation.TrimEnd('\') -ne $target.TrimEnd('\')) { throw 'QA registration points outside isolated installation' }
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
            Run-Gate $qaSetup $phase @('/REPAIR','/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART')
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
        # Remove only our synthetic marker after both preservation checks, so the existing uninstall-empty gate remains exact.
        Remove-Item -LiteralPath $marker -ErrorAction Stop
        Verify-InstalledPayload $publish $target (Join-Path $logs 'repair-payload.json')
        if (!$Fixture) {
            Invoke-Py 'tools\verify_application_corpus.py' (Join-Path $target 'Corpus')
            if ($TriangleEditorial) { Invoke-Py 'tools\integrate_triangle_editorial.py' (Join-Path $target 'Corpus') --verify-only }
            if ($BarnettEditorial) { Invoke-Py 'tools\integrate_barnett_editorial.py' (Join-Path $target 'Corpus') --verify-only }
            Invoke-Py 'tools\integrate_sholmes_editorial.py' (Join-Path $target 'Corpus') --verify-only
        Invoke-Py 'tools\integrate_synopses.py' (Join-Path $target 'Corpus') --report "$stage\synopsis-integration.json" --verify-only
            Invoke-Py 'tools\integrate_staged_interior.py' (Join-Path $target 'Corpus') --report "$dist\interior-integration.json" --verify-only
            if ($requireRights) { Invoke-Py 'tools\verify_distribution_rights.py' (Join-Path $target 'Corpus') $RightsManifest }
            Run-Gate "$target\PGK.Desktop.Wpf.exe" 'installed production corpus' @('--verify-production')
        }
        foreach ($gate in '--verify-corpus', '--smoke-ui', '--smoke-reader', '--smoke-intro') { Run-Gate "$target\PGK.Desktop.Wpf.exe" "installed $gate" @($gate) }
    } finally {
        Run-Gate "$target\unins000.exe" 'silent uninstall' @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART')
    }
    # The uninstaller continues in a copy of itself; allow it to finish.
    for ($i = 0; $i -lt 60 -and (Test-Path -LiteralPath $target); $i++) { Start-Sleep -Milliseconds 500 }
    $leftovers = @()
    if (Test-Path -LiteralPath $target) {
        $leftovers = @(Get-ChildItem -LiteralPath $target -Force -Recurse | Where-Object { !$_.PSIsContainer })
    }
    if ($leftovers.Count -ne 0) { throw "Uninstall left $($leftovers.Count) files in the isolated QA directory." }
    [ordered]@{scope=if($Fixture){'synthetic isolated install QA'}else{'local installed payload QA'};remainingFiles=0;verified=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $logs 'uninstall-payload.json') -Encoding UTF8
    Write-Host 'PASS isolated QA uninstaller left no files'

    if ((Get-FileHash -LiteralPath $qaSetup -Algorithm SHA256).Hash -ne $qaSetupHash) { throw 'Tested installer bytes changed.' }
    $sdk = (& dotnet --version | Select-Object -Last 1).Trim()
    CheckExit 'Cannot determine SDK version'
    Invoke-Py 'tools\distribution_evidence.py' --publish $publish --receipt (Join-Path $logs 'installed-payload.json') --uninstall (Join-Path $logs 'uninstall-payload.json') --installer $qaSetup --sdk $sdk --revision $revision --output $logs
    (Get-FileHash $setup -Algorithm SHA256).Hash.ToLowerInvariant() | Set-Content "$setup.sha256" -Encoding ascii
    if ($PreviewPackage) {
        $previewScript = Join-Path $root 'installer\PGK-1.5-Preview.iss'
        $versionLine = @(Get-Content -LiteralPath $previewScript | Where-Object { $_ -match '^#define PreviewVersion "([^"]+)"$' })
        if ($versionLine.Count -ne 1 -or $versionLine[0] -notmatch '^#define PreviewVersion "([^"]+)"$' -or $Matches[1] -ne [string]$projectVersion[0]) { throw 'Preview installer version does not match the application project.' }
        $actualVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $publish 'PGK.Desktop.Wpf.dll')).ProductVersion
        if (($actualVersion -split '\+')[0] -ne [string]$projectVersion[0]) { throw 'Published preview product version differs.' }
        $previewOut = Join-Path $dist ('preview15-local-qa-' + [Guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $previewOut | Out-Null
        & $InnoSetup "/DPayloadDir=$publish" "/O$previewOut" @webViewFlags $previewScript | Out-Null
        CheckExit 'Local preview setup compilation failed'
        $previewSetup = Join-Path $previewOut 'PGK-1.5-Preview-Setup-x64.exe'
        if (!(Test-Path -LiteralPath $previewSetup -PathType Leaf)) { throw 'Local preview setup missing' }
        (Get-FileHash -LiteralPath $previewSetup -Algorithm SHA256).Hash.ToLowerInvariant() | Set-Content "$previewSetup.sha256" -Encoding ascii
        'LOCAL QA ONLY. No public distribution or actual preview-identity install acceptance. Explicit owner acceptance required.' | Set-Content (Join-Path $previewOut 'SCOPE.txt') -Encoding UTF8
        Write-Host "Local 1.5 preview candidate (not executed): $previewSetup"
    }
    Write-Host "All selected gates passed: $setup"
} finally {
    # Inno's detached uninstaller may still remove files while the QA stage is cleaned.
    # Retry only this uniquely created temporary directory; fail if it really remains.
    for ($attempt = 0; $attempt -lt 6 -and (Test-Path -LiteralPath $stage); $attempt++) {
        try { Remove-Item -LiteralPath $stage -Recurse -Force -ErrorAction Stop }
        catch {
            if (!(Test-Path -LiteralPath $stage)) { break }
            if ($attempt -eq 5) { throw }
            Start-Sleep -Milliseconds 500
        }
    }
    if (Test-Path -LiteralPath $stage) { throw "QA staging cleanup failed: $stage" }
}
