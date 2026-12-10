# Brokestar Launcher with Brokestar's LARP as its engine (2026-12-10): the launcher, larp.exe (LarpCity's LARP with
# the Brokestar multiplayer client built in) with LARP's own runtime files, and the multiplayer programs. Nothing of
# the game and no player's settings, saves or caches go in.
#   scripts\release-larp.ps1 -OutputFolder D:\Claude\release\Brokestar-Launcher-1.4 -Zip [-Setup]
# Layout (what Updater.cs puts beside the running launcher, file by file):
#   Brokestar Launcher.exe, library\, WebView2     the launcher (build-brokestar.ps1)
#   larp\larp.exe, BUILD-upstream.txt, D3D12\,     LARP (github.com/larpcity/larp, GPL-3.0) as built by us, and the
#     dlss\, fsr\, shader-replace\, *.ps1, DLLs    official release's files beside it (BUILD-upstream.txt names it)
#   online\brokestar-agent|server|master.exe       multiplayer
#   source\                                        our changes to LARP and the multiplayer sources (GPL)
# With -Setup also Brokestar-Launcher-<version>-Setup.exe beside the zip: the same files in an installer (tools\setup).
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    # Where larp\ is taken from: the installed package (build.ps1 -Game puts our larp.exe there).
    [string]$LarpFolder = 'D:\Brokestar\launcher\larp',
    # The LARP fork (branch brokestar) and the release tag it is built on.
    [string]$LarpSource = 'D:\Brokestar\src\larp',
    [string]$Src = 'D:\Brokestar\src',
    [switch]$Zip,
    [switch]$Setup
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
foreach ($p in (Join-Path $LarpFolder 'larp.exe'), (Join-Path $LarpFolder 'BUILD-upstream.txt'), (Join-Path $Src 'target\diag\brokestar-agent.exe')) {
    if (-not (Test-Path -LiteralPath $p)) { throw "missing: $p" }
}
if (Test-Path -LiteralPath $OutputFolder) { Remove-Item -LiteralPath $OutputFolder -Recurse -Force }
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName
$utf8 = New-Object Text.UTF8Encoding($false)

& (Join-Path $PSScriptRoot 'build-brokestar.ps1') -OutputFolder $out | Out-Null

# LARP: everything the official release ships beside larp.exe, and our larp.exe; not the player's controls.ini, not
# the older exes the installs keep (*.old*.exe), not the official exe kept for comparison.
$larp = Join-Path $out 'larp'
New-Item -ItemType Directory -Force $larp | Out-Null
Get-ChildItem -LiteralPath $LarpFolder | Where-Object {
    $n = $_.Name
    -not ($n -like '*.old*' -or $n -like 'larp-upstream-*' -or $n -eq 'controls.ini' -or $n -like '*.log')
} | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $larp -Recurse -Force }

# Multiplayer programs.
New-Item -ItemType Directory -Force (Join-Path $out 'online') | Out-Null
foreach ($f in 'brokestar-agent.exe', 'brokestar-server.exe', 'brokestar-master.exe') {
    $from = Join-Path $Src "target\diag\$f"
    if (Test-Path -LiteralPath $from) { Copy-Item -LiteralPath $from -Destination (Join-Path $out "online\$f") -Force }
}

# Sources (GPL): our changes to LARP against the release tag it is built on, and the multiplayer sources as built.
$source = Join-Path $out 'source'
New-Item -ItemType Directory -Force $source | Out-Null
$tag = (git -C $LarpSource describe --tags --abbrev=0).Trim()
$commit = (git -C $LarpSource rev-parse --short HEAD).Trim()
$patch = git -C $LarpSource diff $tag
if ($LASTEXITCODE -ne 0) { throw 'git diff (LARP) failed' }
foreach ($f in (git -C $LarpSource ls-files --others --exclude-standard -- crates apps)) { $patch += @(git -C $LarpSource diff --no-index -- /dev/null $f) }
[IO.File]::WriteAllText((Join-Path $source 'larp-brokestar.patch'), (($patch -join "`n") + "`n"), $utf8)
$stage = Join-Path $env:TEMP ('brokestar-src-' + [Guid]::NewGuid().ToString('N'))
foreach ($d in 'client', 'crates', 'apps', 'vendor\leonida\crates', 'Cargo.toml', 'Cargo.lock') {
    $from = Join-Path $Src $d
    if (-not (Test-Path -LiteralPath $from)) { continue }
    $to = Join-Path $stage $d
    New-Item -ItemType Directory -Force (Split-Path $to) | Out-Null
    if ((Get-Item -LiteralPath $from).PSIsContainer) {
        robocopy $from $to /E /XD target .git /XF *.before* *.old* *.log /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy failed: $from" }
    } else { Copy-Item -LiteralPath $from -Destination $to -Force }
}
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath (Join-Path $source 'brokestar-multiplayer-src.zip') -Force
Remove-Item -LiteralPath $stage -Recurse -Force
$global:LASTEXITCODE = 0

$version = (Get-Item "$out\Brokestar Launcher.exe").VersionInfo.ProductVersion
$larpBuild = (Get-Content -LiteralPath (Join-Path $larp 'BUILD-upstream.txt') -TotalCount 1).Trim()
$notice = @"
Brokestar Launcher $version

Engine
  LARP                larp\     github.com/larpcity/larp ($larpBuild; ours: $tag + $commit)   GPL-3.0   larp\LICENSE
                                our changes: source\larp-brokestar.patch

Multiplayer
  brokestar-agent, brokestar-server, brokestar-master, and the client inside larp.exe
                                online\   source\brokestar-multiplayer-src.zip

Third parties
  NVIDIA DLSS and AMD FSR runtime files      their owners' licences   larp\dlss\, larp\fsr\
  Microsoft WebView2                         WebView2-LICENSE.txt

No game files are included: the launcher asks for your own copy of the game.
"@
Set-Content -LiteralPath (Join-Path $out 'THIRD-PARTY.txt') -Value $notice -Encoding utf8
Write-Host "Release folder: $out (Brokestar Launcher $version, $larpBuild)"

if ($Zip -or $Setup) {
    $zipPath = "$out.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
    Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host ("Zip: {0} ({1:0} MB)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB))
    $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$zipPath.sha256" -Value "$sha  $(Split-Path $zipPath -Leaf)" -Encoding ascii
    if (-not (Split-Path $zipPath -Leaf).StartsWith('Brokestar-Launcher')) {
        Write-Warning 'The launcher updates only from a zip named Brokestar-Launcher-*.zip.'
    }
}
if ($Setup) {
    $setupExe = Join-Path (Split-Path $out) ("Brokestar-Launcher-$version-Setup.exe")
    & (Join-Path $repo 'tools\setup\build-setup.ps1') -Zip "$out.zip" -Version $version -Output $setupExe
    if ($LASTEXITCODE -ne 0) { throw 'the installer failed to build' }
    Write-Host ("Setup: {0} ({1:0} MB)" -f $setupExe, ((Get-Item $setupExe).Length / 1MB))
}
