param(
    [switch]$NoLaunch,
    [switch]$KeepDynamicLock,
    [string]$Branch = 'main'
)

$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$scriptPath = $MyInvocation.MyCommand.Path
$repoDir = if (-not [string]::IsNullOrWhiteSpace($scriptPath)) { Split-Path -Parent $scriptPath } else { '' }
$installDir = Join-Path $env:LOCALAPPDATA 'NearVeil'
$targetExe = Join-Path $installDir 'NearVeil.exe'
$tempRepo = $null

try {
    $hasLocalSrc = (-not [string]::IsNullOrWhiteSpace($repoDir)) -and (Test-Path (Join-Path $repoDir 'src\NearVeil.cs'))
    if (-not $hasLocalSrc) {
        # Standalone 1-line source-compile mode: irm https://raw.githubusercontent.com/yinrong0793-svg/NearVeil/main/install.ps1 | iex
        $baseUrl = "https://raw.githubusercontent.com/yinrong0793-svg/NearVeil/$Branch"
        $tempRepo = Join-Path ([System.IO.Path]::GetTempPath()) ("nearveil_src_" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
        New-Item -ItemType Directory -Force -Path (Join-Path $tempRepo 'src'), (Join-Path $tempRepo 'assets') | Out-Null

        Write-Output "NearVeil 1-line source installer: fetching auditable C# source from $baseUrl ..."
        Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/src/NearVeil.cs"   -OutFile (Join-Path $tempRepo 'src\NearVeil.cs')
        Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/build.ps1"         -OutFile (Join-Path $tempRepo 'build.ps1')
        Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/uninstall.ps1"     -OutFile (Join-Path $tempRepo 'uninstall.ps1')
        try {
            Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/assets/nearveil.ico" -OutFile (Join-Path $tempRepo 'assets\nearveil.ico')
        } catch { }
        $repoDir = $tempRepo
    }

    # Stop existing NearVeil if running
    Get-Process -Name 'NearVeil' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 300

    New-Item -ItemType Directory -Force -Path $installDir | Out-Null

    $prebuilt = Join-Path $repoDir 'dist\NearVeil.exe'
    if (Test-Path (Join-Path $repoDir 'src\NearVeil.cs')) {
        Write-Output "Compiling NearVeil locally with built-in Windows csc.exe (zero prebuilt binaries, zero SmartScreen)..."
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
}
finally {
    if ($tempRepo -and (Test-Path $tempRepo)) {
        Remove-Item -Recurse -Force $tempRepo -ErrorAction SilentlyContinue
    }
}
