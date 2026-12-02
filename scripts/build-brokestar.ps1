# Brokestar Launcher: builds the exe (the .NET Framework's own compiler, C# 5, nothing to install) and puts its
# library pages and WebView2 beside it.
#   scripts\build-brokestar.ps1 -OutputFolder D:\Claude\tmp-codex\fs-build\out
#   scripts\build-brokestar.ps1 -OutputFolder <dir> -Harness     also tools\harness\harness.exe (the settings check)
# The sources were recovered from the built exe on 2026-12-02 (ILSpy) after the original tree was deleted.
param(
    [Parameter(Mandatory)][string]$OutputFolder,
    [switch]$Harness
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out = (New-Item -ItemType Directory -Force $OutputFolder).FullName
$lib = Join-Path $repo 'lib'
$sources = @(Get-ChildItem (Join-Path $repo 'launcher') -Filter *.cs | ForEach-Object FullName)
$refs = @("-r:$lib\Microsoft.Web.WebView2.Core.dll", "-r:$lib\Microsoft.Web.WebView2.WinForms.dll",
    '-r:System.Drawing.dll', '-r:System.Windows.Forms.dll', '-r:System.Web.Extensions.dll', '-r:System.Management.dll', '-r:System.IO.Compression.dll', '-r:System.IO.Compression.FileSystem.dll')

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
Copy-Item -LiteralPath (Join-Path $repo 'launcher\library') -Destination $library -Recurse
Write-Host "Built: $out\Brokestar Launcher.exe"
