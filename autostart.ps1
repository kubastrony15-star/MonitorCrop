# SPDX-License-Identifier: GPL-3.0-only
# Copyright (C) 2026 MonitorCrop contributors
[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('Status', 'Enable', 'Disable')]
    [string] $Action = 'Status'
)

$ErrorActionPreference = 'Stop'
if (-not [Environment]::Is64BitProcess) { throw 'Use 64-bit PowerShell.' }

$runPath = 'SOFTWARE\Microsoft\Windows\CurrentVersion\Run'
$entryName = 'MonitorCrop'
$installDir = Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'MonitorCrop'
$installedApp = Join-Path $installDir 'MonitorCrop.exe'
$command = '"{0}"' -f $installedApp
$machine = [Microsoft.Win32.RegistryKey]::OpenBaseKey('LocalMachine', 'Registry64')
try {
    $reader = $machine.OpenSubKey($runPath, $false)
    try { $existing = $reader.GetValue($entryName) }
    finally { $reader.Dispose() }

    if ($Action -eq 'Status') {
        [pscustomobject]@{
            Registered = $existing -eq $command
            Installed = Test-Path -LiteralPath $installedApp -PathType Leaf
            Entry = $existing
        }
        return
    }

    if ($null -ne $existing -and $existing -ne $command) {
        throw 'The MonitorCrop Run entry points to another installation.'
    }
    if ($Action -eq 'Disable' -and $null -eq $existing) { return }
    if (-not $PSCmdlet.ShouldProcess("HKLM\$runPath\$entryName", "$Action MonitorCrop for all users")) { return }

    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    try {
        $principal = [Security.Principal.WindowsPrincipal]::new($identity)
        if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
            throw 'Use an elevated PowerShell session to change all-users autostart.'
        }
    }
    finally { $identity.Dispose() }

    $writer = $machine.OpenSubKey($runPath, $true)
    try {
        if ($Action -eq 'Enable') {
            $source = Join-Path $PSScriptRoot 'bin\x64\MonitorCrop.exe'
            if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { throw 'Run build.ps1 first.' }
            $null = New-Item -ItemType Directory -Force -Path $installDir
            if ((Get-Item -LiteralPath $installDir).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                throw 'MonitorCrop installation directory is a reparse point.'
            }
            if (Test-Path -LiteralPath $installedApp) {
                $installed = Get-Item -LiteralPath $installedApp
                if ($installed.PSIsContainer -or ($installed.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                    throw 'The existing MonitorCrop executable path is not a regular file.'
                }
                if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $installedApp).Hash) {
                    throw 'A different MonitorCrop binary is already installed in Program Files.'
                }
            } else {
                Copy-Item -LiteralPath $source -Destination $installedApp
            }
            $writer.SetValue($entryName, $command, [Microsoft.Win32.RegistryValueKind]::String)
        } else {
            $writer.DeleteValue($entryName, $false)
        }
    }
    finally { $writer.Dispose() }
}
finally { $machine.Dispose() }
