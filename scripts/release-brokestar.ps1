# Brokestar Launcher, a release: the launcher with its two engines and the shared DLSS / FSR / MFG pack beside it,
# ready to unpack anywhere. Nothing of the game and no player's settings go in.
#   scripts\release-brokestar.ps1 -OutputFolder D:\Claude\release\Brokestar-Launcher-1.1 -Zip
# Layout:
#   Brokestar Launcher.exe, library\, WebView2     the launcher (build-brokestar.ps1)
#   leonida\d3d12\                                 Leonida Continued (the default): its start scripts, its exe
#   sandbar\victory.exe                            VIctory-SandBar
#   streamline\ fidelityfx\ mfg-unlocker\          NVIDIA Streamline + DLSS, AMD FSR 3 frame generation, MFG Unlocker
#   source\leonida-brokestar.patch                 our changes to Leonida Continued (GPL)
#   data\                                          made on the first start: saves (shared), each engine's cache
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    # Where the shared pack (streamline\, fidelityfx\, mfg-unlocker\) is taken from: an earlier release.
    [string]$PackFolder = 'D:\Claude\release\Brokestar-Launcher-1.0',
    # Leonida Continued's d3d12 folder (a mandy checkout with target\diag built with DLSS).
    [string]$LeonidaRoot = 'D:\mandy-src\d3d12',
    [string]$SandBarExe = 'D:\sandbar-build\release\victory.exe',
    [string]$SandBarSource = 'D:\sandbar-src',
    [switch]$Zip
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
if (Test-Path -LiteralPath $OutputFolder) { Remove-Item -LiteralPath $OutputFolder -Recurse -Force }
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName

& (Join-Path $PSScriptRoot 'build-brokestar.ps1') -OutputFolder $out | Out-Null

function Copy-Into([string]$from, [string]$to) {
    New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
    Copy-Item -LiteralPath $from -Destination $to -Force -Recurse
}

# The shared pack: only the files that ship (no logs or state the tools write beside themselves).
foreach ($f in 'streamline\*.dll', 'streamline\*.txt', 'fidelityfx\*.dll', 'fidelityfx\*.md', 'mfg-unlocker\MFGUnlocker.dll') {
    $dir = Join-Path $out (Split-Path $f)
    New-Item -ItemType Directory -Force $dir | Out-Null
    Copy-Item (Join-Path $PackFolder $f) $dir -Force
}

# Leonida Continued: what its start script reads, and its exe (built-with.txt says it has DLSS).
$leonida = Join-Path $out 'leonida\d3d12'
foreach ($f in 'LICENSE', 'README.md', 'leonida.example.toml', 'Get-D3D12.cmd', 'Get-NVIDIA-DLSS.cmd') {
    if (Test-Path (Join-Path $LeonidaRoot $f)) { Copy-Into (Join-Path $LeonidaRoot $f) (Join-Path $leonida $f) }
}
New-Item -ItemType Directory -Force (Join-Path $leonida 'scripts') | Out-Null
Copy-Item (Join-Path $LeonidaRoot 'scripts\*.ps1'), (Join-Path $LeonidaRoot 'scripts\*.txt') (Join-Path $leonida 'scripts') -Force
# Multiplayer (brokestar-mp): the network agent leonida.exe starts, and the server the launcher's Host starts.
foreach ($f in 'leonida.exe', 'built-with.txt', 'brokestar-agent.exe', 'brokestar-server.exe', 'brokestar-master.exe') { Copy-Into (Join-Path $LeonidaRoot "target\diag\$f") (Join-Path $leonida "target\diag\$f") }
Copy-Into (Join-Path $repo 'launcher\game.ico') (Join-Path $leonida 'target\diag\game.ico')
$tools = Join-Path (Split-Path $LeonidaRoot) 'tools\prompt_glyph_movies.py'
if (Test-Path $tools) { Copy-Into $tools (Join-Path $out 'leonida\tools\prompt_glyph_movies.py') }

