# Package the Windows launcher with the VODKA multiplayer build. No game/user folders.
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    [string]$Src = (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent),
    [string]$RuntimeFolder,
    [string]$AgentExe,
    [string]$RuntimeExe,
    [switch]$Zip,
    [switch]$Setup
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$vodka = Join-Path $Src 'vodka'
if (-not $RuntimeFolder) { $RuntimeFolder = Join-Path $Src 'work\vodka-runtimes-0.7.0' }
if (-not $RuntimeExe) { $RuntimeExe = Join-Path $vodka 'target\release\vodka.exe' }
if (-not $AgentExe) { $AgentExe = Join-Path $Src 'target\release\brokestar-agent.exe' }
if ($Setup -and -not $Zip) { throw 'Setup requires -Zip.' }
if (-not (Test-Path -LiteralPath $AgentExe -PathType Leaf)) { throw "Missing agent: $AgentExe" }
if ((Test-Path -LiteralPath $OutputFolder) -and (Get-ChildItem -LiteralPath $OutputFolder -Force)) { throw "Choose an empty release directory: $OutputFolder" }
$tag = 'v0.7.0'
# Pin the upstream commit so a clone of our fork needs no upstream tags.
$baseline = 'ad61e45734ef790fe2de3f16e425eb566e48fc2d'
git -C $vodka merge-base --is-ancestor $baseline HEAD
if ($LASTEXITCODE -ne 0) { throw 'Expected a VODKA 0.7.0 checkout.' }
$pending = git -C $vodka status --porcelain -- Cargo.toml Cargo.lock crates apps shaders
if ($LASTEXITCODE -ne 0 -or $pending) { throw "Commit runtime changes before packaging: $pending" }
$out = [IO.Directory]::CreateDirectory($OutputFolder).FullName
& (Join-Path $PSScriptRoot 'build-brokestar.ps1') -OutputFolder $out
$version = (Get-Item "$out\Brokestar Launcher.exe").VersionInfo.ProductVersion
if ($Zip -and (Split-Path $out -Leaf) -cne "Brokestar-Launcher-$version") {
    throw "Output folder for a ZIP must be named Brokestar-Launcher-$version to match the executable."
}
& (Join-Path $PSScriptRoot 'stage-vodka.ps1') -Source $vodka -Exe $RuntimeExe -Destination (Join-Path $out 'vodka') -RuntimeFolder $RuntimeFolder
[void][IO.Directory]::CreateDirectory((Join-Path $out 'online'))
Copy-Item -LiteralPath $AgentExe -Destination (Join-Path $out 'online\brokestar-agent.exe')
$source = [IO.Directory]::CreateDirectory((Join-Path $out 'source')).FullName
$patchFile = Join-Path $source 'vodka-brokestar.patch'
git -C $vodka diff --no-ext-diff --no-textconv --no-renames --src-prefix=a/ --dst-prefix=b/ --binary "--output=$patchFile" $baseline HEAD -- Cargo.toml Cargo.lock crates apps shaders
if ($LASTEXITCODE -ne 0 -or (Get-Item $patchFile).Length -eq 0) { throw 'Cannot package VODKA changes.' }
$engine = Get-Content -LiteralPath (Join-Path $out 'vodka\BUILD-upstream.txt') -TotalCount 1
$notice = @"
Brokestar Launcher $version

$engine
  Based on https://github.com/skuza-oss/vodka/releases/tag/$tag (GPL-3.0, vodka\LICENSE)
  Runtime modifications: source\vodka-brokestar.patch
  Credits: vodka\licenses, https://github.com/skuza-oss/vodka/blob/$tag/CHANGELOG.md

Multiplayer
  brokestar-agent (online\) and the Brokestar client built into vodka.exe. The client's source is given on request
  (an issue at github.com/napalen0/brokestar-launcher).

Third parties
  NVIDIA DLSS and Streamline, AMD FidelityFX: vodka\dlss, vodka\streamline, vodka\fsr
  Microsoft Direct3D 12: vodka\D3D12
  SDL3: vodka\sdl3-license.txt
  Microsoft WebView2: WebView2-LICENSE.txt

No game files are included: the launcher asks for your own copy of the game.
"@
Set-Content -LiteralPath (Join-Path $out 'THIRD-PARTY.txt') -Value $notice -Encoding utf8
Write-Host "Release: $version ($engine)"

# Python 3.10+ and Git. Inspect the complete staging tree (including hidden
# files) and the actual archive before it can feed checksums or Setup.
$check = Join-Path $PSScriptRoot 'check-vodka-release.py'
& python -I -B $check $out --isolated
if ($LASTEXITCODE -ne 0) { throw 'Launcher stage failed the release audit.' }

if ($Zip -or $Setup) {
    $zipPath = "$out.zip"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $candidate = "$zipPath.$([Guid]::NewGuid().ToString('N')).partial"
    try {
        [IO.Compression.ZipFile]::CreateFromDirectory($out, $candidate, [IO.Compression.CompressionLevel]::Optimal, $false)
        & python -I -B $check $out --isolated --zip $candidate
        if ($LASTEXITCODE -ne 0) { throw 'Launcher ZIP failed the release audit.' }
        Move-Item -LiteralPath $candidate -Destination $zipPath -Force
    } finally {
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { Remove-Item -LiteralPath $candidate -Force }
    }
    Write-Host ("Zip: {0} ({1:0} MB)" -f $zipPath, ((Get-Item $zipPath).Length / 1MB))
    $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $zipPath).Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$zipPath.sha256" -Value "$sha  $(Split-Path $zipPath -Leaf)" -Encoding ascii
}
if ($Setup) {
    $setupExe = Join-Path (Split-Path $out) ("Brokestar-Launcher-$version-Setup.exe")
    & (Join-Path $repo 'tools\setup\build-setup.ps1') -Zip "$out.zip" -Version $version -Output $setupExe
    if ($LASTEXITCODE -ne 0) { throw 'the installer failed to build' }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setupExe))
    $payload = $assembly.GetManifestResourceStream('payload.zip')
    if (-not $payload) { throw 'Setup payload missing.' }
    try {
        if ((Get-FileHash -InputStream $payload -Algorithm SHA256).Hash -ine $sha) {
            throw 'Unexpected installer payload.'
        }
    } finally { $payload.Dispose() }
    Write-Host ("Setup: {0} ({1:0} MB)" -f $setupExe, ((Get-Item $setupExe).Length / 1MB))
}
