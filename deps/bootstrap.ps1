$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$winmd = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Devices.winmd'

if (-not (Test-Path $csc)) { throw "Missing .NET Framework compiler: $csc" }
if (-not (Test-Path $winmd)) { throw "Missing Windows WinRT metadata: $winmd" }

Write-Output "Prerequisites verified. Building NearVeil..."
& (Join-Path $root 'build.ps1')
