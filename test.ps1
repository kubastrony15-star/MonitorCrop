# SPDX-License-Identifier: GPL-3.0-only
# Copyright (C) 2026 MonitorCrop contributors
param([switch]$UI, [ValidateRange(1,1000)][int]$Repeat = 1)
$ErrorActionPreference = 'Stop'

$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$outputDirectory = Join-Path $PSScriptRoot 'bin\checks'
$null = New-Item -ItemType Directory -Force -Path $outputDirectory
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
$tests = @('TrialChecks.cs','StorageChecks.cs') | ForEach-Object {Join-Path $PSScriptRoot "tests\$_"}
$output = Join-Path $outputDirectory 'MonitorCrop.Tests.exe'
$license = Join-Path $PSScriptRoot 'LICENSE'
$options = @()
if ($UI) {
    $icon = Join-Path $PSScriptRoot 'bin\x64\MonitorCrop.ico'
    if (-not (Test-Path -LiteralPath $icon)) { & (Join-Path $PSScriptRoot 'build.ps1') | Out-Null }
    $options += "/win32icon:$icon"
}
& $compiler @options "/resource:$license,LICENSE" /nologo /target:exe /platform:x64 /warnaserror+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /main:MonitorCrop.TrialChecks "/out:$output" $sources $tests
if ($LASTEXITCODE -ne 0) { throw "C# compiler exit code $LASTEXITCODE" }
for ($round = 1; $round -le $Repeat; $round++) {
    Write-Output ("[{0:HH:mm:ss}] Run {1}/{2}" -f (Get-Date), $round, $Repeat)
    if ($UI) { & $output $outputDirectory --ui } else { & $output $outputDirectory }
    if ($LASTEXITCODE -ne 0) { throw "Run $round failed, tests exit code $LASTEXITCODE" }
}
