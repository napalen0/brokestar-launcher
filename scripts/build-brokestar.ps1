# Brokestar Launcher: builds the exe (the .NET Framework's own compiler, C# 5, nothing to install) and puts its
# library pages and WebView2 beside it.
#   scripts\build-brokestar.ps1 -OutputFolder D:\Claude\tmp-codex\fs-build\out
#   scripts\build-brokestar.ps1 -OutputFolder <dir> -Harness     also tools\harness\harness.exe (the settings check)
#   scripts\build-brokestar.ps1 -OutputFolder <dir> -PackFolder <a release folder>
#       also the shared pack beside the exe (streamline, fidelityfx, mfg-unlocker), as the release puts it: without it
#       the launcher finds no frame generation on cards without native DLSS-G and saves it as off (2026-12-03).
# The sources were recovered from the built exe on 2026-12-02 (ILSpy) after the original tree was deleted.
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    [switch]$Harness,
    [string]$PackFolder
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName
$lib = Join-Path $repo 'lib'
$sources = @(Get-ChildItem (Join-Path $repo 'launcher') -Filter *.cs | ForEach-Object FullName)
$refs = @("-r:$lib\Microsoft.Web.WebView2.Core.dll", "-r:$lib\Microsoft.Web.WebView2.WinForms.dll",
    '-r:System.Drawing.dll', '-r:System.Windows.Forms.dll', '-r:System.Web.Extensions.dll', '-r:System.Management.dll', '-r:System.IO.Compression.dll', '-r:System.IO.Compression.FileSystem.dll', '-r:System.Security.dll')

& $csc -nologo -optimize+ -define:BROKESTAR -target:winexe -platform:x64 "-win32icon:$repo\launcher\app.ico" `
    "-out:$out\Brokestar Launcher.exe" @refs @sources
if ($LASTEXITCODE -ne 0) { throw "csc failed ($LASTEXITCODE)" }

if ($Harness) {
    $h = Join-Path $repo 'tools\harness'
    $hsrc = @($sources | Where-Object { (Split-Path $_ -Leaf) -ne 'Program.cs' }) + @(Get-ChildItem $h -Filter *.cs | ForEach-Object FullName)
    & $csc -nologo -define:BROKESTAR -target:exe -platform:x64 -main:Foxhound.Harness "-out:$out\harness.exe" @refs @hsrc
    if ($LASTEXITCODE -ne 0) { throw "csc (harness) failed ($LASTEXITCODE)" }
}

Copy-Item "$lib\Microsoft.Web.WebView2.Core.dll", "$lib\Microsoft.Web.WebView2.WinForms.dll", "$lib\WebView2Loader.dll", "$lib\WebView2-LICENSE.txt" $out -Force
Copy-Item "$repo\launcher\game.ico" $out -Force
$library = Join-Path $out 'library'
if (Test-Path -LiteralPath $library) { Remove-Item -LiteralPath $library -Recurse -Force }
New-Item -ItemType Directory -Force $library | Out-Null
$librarySource = (Get-Item -LiteralPath (Join-Path $repo 'launcher\library')).FullName
foreach ($file in (Get-ChildItem -LiteralPath $librarySource -File -Recurse -Exclude '*.before-*','*.bak','*.orig','*~')) {
    $to = Join-Path $library $file.FullName.Substring($librarySource.Length + 1)
    [IO.Directory]::CreateDirectory((Split-Path $to)) | Out-Null
    Copy-Item -LiteralPath $file.FullName -Destination $to
}
if ($PackFolder) {
    foreach ($f in 'streamline\*.dll', 'streamline\*.txt', 'fidelityfx\*.dll', 'fidelityfx\*.md', 'mfg-unlocker\MFGUnlocker.dll') {
        $dir = Join-Path $out (Split-Path $f)
        New-Item -ItemType Directory -Force $dir | Out-Null
        Copy-Item (Join-Path $PackFolder $f) $dir -Force
    }
}
Write-Host "Built: $out\Brokestar Launcher.exe"
