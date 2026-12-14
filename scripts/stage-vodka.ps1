# Windows VODKA payload. Copy only listed dependencies and shaders from this build.
param(
    [Parameter(Mandatory)][string]$Source,
    [Parameter(Mandatory)][string]$Exe,
    [Parameter(Mandatory)][string]$RuntimeFolder,
    [Parameter(Mandatory)][string]$Destination
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath $Source).Path
$out = [IO.Directory]::CreateDirectory($Destination).FullName
function Copy-Component([string]$Path, [string]$Name) {
    $target = Join-Path $out $Name
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
    Copy-Item -LiteralPath $Path -Destination $target -Force
}
$binary = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Exe)))
if (-not $binary.Contains('VODKA-BUILD-ID:') -or -not $binary.Contains('Brokestar could not initialize multiplayer')) {
    throw 'Build the multiplayer VODKA executable before staging.'
}

# The upstream helper verifies hashes and Authenticode. No network access is
# needed for a populated cache. Never copy a user-controlled runtime tree.
& (Join-Path $repo 'scripts\get-runtimes.ps1') -Destination $RuntimeFolder -Components D3D12,DLSS,DLSSRR,FSR,Streamline,SDL3
$runtime = @(
    'vcruntime140.dll','vcruntime140_1.dll','msvcp140.dll','SDL3.dll','sdl3-license.txt',
    'D3D12\D3D12Core.dll','D3D12\LICENSE.txt','D3D12\LICENSE-CODE.txt',
    'dlss\nvngx_dlss.dll','dlss\nvngx_dlssd.dll','dlss\LICENSE.txt',
    'fsr\amd_fidelityfx_loader_dx12.dll','fsr\amd_fidelityfx_upscaler_dx12.dll','fsr\amd_fidelityfx_framegeneration_dx12.dll','fsr\LICENSE.md',
    'streamline\sl.interposer.dll','streamline\sl.common.dll','streamline\sl.dlss_g.dll','streamline\sl.reflex.dll',
    'streamline\sl.pcl.dll','streamline\nvngx_dlssg.dll','streamline\license.txt','streamline\3rd-party-licenses.md',
    'streamline\nvngx_dlss.license.txt','streamline\reflex.license.txt'
)
foreach ($file in $runtime) { Copy-Component (Join-Path $RuntimeFolder $file) $file }
Copy-Component (Join-Path $repo 'LICENSE') 'LICENSE'
Copy-Component (Join-Path $repo 'crates\larp-gpu\d3d12ma\LICENSE.txt') 'licenses\D3D12MA-LICENSE.txt'
Copy-Component (Join-Path $repo 'crates\larp-gpu\d3d12ma\NOTICES.txt') 'licenses\D3D12MA-NOTICES.txt'
Copy-Component (Join-Path $repo 'crates\larp-ultrawide\CREDITS.txt') 'licenses\VI-Ultrawide-CREDITS.txt'

# Shader selection and freshness checks adapted from VODKA v0.7.2 scripts/build-release.ps1 (GPL-3.0).
# build.rs writes shader output below the checkout, independent of CARGO_TARGET_DIR.
$shaderSource = Join-Path $repo 'shaders\replace'
$shaderOutput = Join-Path $repo 'target\shader-replace'
# Exclude shaders listed in RETIRED (crates/larp-gpu/src/retired_shaders.rs) so clean installs
# do not ship retired replacements or log "is retired" lines on boot (#227).
$shaderReplaceRs = Get-Content -Raw -LiteralPath (Join-Path $repo 'crates\larp-gpu\src\retired_shaders.rs')
# Fail closed if the Rust format changes, even if some entries still look valid.
$retiredBlocks = [regex]::Matches(($shaderReplaceRs -replace '(?m)//.*$', ''),
    '(?ms)^[ \t]*const RETIRED:\s*&\[&str\]\s*=\s*&\[(.*?)\];')
