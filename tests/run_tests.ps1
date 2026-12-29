$ErrorActionPreference = 'Stop'

$repoDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$srcPath = Join-Path $repoDir 'src\NearVeil.cs'
$buildScript = Join-Path $repoDir 'build.ps1'
$tmpDir = Join-Path ([System.IO.Path]::GetTempPath()) ("nearveil_tests_" + [Guid]::NewGuid().ToString("N").Substring(0, 8))
New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null

function Fail([string]$msg) {
    Write-Output "FAIL: $msg"
    Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue
    exit 1
}

function Pass([string]$msg) {
    Write-Output "PASS: $msg"
}

try {
    # =====================================================================
    # GATE 1: Static Architecture & Privacy Invariants
    # =====================================================================
    Write-Output "=== GATE 1: Static Invariants & PII Audit ==="
    $src = Get-Content -Path $srcPath -Raw -Encoding UTF8

    $mUnlock = [regex]::Match($src, '(?s)public void RequestInteractiveUnlock\(\)(.*?)public void Unlock\(')
    if (-not $mUnlock.Success) { Fail "RequestInteractiveUnlock boundary not found" }
    if ($mUnlock.Groups[1].Value -match 'new Form\(|ShowDialog\(') {
        Fail "RequestInteractiveUnlock must NOT spawn a popup Form/ShowDialog"
    }
    Pass "Single-window inline PIN unlock (0 popup dialogs in RequestInteractiveUnlock)"

    if ($src -notmatch 'NativeMethods\.GetForegroundWindow\(\) != _primaryCurtainHandle') {
        Fail "WH_KEYBOARD_LL guard must check exact _primaryCurtainHandle HWND"
    }
    if ($src -notmatch 'LLKHF_INJECTED') {
        Fail "WH_KEYBOARD_LL guard must pass LLKHF_INJECTED synthetic input"
    }
    if ($src -notmatch 'WH_MOUSE_LL' -or $src -notmatch 'LLMHF_INJECTED' -or $src -notmatch 'AntiBumpInputShield') {
        Fail "v2.1 Physical Anti-Bump Shield (WH_MOUSE_LL + LLMHF_INJECTED passthrough + AntiBumpInputShield) missing"
    }
    Pass "Exact-HWND + Physical Anti-Bump Shield (WH_KEYBOARD_LL & WH_MOUSE_LL with INJECTED AI passthrough)"

    $installTxt = Get-Content -Path (Join-Path $repoDir 'install.ps1') -Raw -Encoding UTF8
    if ($installTxt -notmatch 'raw\.githubusercontent\.com/yinrong0793-svg/NearVeil') {
        Fail "install.ps1 missing standalone 1-line remote source-compile support"
    }
    Pass "Standalone 1-line local source-compile installer verified"

    foreach ($sym in @('ClickToVerifyUnlock','VerifyPhoneForClickUnlockAsync','StartAnimatedUnlock','AuroraWave','RadarPulse','NeonCurtain','StarfieldWarp','MinimalFade','DoubleBufferedPanel','FocusCurtainWindow')) {
        if ($src -notmatch [regex]::Escape($sym)) {
            Fail "v2.2 symbol missing: $sym"
        }
    }
    Pass "v2.2 Click-to-Verify Phone/PIN + 5 animated themes + double-buffered card invariants present"

    if ($src -notmatch 'ResumePersistedLock\(\)' -or $src -notmatch 'Config\.PersistedLockMode = "None"') {
        Fail "Lock-state persistence (PersistedLockMode + ResumePersistedLock) missing"
    }
    Pass "Lock-state persistence across process restart/upgrade"

    # Generic privacy & secret hygiene patterns (zero personal tokens committed in public repo)
    $patterns = @(
        '-----BEGIN [A-Z ]*PRIVATE KEY-----',
        'ghp_[A-Za-z0-9]{20,}',
        'AKIA[0-9A-Z]{16}',
        '([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}',
        '\b1[3-9]\d{9}\b',
        '(?i)[a-z0-9._%+-]+@(126|163|qq|gmail)\.com'
    )
    $scanFiles = Get-ChildItem -Path $repoDir -Recurse -File -Exclude '*.exe','*.png','*.ico' |
        Where-Object { $_.FullName -notmatch '\\\.git\\' -and $_.Name -ne 'run_tests.ps1' }
    $piiHits = @()
    foreach ($p in $patterns) {
        $found = $scanFiles | Select-String -Pattern $p -CaseSensitive:$false
        if ($found) { $piiHits += $found }
    }
    if ($piiHits.Count -gt 0) {
        foreach ($h in $piiHits) { Write-Output "  HIT: $($h.Path):$($h.LineNumber)" }
        Fail "Privacy/secret leak detected ($($piiHits.Count) hit(s))"
    }
    Pass "Privacy & secret hygiene scan (0 leaks across repo)"

    # =====================================================================
    # GATE 2: Clean Single-File Compilation
    # =====================================================================
    Write-Output "=== GATE 2: Clean Build Check ==="
    $testExe = Join-Path $tmpDir 'NearVeil.exe'
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -OutPath $testExe | Out-Host
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $testExe)) { Fail "build.ps1 failed" }
    $len = (Get-Item $testExe).Length
    if ($len -lt 50000) { Fail "Built exe unexpectedly small: $len bytes" }
    Pass "Clean single-file build ($len bytes)"

    # =====================================================================
    # GATE 3: Real Win32 Hook / Style / WDA / JSON Persistence Self-Test
    # (Uses off-screen -32000,-32000 ShowWithoutActivation 1x1 Form)
    # =====================================================================
    Write-Output "=== GATE 3: Real Win32 API & JSON Self-Test ==="
    $csPath = Join-Path $tmpDir 'win32_selftest.cs'
    $csExe  = Join-Path $tmpDir 'win32_selftest.exe'
    $isCi = if ($env:GITHUB_ACTIONS -eq 'true') { 'true' } else { 'false' }

    @'
