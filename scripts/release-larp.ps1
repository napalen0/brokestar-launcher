# Brokestar Launcher with Brokestar's LARP as its engine (2026-12-10): the launcher, larp.exe (LarpCity's LARP with
# the Brokestar multiplayer client built in) with LARP's own runtime files, and the connection to servers. Nothing of
# the game and no player's settings, saves or caches go in.
#   scripts\release-larp.ps1 -OutputFolder D:\Claude\release\Brokestar-Launcher-1.4 -Zip [-Setup]
# Layout (what Updater.cs puts beside the running launcher, file by file):
#   Brokestar Launcher.exe, library\, WebView2     the launcher (build-brokestar.ps1)
#   larp\larp.exe, BUILD-upstream.txt, D3D12\,     LARP (github.com/larpcity/larp, GPL-3.0) as built by us, and the
#     dlss\, fsr\, shader-replace\, *.ps1, DLLs    official release's files beside it (BUILD-upstream.txt names it)
#   online\brokestar-agent.exe                     the connection to Brokestar servers
#   source\larp-brokestar.patch                    our changes to LARP (GPL)
# The multiplayer server, its sources and the client's reference live in Brokestar's own repository, not here
# (2026-12-10, the user): the launcher ships the game build and the connection to servers.
# With -Setup also Brokestar-Launcher-<version>-Setup.exe beside the zip: the same files in an installer (tools\setup).
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    # Where larp\ is taken from: the installed package (build.ps1 -Game puts our larp.exe there).
    [string]$LarpFolder = 'D:\Brokestar\launcher\larp',
    [string]$LarpExe,
    [string]$AgentExe,
    # The LARP fork (branch brokestar) and the release tag it is built on.
    [string]$LarpSource = 'D:\Brokestar\src\larp',
    [string]$Src = 'D:\Brokestar\src',
    [switch]$Zip,
    [switch]$Setup
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
if (-not $LarpExe) { $LarpExe = Join-Path $LarpFolder 'larp.exe' }
if (-not $AgentExe) { $AgentExe = Join-Path $Src 'target\diag\brokestar-agent.exe' }
foreach ($p in $LarpExe, $AgentExe, (Join-Path $LarpFolder 'BUILD-upstream.txt')) {
    if (-not (Test-Path -LiteralPath $p)) { throw "missing: $p" }
}
if ((Test-Path -LiteralPath $OutputFolder) -and (Get-ChildItem -LiteralPath $OutputFolder -Force)) { throw "Choose an empty release directory: $OutputFolder" }
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName
$utf8 = New-Object Text.UTF8Encoding($false)

& (Join-Path $PSScriptRoot 'build-brokestar.ps1') -OutputFolder $out | Out-Null

# LARP: everything the official release ships beside larp.exe, and our larp.exe; not the player's controls.ini, not
# the older exes the installs keep (*.old*.exe), not the official exe kept for comparison.
$larp = Join-Path $out 'larp'
New-Item -ItemType Directory -Force $larp | Out-Null
Get-ChildItem -LiteralPath $LarpFolder | Where-Object {
    $n = $_.Name
    -not ($n -like '*.old*' -or $n -like 'larp-upstream-*' -or $n -eq 'larp.exe' -or $n -eq 'controls.ini' -or $n -like '*.log')
} | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $larp -Recurse -Force }
Copy-Item -LiteralPath $LarpExe -Destination (Join-Path $larp 'larp.exe')

# The connection to servers.
New-Item -ItemType Directory -Force (Join-Path $out 'online') | Out-Null
Copy-Item -LiteralPath $AgentExe -Destination (Join-Path $out 'online\brokestar-agent.exe') -Force

# Sources (GPL): our changes to LARP against the release tag it is built on.
$source = Join-Path $out 'source'
New-Item -ItemType Directory -Force $source | Out-Null
$tag = (git -C $LarpSource describe --tags --abbrev=0).Trim()
$commit = (git -C $LarpSource rev-parse --short HEAD).Trim()
$patchFile = Join-Path $source 'larp-brokestar.patch'
git -C $LarpSource diff --binary "--output=$patchFile" $tag
if ($LASTEXITCODE -ne 0) { throw 'git diff (LARP) failed' }
foreach ($f in (git -C $LarpSource ls-files --others --exclude-standard -- crates apps)) {
    $fragment = Join-Path $source 'fragment.tmp'
    git -C $LarpSource diff --no-index --binary "--output=$fragment" -- /dev/null $f
    if ($LASTEXITCODE -ne 1) { throw "Cannot include LARP source: $f" }
    $stream = [IO.File]::Open($patchFile, [IO.FileMode]::Append)
    try { $bytes = [IO.File]::ReadAllBytes($fragment); $stream.Write($bytes, 0, $bytes.Length) }
    finally { $stream.Dispose(); Remove-Item -LiteralPath $fragment }
}
$global:LASTEXITCODE = 0

$version = (Get-Item "$out\Brokestar Launcher.exe").VersionInfo.ProductVersion
$larpBuild = (Get-Content -LiteralPath (Join-Path $larp 'BUILD-upstream.txt') -TotalCount 1).Trim()
$notice = @"
Brokestar Launcher $version

Engine
  LARP                larp\     github.com/larpcity/larp ($larpBuild; ours: $tag + $commit)   GPL-3.0   larp\LICENSE
                                our changes: source\larp-brokestar.patch

Multiplayer
  brokestar-agent (online\) and the Brokestar client built into larp.exe. The client's source is given on request
  (an issue at github.com/napalen0/brokestar-launcher) and will be published in Brokestar's server repository.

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
