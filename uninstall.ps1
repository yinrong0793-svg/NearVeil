param(
    [switch]$KeepDynamicLockOff
)

$ErrorActionPreference = 'SilentlyContinue'
$installDir = Join-Path $env:LOCALAPPDATA 'NearVeil'

Write-Output 'Stopping NearVeil...'
Get-Process -Name 'NearVeil' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

Write-Output 'Removing auto-start entry...'
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'NearVeil'

Write-Output 'Removing Start Menu shortcut...'
$lnk = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\NearVeil.lnk'
if (Test-Path $lnk) { Remove-Item $lnk -Force }

if (-not $KeepDynamicLockOff) {
    Write-Output 'Restoring Windows Dynamic Lock (EnableGoodbye = 1)...'
    Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Winlogon' -Name 'EnableGoodbye' -Value 1 -Type DWord
}

Write-Output "NearVeil uninstalled. Optional cleanup folder: $installDir"
