# SPDX-License-Identifier: GPL-3.0-only
# Copyright (C) 2026 MonitorCrop contributors
# Build the portable EXE from the allowlisted source archive in a clean local folder.
$ErrorActionPreference = 'Stop'
$tag = 'MonitorCrop-v0.1.0-beta'
$dist = Join-Path $PSScriptRoot 'dist'
$null = New-Item -ItemType Directory -Force -Path $dist
$stage = Join-Path $PSScriptRoot ('bin\pack\' + [IO.Path]::GetRandomFileName())
$workspace = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
foreach ($folder in @($dist, $stage)) {
    if (-not [IO.Path]::GetFullPath($folder).StartsWith($workspace, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output outside workspace.' }
}
$source = Join-Path $stage 'source'
$portable = Join-Path $stage 'win-x64'
$clean = Join-Path $stage 'check'
$null = New-Item -ItemType Directory -Path $source,$portable
$docs = @(
    'LICENSE','README.md','README.pl.md','FAQ.md','FAQ.pl.md','PROVENANCE.md','CHANGELOG.md',
    'docs/logo.png','docs/monitorcrop-en.png','docs/monitorcrop-pl.png'
)
$manifest = $docs + @(
    '.gitattributes','.gitignore','build.ps1','test.ps1','release.ps1','autostart.ps1',
    'src/AssemblyInfo.cs','src/CropPlan.cs','src/CropPreview.cs','src/DesktopEntry.cs',
    'src/DisplayConfiguration.cs','src/DisplayNative.cs','src/DisplaySnapshot.cs','src/MonitorForm.cs',
    'src/ProfileDialog.cs','src/Profiles.cs','src/TrialEngine.cs','src/TrialStorage.cs','src/Ui.cs',
    'tests/TrialChecks.cs','tests/StorageChecks.cs','tools/MakeIcon.cs'
)
function Copy-ReleaseFiles([string]$Destination, [string[]]$Names) {
    foreach ($name in $Names) {
        $path = Join-Path $PSScriptRoot $name
        $target = Join-Path $Destination $name
        if ((Get-Item -LiteralPath $path -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Unexpected link at $name"
        }
        $null = New-Item -ItemType Directory -Force -Path (Split-Path -Parent $target)
        Copy-Item -LiteralPath $path -Destination $target -Force
    }
}
Copy-ReleaseFiles $source $manifest
Copy-ReleaseFiles $portable $docs
$sourceZip = Join-Path $stage "$tag-source.zip"
$binaryZip = Join-Path $stage "$tag-win-x64.zip"
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($source, $sourceZip)
[IO.Compression.ZipFile]::ExtractToDirectory($sourceZip, $clean)
foreach ($file in $manifest) {
    if ((Get-FileHash -LiteralPath (Join-Path $clean $file)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $file)).Hash) {
        throw "Source mismatch at $file"
    }
}
& (Join-Path $clean 'build.ps1') | Out-Null
& (Join-Path $clean 'test.ps1')
$exe = Join-Path $portable 'MonitorCrop.exe'
Copy-Item -LiteralPath (Join-Path $clean 'bin\x64\MonitorCrop.exe') -Destination $exe
if ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -ne '0.1.0-beta') { throw 'Incorrect product version.' }
Copy-Item -LiteralPath $sourceZip -Destination $portable
[IO.Compression.ZipFile]::CreateFromDirectory($portable, $binaryZip)
$lines = foreach ($asset in @($sourceZip,$binaryZip,$exe)) {
    $label = Split-Path -Leaf $asset
    '{0}  {1}' -f (Get-FileHash -LiteralPath $asset -Algorithm SHA256).Hash.ToLowerInvariant(),$label
}
$lines | Set-Content -LiteralPath (Join-Path $stage 'SHA256SUMS.txt') -Encoding Ascii
$destination = Join-Path $dist $tag
if (Test-Path -LiteralPath $destination) { $destination += '-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff') }
$null = New-Item -ItemType Directory -Path $destination
foreach ($asset in @($source,$portable,$sourceZip,$binaryZip,(Join-Path $stage 'SHA256SUMS.txt'))) {
    Move-Item -LiteralPath $asset -Destination $destination
}
Copy-Item -LiteralPath (Join-Path $destination 'win-x64\MonitorCrop.exe') -Destination (Join-Path $destination 'MonitorCrop.exe')
Write-Output "Local release folder $destination"
Write-Output $lines
