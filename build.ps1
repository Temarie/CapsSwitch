# Builds dist\CapsSwitch.exe with the C# compiler that ships with .NET Framework 4.x.
# No external dependencies and no Visual Studio are required.

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcDir = Join-Path $root 'src'
$distDir = Join-Path $root 'dist'

$csc = $null
$candidates = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
foreach ($candidate in $candidates) {
    if (Test-Path -LiteralPath $candidate) {
        $csc = $candidate
        break
    }
}

if (-not $csc) {
    throw 'csc.exe from .NET Framework 4.x was not found (usually C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe).'
}

New-Item -ItemType Directory -Force -Path $distDir | Out-Null

$sources = @(Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) {
    throw "No .cs source files found in $srcDir."
}

$outFile = Join-Path $distDir 'CapsSwitch.exe'

& $csc /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /utf8output `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Windows.Forms.dll `
    "/out:$outFile" `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed (exit code $LASTEXITCODE)."
}

Write-Host "Built: $outFile"