# VIctory-SandBar.
Copy-Into $SandBarExe (Join-Path $out 'sandbar\victory.exe')
if (Test-Path (Join-Path $SandBarSource 'LICENSE')) { Copy-Into (Join-Path $SandBarSource 'LICENSE') (Join-Path $out 'sandbar\LICENSE') }

# Our changes to Leonida Continued (GPL: the source of what ships), against the commit THIRD-PARTY.txt names.
$mandy = Split-Path $LeonidaRoot
New-Item -ItemType Directory -Force (Join-Path $out 'source') | Out-Null
$patch = git -C $mandy diff HEAD
if ($LASTEXITCODE -ne 0) { throw 'git diff failed' }
# Files of ours that are new to Leonida (the multiplayer crates) are not in `git diff HEAD`: added as new files.
$new = git -C $mandy ls-files --others --exclude-standard -- d3d12/crates d3d12/apps
foreach ($f in $new) { $patch += @(git -C $mandy diff --no-index -- /dev/null $f) }
[IO.File]::WriteAllText((Join-Path $out 'source\leonida-brokestar.patch'), (($patch -join "`n") + "`n"), (New-Object Text.UTF8Encoding($false)))

$commit = { param($dir) try { (git -C $dir rev-parse --short HEAD 2>$null) } catch { '' } }
$version = (Get-Item "$out\Brokestar Launcher.exe").VersionInfo.ProductVersion
$notice = @"
Brokestar Launcher $version

Engines
  Leonida Continued   leonida\d3d12   github.com/ProjectLeonida/mandy ($(& $commit $mandy) + Brokestar patches)   GPL-3.0   leonida\d3d12\LICENSE
  VIctory-SandBar     sandbar         github.com/SandBar-developer/VIctory-SandBar ($(& $commit $SandBarSource))   GPL-3.0   sandbar\LICENSE

Third parties
  NVIDIA DLSS and Streamline runtime DLLs   NVIDIA's licences (streamline\*.license.txt)
  AMD FidelityFX (FSR 3 frame generation)   MIT   fidelityfx\
  MFG Unlocker                              MIT   github.com/dashdogy/MFG-Unlocker
  Microsoft WebView2                        WebView2-LICENSE.txt
  Xbox Series X / S photos                  Der. Bellemer, Newfiebluejay, Wikimedia Commons, CC BY 4.0
  NVIDIA and AMD logos                      trademarks of their owners, from Wikimedia Commons

Our changes to Leonida Continued: source\leonida-brokestar.patch (against the commit above).
No game files are included: the launcher asks for your own copy of the game.
"@
Set-Content -LiteralPath (Join-Path $out 'THIRD-PARTY.txt') -Value $notice -Encoding utf8

$size = (Get-ChildItem $out -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ("Release folder: {0} ({1:0} MB)" -f $out, $size)
if ($Zip) {
    $zipPath = "$out.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host ("Zip: {0} ({1:0} MB)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB))

    # For the launchers out there (Updater.cs): a GitHub release tagged v<version> with this zip attached. Its
    # SHA-256 goes in the notes too, for the launcher to check the download against (GitHub gives one as well).
    $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$zipPath.sha256" -Value "$sha  $(Split-Path $zipPath -Leaf)" -Encoding ascii
    $notes = @"
Brokestar Launcher $version

(what is new)

SHA-256: $sha
"@
    Set-Content -LiteralPath "$out-notes.md" -Value $notes -Encoding utf8
    if (-not (Split-Path $zipPath -Leaf).StartsWith('Brokestar-Launcher')) {
        Write-Warning 'The launcher updates only from a zip named Brokestar-Launcher-*.zip.'
    }
    Write-Host "Publish: a GitHub release tagged v$version, $(Split-Path $zipPath -Leaf) attached, the notes from $out-notes.md"
}