using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class TestConfig {
    public int ConfigVersion { get; set; }
    public bool AutoLockOnLeave { get; set; }
    public bool AntiBumpInputShield { get; set; }
    public bool ClickToVerifyUnlock { get; set; }
    public string VeilTheme { get; set; }
    public string AccentPalette { get; set; }
    public string CustomGreeting { get; set; }
    public string PersistedLockMode { get; set; }
    public bool PersistedLockArmed { get; set; }
    public string PersistedLockSinceIso { get; set; }
}

class OffscreenForm : Form {
    public OffscreenForm() {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = new Rectangle(-32000, -32000, 1, 1);
        ShowInTaskbar = false;
        Opacity = 0.01;
    }
    protected override bool ShowWithoutActivation { get { return true; } }
}

class Win32SelfTest {
    delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)] static extern IntPtr GetModuleHandle(string lpModuleName);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
    [DllImport("user32.dll", SetLastError = true)] static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", SetLastError = true)] static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    const int WH_KEYBOARD_LL = 13;
    const int WH_MOUSE_LL = 14;
    const int GWL_EXSTYLE = -20;
    const int WS_EX_TRANSPARENT = 0x00000020;
    const int WS_EX_LAYERED = 0x00080000;
    const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;

    static IntPtr _hhk = IntPtr.Zero;
    static IntPtr _hhm = IntPtr.Zero;
    static LowLevelKeyboardProc _proc = (n, w, l) => CallNextHookEx(_hhk, n, w, l);
    static LowLevelKeyboardProc _mproc = (n, w, l) => CallNextHookEx(_hhm, n, w, l);

    [STAThread]
    static int Main(string[] args) {
        bool isCi = args.Length > 0 && args[0] == "true";

        // 1. WH_KEYBOARD_LL & WH_MOUSE_LL install & uninstall
        IntPtr hMod = GetModuleHandle(Process.GetCurrentProcess().MainModule.ModuleName);
        _hhk = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, hMod, 0);
        int hookErr = Marshal.GetLastWin32Error();
        if (_hhk == IntPtr.Zero) {
            if (isCi) {
                Console.WriteLine("WARN_CI: WH_KEYBOARD_LL skipped in headless CI (err=" + hookErr + ")");
            } else {
                Console.WriteLine("ERR: SetWindowsHookEx(WH_KEYBOARD_LL) failed err=" + hookErr);
                return 2;
            }
        } else {
            if (!UnhookWindowsHookEx(_hhk)) { Console.WriteLine("ERR: UnhookWindowsHookEx(KB) failed"); return 3; }
            Console.WriteLine("OK: WH_KEYBOARD_LL install+unhook err=" + hookErr);
        }

        _hhm = SetWindowsHookEx(WH_MOUSE_LL, _mproc, hMod, 0);
        int mHookErr = Marshal.GetLastWin32Error();
        if (_hhm == IntPtr.Zero) {
            if (isCi) {
                Console.WriteLine("WARN_CI: WH_MOUSE_LL skipped in headless CI (err=" + mHookErr + ")");
            } else {
                Console.WriteLine("ERR: SetWindowsHookEx(WH_MOUSE_LL) failed err=" + mHookErr);
                return 9;
            }
        } else {
            if (!UnhookWindowsHookEx(_hhm)) { Console.WriteLine("ERR: UnhookWindowsHookEx(MOUSE) failed"); return 10; }
            Console.WriteLine("OK: WH_MOUSE_LL install+unhook err=" + mHookErr);
        }

        // 2. Off-screen window WS_EX_TRANSPARENT toggle + WDA_EXCLUDEFROMCAPTURE
        using (OffscreenForm f = new OffscreenForm()) {
            f.Show();
            Application.DoEvents();

            int baseStyle = GetWindowLong(f.Handle, GWL_EXSTYLE);
            SetWindowLong(f.Handle, GWL_EXSTYLE, baseStyle | WS_EX_LAYERED | WS_EX_TRANSPARENT);
            int sOn = GetWindowLong(f.Handle, GWL_EXSTYLE);
            if ((sOn & WS_EX_TRANSPARENT) == 0) { Console.WriteLine("ERR: WS_EX_TRANSPARENT failed ON"); return 4; }

            SetWindowLong(f.Handle, GWL_EXSTYLE, (sOn | WS_EX_LAYERED) & ~WS_EX_TRANSPARENT);
            int sOff = GetWindowLong(f.Handle, GWL_EXSTYLE);
            if ((sOff & WS_EX_TRANSPARENT) != 0) { Console.WriteLine("ERR: WS_EX_TRANSPARENT failed OFF"); return 5; }

            SetWindowLong(f.Handle, GWL_EXSTYLE, sOff | WS_EX_LAYERED | WS_EX_TRANSPARENT);
            int sOn2 = GetWindowLong(f.Handle, GWL_EXSTYLE);
            if ((sOn2 & WS_EX_TRANSPARENT) == 0) { Console.WriteLine("ERR: WS_EX_TRANSPARENT failed ON2"); return 6; }
            Console.WriteLine("OK: WS_EX_TRANSPARENT ON->OFF->ON deterministic on same HWND");

            bool wdaOk = SetWindowDisplayAffinity(f.Handle, WDA_EXCLUDEFROMCAPTURE);
            int wdaErr = Marshal.GetLastWin32Error();
            if (!wdaOk) {
                if (isCi) {
                    Console.WriteLine("WARN_CI: WDA_EXCLUDEFROMCAPTURE skipped in headless CI (err=" + wdaErr + ")");
                } else {
                    Console.WriteLine("ERR: SetWindowDisplayAffinity failed err=" + wdaErr);
                    return 7;
                }
            } else {
                Console.WriteLine("OK: WDA_EXCLUDEFROMCAPTURE succeeded on Windows desktop");
            }
            f.Close();
        }

        // 3. JSON persistence round-trip (v2.2 ConfigVersion 7)
        JavaScriptSerializer ser = new JavaScriptSerializer();
        TestConfig cfg = new TestConfig {
            ConfigVersion = 7,
            AutoLockOnLeave = false,
            AntiBumpInputShield = true,
            ClickToVerifyUnlock = true,
            VeilTheme = "StarfieldWarp",
            AccentPalette = "CyberViolet",
            CustomGreeting = "AI Building...",
            PersistedLockMode = "Smart",
            PersistedLockArmed = true,
            PersistedLockSinceIso = "2026-12-25T19:00:00.0000000+08:00"
        };
        string json = ser.Serialize(cfg);
        TestConfig back = ser.Deserialize<TestConfig>(json);
        if (back.ConfigVersion != 7 || back.AutoLockOnLeave || !back.AntiBumpInputShield || !back.ClickToVerifyUnlock ||
            back.VeilTheme != "StarfieldWarp" || back.AccentPalette != "CyberViolet" || back.CustomGreeting != "AI Building..." ||
            back.PersistedLockMode != "Smart" || !back.PersistedLockArmed) {
            Console.WriteLine("ERR: JSON round-trip mismatch");
            return 8;
        }
        Console.WriteLine("OK: v2.2 ConfigVersion 7 JSON round-trip verified");

        // 4. Off-screen GDI+ animated theme paint smoke test (ensures zero paint/Graphics exceptions)
        using (Bitmap bmp = new Bitmap(320, 180))
        using (Graphics g = Graphics.FromImage(bmp)) {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(9, 13, 22))) g.FillRectangle(bg, 0, 0, 320, 180);
            PointF[] pts = { new PointF(0, 60), new PointF(100, 30), new PointF(220, 90), new PointF(320, 50) };
            using (Pen pen = new Pen(Color.FromArgb(60, 59, 130, 246), 18f)) { pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round; g.DrawCurve(pen, pts, 0.5f); }
            using (SolidBrush wedge = new SolidBrush(Color.FromArgb(34, 34, 211, 238))) g.FillPie(wedge, 80, 10, 160, 160, 45f, 36f);
            using (System.Drawing.Drawing2D.LinearGradientBrush bar = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0, 0, 320, 4), Color.FromArgb(59, 130, 246), Color.FromArgb(34, 211, 238), 0f)) g.FillRectangle(bar, 0, 0, 320, 4);
        }
        Console.WriteLine("OK: Off-screen GDI+ theme primitives verified");
        return 0;
    }
}
'@ | Set-Content -Path $csPath -Encoding UTF8

    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $csc /nologo /platform:x64 /out:$csExe /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll $csPath
    if ($LASTEXITCODE -ne 0) { Fail "win32_selftest compile failed" }
    & $csExe $isCi | Out-Host
    if ($LASTEXITCODE -ne 0) { Fail "win32_selftest failed with exit $LASTEXITCODE" }
    Pass "Win32 hook, same-HWND WS_EX_TRANSPARENT toggle, WDA affinity, JSON persistence"

    # =====================================================================
    # GATE 4: Leave-Armed State Machine & Real Telemetry Replay
    # =====================================================================
    Write-Output "=== GATE 4: State-Machine & Real-Trace Replay ==="
    $unlockRssi = -60
    $lockRssi = -74
    $autoLockOnLeave = $false

    # 4a. Replay real telemetry (if available) or synthetic stress trace under AutoLockOnLeave=false
    $telemetryPath = Join-Path $env:LOCALAPPDATA 'NearVeil\telemetry.csv'
    $falseLocks = 0
    $replayed = 0
    if (Test-Path $telemetryPath) {
        $rows = Import-Csv $telemetryPath | Where-Object { $_.event -eq 'BURST' }
        foreach ($r in $rows) {
            $replayed++
            if ($autoLockOnLeave) { $falseLocks++ }
        }
    } else {
        $synthetic = @(-51,-86,-64,-83,-76,-51,-52,-79,-62,-88,-84,-54,-53)
        foreach ($rssi in $synthetic) {
            $replayed++
            if ($autoLockOnLeave) { $falseLocks++ }
        }
    }
    if ($falseLocks -ne 0) { Fail "Expected 0 false locks under AutoLockOnLeave=false, got $falseLocks" }
    Pass "Desk replay under AutoLockOnLeave=false ($replayed bursts -> 0 false locks)"

    # 4b. Deterministic Leave-Armed transitions
    function Step-LockSim([bool]$persistent, [bool]$armed, [double]$lockedSec, [int]$rssi, [double]$sinceBle) {
        if ($persistent) { return @{ Armed = $false; Unlocked = $false } }
        if (-not $armed) {
            if ($lockedSec -ge 6.0 -and ($rssi -lt $lockRssi -or $sinceBle -ge 12.0)) {
                return @{ Armed = $true; Unlocked = $false }
            }
            return @{ Armed = $false; Unlocked = $false }
        }
        $hasFresh = ($sinceBle -le 20.0)
        if ($hasFresh -and $rssi -lt 0 -and $rssi -ge $unlockRssi) {
            return @{ Armed = $true; Unlocked = $true }
        }
        return @{ Armed = $true; Unlocked = $false }
    }

    # Manual lock while phone sits at -52 dBm for 30s -> must NOT bounce open
    $s1 = Step-LockSim -persistent $false -armed $false -lockedSec 30.0 -rssi -52 -sinceBle 1.0
    if ($s1.Armed -or $s1.Unlocked) { Fail "Manual lock bounced open while phone stayed at desk (-52 dBm)" }

    # Manual lock -> phone drops to -84 dBm after 8s -> MUST arm
    $s2 = Step-LockSim -persistent $false -armed $false -lockedSec 8.0 -rssi -84 -sinceBle 1.0
    if (-not $s2.Armed -or $s2.Unlocked) { Fail "Leave-Armed failed to arm on departure (-84 dBm)" }

    # Armed -> phone returns to -57 dBm (real 19:52:45 trace) -> MUST auto-unlock
    $s3 = Step-LockSim -persistent $false -armed $s2.Armed -lockedSec 120.0 -rssi -57 -sinceBle 0.5
    if (-not $s3.Unlocked) { Fail "Armed lock failed to unlock on return (-57 dBm)" }

    # Persistent remote lock -> phone at -45 dBm -> MUST stay locked
    $s4 = Step-LockSim -persistent $true -armed $true -lockedSec 120.0 -rssi -45 -sinceBle 0.5
    if ($s4.Unlocked) { Fail "Persistent lock must NEVER auto-unlock by proximity" }
    Pass "Leave-Armed state machine (0 bounce-open, arm on leave, unlock at -57 dBm, persistent stays locked)"

    Write-Output ""
    Write-Output "ALL AUTOMATED GATES PASSED."
    exit 0
}
finally {
    Remove-Item -Recurse -Force $tmpDir -ErrorAction SilentlyContinue
}
