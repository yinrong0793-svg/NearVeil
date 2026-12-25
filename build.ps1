param(
    [string]$OutPath = ""
)

$ErrorActionPreference = 'Stop'
$repoDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $repoDir 'src\NearVeil.cs'

if ([string]::IsNullOrWhiteSpace($OutPath)) {
    $distDir = Join-Path $repoDir 'dist'
    New-Item -ItemType Directory -Force -Path $distDir | Out-Null
    $OutPath = Join-Path $distDir 'NearVeil.exe'
} else {
    $parent = Split-Path -Parent $OutPath
    if ($parent) { New-Item -ItemType Directory -Force -Path $parent | Out-Null }
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "Built-in .NET Framework csc.exe not found at $csc"
}

$winmdDevices    = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Devices.winmd'
$winmdFoundation = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Foundation.winmd'
$winmdStorage    = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Storage.winmd'
$winmdMedia      = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Media.winmd'
$winmdGraphics   = Join-Path $env:WINDIR 'System32\WinMetadata\Windows.Graphics.winmd'
$sysWinRtInterop = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime.InteropServices.WindowsRuntime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.InteropServices.WindowsRuntime.dll'
$sysRuntime      = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll'
$sysTasks        = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Threading.Tasks\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Threading.Tasks.dll'
$icoPath         = Join-Path $repoDir 'assets\nearveil.ico'

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/out:$OutPath"
)
if (Test-Path $icoPath) {
    $argsList += "/win32icon:$icoPath"
}
$argsList += @(
    "/reference:$winmdDevices",
    "/reference:$winmdFoundation",
    "/reference:$winmdStorage",
    "/reference:$winmdMedia",
    "/reference:$winmdGraphics",
    "/reference:$sysWinRtInterop",
    "/reference:$sysRuntime",
    "/reference:$sysTasks",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Web.Extensions.dll',
    $src
)

& $csc $argsList
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe failed with exit code $LASTEXITCODE"
}

$hash = (Get-FileHash $OutPath -Algorithm SHA256).Hash
Write-Output "Build succeeded: $OutPath ($((Get-Item $OutPath).Length) bytes)"
Write-Output "SHA256: $hash"
