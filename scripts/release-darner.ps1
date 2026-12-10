# Brokestar Launcher with Darner as its only engine (2026-12-04): the launcher, the shared DLSS / FSR / MFG pack,
# darner.exe and the multiplayer programs. Nothing of the game and no player's settings go in.
#   scripts\release-darner.ps1 -OutputFolder D:\Claude\darner-launcher\Brokestar-Launcher-darner [-Zip]
# Layout:
#   Brokestar Launcher.exe, library\, WebView2     the launcher (build-brokestar.ps1); with darner\darner.exe beside
#                                                  it, it runs Darner only (launcher\Darner.cs)
#   darner\darner.exe, LICENSE, darner-build.txt   Darner (git.gtahub.st/TrustNo1/Darner), built by us from source
#   online\brokestar-agent|server|master.exe       multiplayer (brokestar-mp, engine-independent)
#   streamline\ fidelityfx\ mfg-unlocker\          NVIDIA Streamline + DLSS, AMD FSR 3 frame generation, MFG Unlocker
#   source\                                        our changes to Darner (if any) and the multiplayer crates (GPL)
#   data\                                          made on the first start: saves (shared), darner\cache, darner\home
# Updating Darner: fetch the new commit in -DarnerSource, rebuild
#   (CARGO_TARGET_DIR=D:\Claude\darner-build cargo build --release --locked -p darner), run this again.
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    [string]$PackFolder = 'D:\Claude\release\Brokestar-Launcher-1.0',
    [string]$DarnerSource = 'D:\Claude\ext\darner-official-20261204\src',
    [string]$DarnerExe = 'D:\Claude\darner-build\release\darner.exe',
    # Where the multiplayer programs are built (a mandy checkout's d3d12, target\diag).
    [string]$OnlineRoot = 'D:\mandy-src\d3d12',
    [switch]$Zip
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
foreach ($p in $DarnerExe, (Join-Path $OnlineRoot 'target\diag\brokestar-agent.exe')) {
    if (-not (Test-Path -LiteralPath $p)) { throw "missing: $p" }
}
if (Test-Path -LiteralPath $OutputFolder) { Remove-Item -LiteralPath $OutputFolder -Recurse -Force }
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName

& (Join-Path $PSScriptRoot 'build-brokestar.ps1') -OutputFolder $out -PackFolder $PackFolder | Out-Null

function Copy-Into([string]$from, [string]$to) {
    New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
    Copy-Item -LiteralPath $from -Destination $to -Force -Recurse
}
$utf8 = New-Object Text.UTF8Encoding($false)

# Darner.
$darner = Join-Path $out 'darner'
Copy-Into $DarnerExe (Join-Path $darner 'darner.exe')
Copy-Into (Join-Path $DarnerSource 'LICENSE') (Join-Path $darner 'LICENSE')
$describe = (git -C $DarnerSource describe --tags --always --dirty).Trim()
$commit = (git -C $DarnerSource rev-parse HEAD).Trim()
[IO.File]::WriteAllText((Join-Path $darner 'darner-build.txt'), "$describe`n", $utf8)

# Multiplayer programs.
foreach ($f in 'brokestar-agent.exe', 'brokestar-server.exe', 'brokestar-master.exe') {
    $from = Join-Path $OnlineRoot "target\diag\$f"
    if (Test-Path -LiteralPath $from) { Copy-Into $from (Join-Path $out "online\$f") }
}

# Sources (GPL): our changes to Darner against the commit named below, and the multiplayer crates and programs.
$source = Join-Path $out 'source'
New-Item -ItemType Directory -Force $source | Out-Null
$dpatch = git -C $DarnerSource diff HEAD
if ($LASTEXITCODE -ne 0) { throw 'git diff (Darner) failed' }
$dnew = git -C $DarnerSource ls-files --others --exclude-standard -- crates apps
foreach ($f in $dnew) { $dpatch += @(git -C $DarnerSource diff --no-index -- /dev/null $f) }
if ($dpatch) { [IO.File]::WriteAllText((Join-Path $source 'darner-brokestar.patch'), (($dpatch -join "`n") + "`n"), $utf8) }
$mandy = Split-Path $OnlineRoot
$mp = @()
foreach ($f in (git -C $mandy ls-files --others --exclude-standard -- d3d12/crates/brokestar-mp d3d12/apps/brokestar-server d3d12/apps/brokestar-agent d3d12/apps/brokestar-master d3d12/crates/brokestar-accounts)) {
    $mp += @(git -C $mandy diff --no-index -- /dev/null $f)
}
if ($mp) { [IO.File]::WriteAllText((Join-Path $source 'brokestar-online.patch'), (($mp -join "`n") + "`n"), $utf8) }
# darner-brokestar builds from these files of the same checkout (path dependencies, Leonida's HUD by path):
# their whole source, as built.
$deps = Join-Path $env:TEMP ('brokestar-deps-' + [Guid]::NewGuid().ToString('N'))
foreach ($d in 'crates\leonida-core', 'crates\leonida-loader', 'crates\leonida-pe', 'crates\leonida-menu', 'crates\brokestar-mp', 'apps\leonida\src\mp', 'apps\leonida\src\mp.rs', 'apps\leonida\assets\hud', 'leonida.example.toml', 'LICENSE') {
    $from = Join-Path $OnlineRoot $d
    if (Test-Path -LiteralPath $from) { Copy-Into $from (Join-Path $deps "d3d12\$d") }
}
Compress-Archive -Path (Join-Path $deps 'd3d12') -DestinationPath (Join-Path $source 'darner-brokestar-deps.zip') -Force
Remove-Item -LiteralPath $deps -Recurse -Force

$version = (Get-Item "$out\Brokestar Launcher.exe").VersionInfo.ProductVersion
$notice = @"
Brokestar Launcher $version (Darner)

Engine
  Darner              darner\        git.gtahub.st/TrustNo1/Darner ($describe, $commit)   GPL-3.0   darner\LICENSE
                                     our changes, if any: source\darner-brokestar.patch
                                     the Leonida crates it builds from: source\darner-brokestar-deps.zip

Multiplayer
  brokestar-agent, brokestar-server, brokestar-master   online\   source\brokestar-online.patch

Third parties
  NVIDIA DLSS and Streamline runtime DLLs   NVIDIA's licences (streamline\*.license.txt)
  AMD FidelityFX (FSR 3 frame generation)   MIT   fidelityfx\
  MFG Unlocker                              MIT   github.com/dashdogy/MFG-Unlocker
  Microsoft WebView2                        WebView2-LICENSE.txt
  Xbox Series X / S photos                  Der. Bellemer, Newfiebluejay, Wikimedia Commons, CC BY 4.0
  NVIDIA and AMD logos                      trademarks of their owners, from Wikimedia Commons

No game files are included: the launcher asks for your own copy of the game.
"@
Set-Content -LiteralPath (Join-Path $out 'THIRD-PARTY.txt') -Value $notice -Encoding utf8

$size = (Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ("Release folder: {0} ({1:0} MB), Darner {2}" -f $out, $size, $describe)
if ($Zip) {
    $zipPath = "$out.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zipPath -CompressionLevel Optimal
    $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$zipPath.sha256" -Value "$sha  $(Split-Path $zipPath -Leaf)" -Encoding ascii
    Write-Host ("Zip: {0} ({1:0} MB)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB))
}