if ($retiredBlocks.Count -ne 1) { throw 'Expected one RETIRED shader list in retired_shaders.rs.' }
$retiredBlock = $retiredBlocks[0].Groups[1].Value.Trim() -replace ',$', ''
$retiredShaders = foreach ($entry in $retiredBlock.Split(',')) {
    if ($entry.Trim() -cnotmatch '^"([0-9a-f]{16}\.(?:compute|pixel|vertex|mesh))"$') {
        throw "Invalid or empty RETIRED shader entry in retired_shaders.rs: '$entry'."
    }
    $Matches[1]
}
$latestInclude = Get-ChildItem -LiteralPath (Join-Path $repo 'shaders') -File -Recurse |
    Where-Object Extension -In '.hlsli', '.h' |
    Sort-Object LastWriteTimeUtc -Descending |
    Select-Object -First 1
$sources = @(Get-ChildItem -LiteralPath $shaderSource -File |
    Where-Object Extension -In '.hlsl', '.views', '.interface', '.cbvs', '.srvs', '.tsrvs', '.tuavs' |
    Where-Object {
        $stem = [IO.Path]::GetFileNameWithoutExtension($_.Name).ToLowerInvariant()
        $retiredShaders -notcontains $stem
    })
if (-not ($sources | Where-Object Extension -EQ '.hlsl')) { throw 'No replacement shader sources found.' }

function Get-ShaderOutput([IO.FileInfo]$inputShader, [string]$name) {
    $path = Join-Path $shaderOutput $name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing shader output '$path'." }
    $output = Get-Item -LiteralPath $path
    if ($inputShader.Extension -eq '.hlsl') {
        if ($output.Length -lt 32 -or $output.LastWriteTimeUtc -lt $inputShader.LastWriteTimeUtc -or
            ($latestInclude -and $output.LastWriteTimeUtc -lt $latestInclude.LastWriteTimeUtc)) {
            throw "Shader output '$path' is incomplete or stale. Rebuild before packaging."
        }
    } elseif ((Get-FileHash -LiteralPath $path).Hash -ne (Get-FileHash -LiteralPath $inputShader.FullName).Hash) {
        throw "Shader metadata '$path' differs from its source. Rebuild before packaging."
    }
    $output
}

# Only this compute shader has an unoptimized Blackwell variant. Keep the
# relative paths explicit so an old or unrelated output cannot enter the ZIP.
$shadowName = '191ecaed66eea3b1.compute.dxil'
$shaderFiles = [ordered]@{}
foreach ($inputShader in $sources) {
    $name = if ($inputShader.Extension -eq '.hlsl') {
        [IO.Path]::ChangeExtension($inputShader.Name, '.dxil')
    } else {
        $inputShader.Name
    }
    $shaderFiles[$name] = Get-ShaderOutput $inputShader $name
    if ($name -eq $shadowName) {
        $odName = "nvidia-od/$shadowName"
        $od = Get-ShaderOutput $inputShader $odName
        if ((Get-FileHash -LiteralPath $od.FullName).Hash -eq (Get-FileHash -LiteralPath $shaderFiles[$name].FullName).Hash) {
            throw "Blackwell shader '$odName' is identical to the optimized shader. Rebuild before packaging."
        }
        $shaderFiles[$odName] = $od
    }
}
# The multiplayer fork does not modify shader sources. Pin the complete
# upstream shader set: the compiler and checkout line endings vary by host.
$archive = Join-Path $RuntimeFolder 'vodka-win64-0.7.2.zip'
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/skuza-oss/vodka/releases/download/v0.7.2/vodka-win64.zip' -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ine '1409b689d96a380bb0b36298226e581eb538212732ccae8a753325f211e23760') {
    throw 'Unexpected upstream VODKA 0.7.2 archive.'
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$bundle = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach ($key in $shaderFiles.Keys) {
        $entry = $bundle.GetEntry("shader-replace/$key")
        if (-not $entry) { throw "Missing upstream shader: $key" }
        $dest = Join-Path $out "shader-replace\$key"
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $dest))
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$dest,$false)
    }
} finally { $bundle.Dispose() }
$commit = (& git -C $repo rev-parse --short HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify VODKA source revision.' }
Set-Content -LiteralPath (Join-Path $out 'BUILD-upstream.txt') -Encoding ascii -Value @(
    "VODKA v0.7.2 (Brokestar $commit)",
    'https://github.com/skuza-oss/vodka/releases/tag/v0.7.2',
    'Brokestar changes against v0.7.2: ../source/vodka-brokestar.patch'
)
Copy-Component $Exe 'vodka.exe'
