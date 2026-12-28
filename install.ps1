param(
    [switch]$NoLaunch,
    [switch]$KeepDynamicLock
)

$ErrorActionPreference = 'Stop'
$repoDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA 'NearVeil'
$targetExe = Join-Path $installDir 'NearVeil.exe'

# Stop existing NearVeil if running
Get-Process -Name 'NearVeil' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

New-Item -ItemType Directory -Force -Path $installDir | Out-Null

$prebuilt = Join-Path $repoDir 'dist\NearVeil.exe'
if (Test-Path (Join-Path $repoDir 'src\NearVeil.cs')) {
    & (Join-Path $repoDir 'build.ps1') -OutPath $targetExe
} elseif (Test-Path $prebuilt) {
    Copy-Item -Path $prebuilt -Destination $targetExe -Force
} else {
    throw "Neither src\NearVeil.cs nor dist\NearVeil.exe found."
}

Copy-Item -Path (Join-Path $repoDir 'uninstall.ps1') -Destination (Join-Path $installDir 'uninstall.ps1') -Force -ErrorAction SilentlyContinue

if (-not $KeepDynamicLock) {
    Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Winlogon' -Name 'EnableGoodbye' -Value 0 -Type DWord -ErrorAction SilentlyContinue
}

Set-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'NearVeil' -Value "`"$targetExe`" --silent" -Type String

$wsh = New-Object -ComObject WScript.Shell
$lnkPath = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\NearVeil.lnk'
$sc = $wsh.CreateShortcut($lnkPath)
$sc.TargetPath = $targetExe
$sc.WorkingDirectory = $installDir
$sc.Description = 'NearVeil - Keep AI Agents Running & Remote-Control AI Privately on Windows'
$sc.Save()

Write-Output "Installed NearVeil to: $targetExe"
if (-not $NoLaunch) {
    Start-Process -FilePath 'explorer.exe' -ArgumentList "`"$lnkPath`""
}
