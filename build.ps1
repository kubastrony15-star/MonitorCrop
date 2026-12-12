# SPDX-License-Identifier: GPL-3.0-only
# Copyright (C) 2026 MonitorCrop contributors
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'Windows x64 .NET Framework compiler not found.' }
$outputDirectory = Join-Path $PSScriptRoot 'bin\x64'
$null = New-Item -ItemType Directory -Force -Path $outputDirectory
$iconTool = Join-Path $outputDirectory 'MakeIcon.exe'
$icon = Join-Path $outputDirectory 'MonitorCrop.ico'
$binary = Join-Path $outputDirectory 'MonitorCrop.exe'
$license = Join-Path $PSScriptRoot 'LICENSE'
$common = @('/nologo','/platform:x64','/optimize+','/warnaserror+','/codepage:65001','/r:System.Drawing.dll')
& $compiler @common /target:exe "/out:$iconTool" (Join-Path $PSScriptRoot 'tools\MakeIcon.cs')
if ($LASTEXITCODE) { throw 'Icon generator compilation failed.' }
& $iconTool $icon
if ($LASTEXITCODE) { throw 'Icon generation failed.' }
$sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object FullName)
& $compiler @common /target:winexe /r:System.Windows.Forms.dll "/win32icon:$icon" "/resource:$license,LICENSE" "/out:$binary" $sources
if ($LASTEXITCODE) { throw "C# compiler exit code $LASTEXITCODE" }
Get-Item -LiteralPath $binary
