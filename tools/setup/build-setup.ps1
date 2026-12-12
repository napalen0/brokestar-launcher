# The installer exe: Setup.cs with the release zip inside it (resource payload.zip), the launcher's icon, and the
# release's version. Called by release-vodka.ps1 -Setup.
#   tools\setup\build-setup.ps1 -Zip <release zip> -Version 1.4 -Output <...-Setup.exe>
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][string]$Version,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$info = Join-Path $env:TEMP ('brokestar-setup-version-' + [Guid]::NewGuid().ToString('N') + '.cs')
$numeric = ($Version -replace '[^0-9.]', '')
while (($numeric.Split('.')).Count -lt 4) { $numeric += '.0' }
Set-Content -LiteralPath $info -Encoding utf8 -Value @"
[assembly: System.Reflection.AssemblyInformationalVersion("$Version")]
[assembly: System.Reflection.AssemblyFileVersion("$numeric")]
[assembly: System.Reflection.AssemblyVersion("$numeric")]
"@
& $csc -nologo -optimize+ -target:winexe -platform:anycpu "-win32icon:$repo\launcher\app.ico" "-resource:$Zip,payload.zip" `
    -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll `
    "-out:$Output" (Join-Path $PSScriptRoot 'Setup.cs') $info
$code = $LASTEXITCODE
Remove-Item -LiteralPath $info -Force
if ($code -ne 0) { throw "csc failed ($code)" }
