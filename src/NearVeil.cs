using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.FaceAnalysis;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

[assembly: AssemblyTitle("NearVeil")]
[assembly: AssemblyDescription("Keep AI Agents Running & Remote-Control AI Privately on Windows — Click-to-Verify Phone/PIN Privacy Veil with Animated Themes")]
[assembly: AssemblyProduct("NearVeil")]
[assembly: AssemblyVersion("2.2.0.0")]
[assembly: AssemblyFileVersion("2.2.0.0")]

namespace NearVeil
{
    public class AppConfig
    {
        public int ConfigVersion { get; set; }
        public bool SetupCompleted { get; set; }
        public bool MonitoringEnabled { get; set; }
        public bool AutoLockOnLeave { get; set; }
        public string Language { get; set; } // "auto", "zh", "en"
        public string Mode { get; set; } // "Hybrid", "BLE", "WiFiPing"
        public string DistancePreset { get; set; } // "Desk", "Room", "Far"
        public string TargetName { get; set; }
        public ulong TargetAddress { get; set; }
        public string TargetAddressText { get; set; }
        public ulong TargetBleAddress { get; set; }
        public string PingHost { get; set; }
        public int LockRssi { get; set; }
        public int UnlockRssi { get; set; }
        public int NearBaselineRssi { get; set; }
        public int AwayBaselineRssi { get; set; }
        public bool FastLockEnabled { get; set; }
        public bool PreDimEnabled { get; set; }
        public int LeaveGraceSeconds { get; set; }
        public int BleSilentTimeoutSeconds { get; set; }
        public int ArriveConfirmSeconds { get; set; }
        public int ProbeIntervalSeconds { get; set; }
        public int OpacityPercent { get; set; }
        public bool KeepSystemAwake { get; set; }
        public bool KeepDisplayAwake { get; set; }
        public bool RemoteCapturePassthrough { get; set; }
        public bool AntiBumpInputShield { get; set; }
        public bool ClickToVerifyUnlock { get; set; }
        public string VeilTheme { get; set; } // "AuroraWave", "RadarPulse", "NeonCurtain", "StarfieldWarp", "MinimalFade"
        public string AccentPalette { get; set; } // "AuroraBlue", "EmeraldMint", "CyberViolet", "SunsetAmber", "RoseNeon"
        public string CustomGreeting { get; set; }
        public string CameraAssistMode { get; set; } // "Off", "OnDemand", "Continuous"
        public string PinSalt { get; set; }
        public string PinHash { get; set; }
        public string LastLockAt { get; set; }
        public string LastUnlockAt { get; set; }
        public int LastLockDurationSec { get; set; }
        public string PersistedLockMode { get; set; } // "None", "Smart", "PersistentRemote", "PersistentLocal"
        public bool PersistedLockArmed { get; set; }
        public string PersistedLockSinceIso { get; set; }

        public AppConfig()
        {
            ConfigVersion = 0;
            SetupCompleted = false;
            MonitoringEnabled = true;
            AutoLockOnLeave = false;
            Language = "auto";
            Mode = "Hybrid";
            DistancePreset = "Desk";
            TargetName = "";
            TargetAddress = 0;
            TargetAddressText = "";
            TargetBleAddress = 0;
            PingHost = "";
            LockRssi = -74;
            UnlockRssi = -60;
            NearBaselineRssi = -50;
            AwayBaselineRssi = -70;
            FastLockEnabled = true;
            PreDimEnabled = true;
            LeaveGraceSeconds = 10;
            BleSilentTimeoutSeconds = 45;
            ArriveConfirmSeconds = 1;
            ProbeIntervalSeconds = 8;
            OpacityPercent = 96;
            KeepSystemAwake = true;
            KeepDisplayAwake = true;
            RemoteCapturePassthrough = true;
            AntiBumpInputShield = true;
            ClickToVerifyUnlock = true;
            VeilTheme = "AuroraWave";
            AccentPalette = "AuroraBlue";
            CustomGreeting = "";
            CameraAssistMode = "Off";
            PinSalt = "";
            PinHash = "";
            LastLockAt = "";
            LastUnlockAt = "";
            LastLockDurationSec = 0;
            PersistedLockMode = "None";
            PersistedLockArmed = false;
            PersistedLockSinceIso = "";
        }
    }

    public static class I18n
    {
        public static bool IsZh { get; private set; }

        static I18n()
        {
            IsZh = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        public static void Apply(string langPref, string cliOverride)
        {
            string eff = !string.IsNullOrEmpty(cliOverride) ? cliOverride : (langPref ?? "auto");
            if (eff.Equals("zh", StringComparison.OrdinalIgnoreCase)) IsZh = true;
            else if (eff.Equals("en", StringComparison.OrdinalIgnoreCase)) IsZh = false;
            else IsZh = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string zh, string en)
        {
            return IsZh ? zh : en;
        }

        public static string FormatDuration(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            int h = totalSeconds / 3600;
            int m = (totalSeconds % 3600) / 60;
            int s = totalSeconds % 60;
            if (h > 0) return IsZh ? string.Format("{0}小时{1}分{2}秒", h, m, s) : string.Format("{0}h {1}m {2}s", h, m, s);
            if (m > 0) return IsZh ? string.Format("{0}分{1}秒", m, s) : string.Format("{0}m {1}s", m, s);
            return IsZh ? string.Format("{0}秒", s) : string.Format("{0}s", s);
        }

        public static string PresetDisplay(string preset)
        {
            if (preset == "Desk") return T("工位近距 (约0.5~1.5m)", "Desk Close (~0.5-1.5m)");
            if (preset == "Room") return T("中距 (约1.5~3.5m)", "Room (~1.5-3.5m)");
            return T("远距兼容 (不限距离)", "Far Range (Any Signal)");
        }
    }

    public class DeviceCandidate
    {
        public string Name { get; set; }
        public ulong Address { get; set; }
        public string AddressText { get; set; }
        public string Kind { get; set; }
        public int LastRssi { get; set; }
        public DateTime LastSeen { get; set; }

        public override string ToString()
        {
            string tag;
            if (Kind == "PairedBT") tag = I18n.T("已配对蓝牙", "Paired BT");
            else if (Kind == "PairedBLE") tag = I18n.T("已配对 BLE", "Paired BLE");
            else tag = I18n.T("附近 BLE", "Nearby BLE");

            string rssiText = LastRssi < 0 ? (" · " + LastRssi + " dBm") : "";
            string nm = string.IsNullOrEmpty(Name) ? I18n.T("(未命名设备)", "(Unnamed)") : Name;
            return string.Format("{0}  [{1}]  {2}{3}", nm, tag, AddressText, rssiText);
        }
    }

    struct RssiSample
    {
        public DateTime Time;
        public int Rssi;
    }

    static class NativeMethods
    {
        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const uint ES_SYSTEM_REQUIRED = 0x00000001;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;
        public const uint ES_CONTINUOUS = 0x80000000;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;

        public const uint WDA_NONE = 0x00000000;
        public const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_LAYERED = 0x00080000;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        public static double GetUserIdleSeconds()
        {
            try
            {
                LASTINPUTINFO lii = new LASTINPUTINFO();
                lii.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (GetLastInputInfo(ref lii))
                {
                    uint now = unchecked((uint)Environment.TickCount);
                    uint diff = unchecked(now - lii.dwTime);
                    return diff / 1000.0;
                }
            }
            catch { }
            return 9999.0;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const uint LLKHF_INJECTED = 0x00000010;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int WM_MOUSEHWHEEL = 0x020E;
        public const uint LLMHF_INJECTED = 0x00000001;
        public const uint LLMHF_LOWER_IL_INJECTED = 0x00000002;
        public const int SW_SHOW = 5;

        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);
        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        [DllImport("kernel32.dll")]
        public static extern uint GetCurrentThreadId();

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public static bool ForceForegroundWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return false;
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == hWnd) return true;
                uint unusedPid;
                uint fgThread = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out unusedPid) : 0;
                uint myThread = GetCurrentThreadId();
                bool attached = false;
                try
                {
                    if (fgThread != 0 && fgThread != myThread)
                    {
                        attached = AttachThreadInput(fgThread, myThread, true);
                    }
                    ShowWindow(hWnd, SW_SHOW);
                    BringWindowToTop(hWnd);
                    SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
                    SetForegroundWindow(hWnd);
                    SetFocus(hWnd);
                }
                finally
                {
                    if (attached) AttachThreadInput(fgThread, myThread, false);
                }
                return GetForegroundWindow() == hWnd;
            }
            catch { return false; }
        }

        public static bool IsForegroundOwnedByProcess(uint pid)
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero) return false;
                uint fgPid;
                GetWindowThreadProcessId(fg, out fgPid);
                return fgPid == pid;
            }
            catch { return false; }
        }
    }

    static class SecurityHelper
    {
        public static string CreateSalt()
        {
            byte[] buf = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(buf);
            return Convert.ToBase64String(buf);
        }

        public static string HashPin(string pin, string salt)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes((salt ?? "") + "::" + (pin ?? ""));
                return Convert.ToBase64String(sha.ComputeHash(input));
            }
        }

        public static bool VerifyPin(string pin, AppConfig cfg)
        {
            if (string.IsNullOrEmpty(cfg.PinHash)) return true;
            string computed = HashPin(pin, cfg.PinSalt);
            if (computed == null || cfg.PinHash == null || computed.Length != cfg.PinHash.Length) return false;
            int diff = 0;
            for (int i = 0; i < computed.Length; i++) diff |= computed[i] ^ cfg.PinHash[i];
            return diff == 0;
        }
    }

    static class WinRtHelper
    {
        private static readonly MethodInfo _asTaskGeneric;
        private static readonly MethodInfo _asTaskAction;

        static WinRtHelper()
        {
            Type extType = Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            MethodInfo[] methods = extType.GetMethods(BindingFlags.Public | BindingFlags.Static);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name == "AsTask" && m.GetParameters().Length == 1)
                {
                    if (m.IsGenericMethodDefinition && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1")
                    {
                        _asTaskGeneric = m;
                    }
                    else if (!m.IsGenericMethodDefinition && m.GetParameters()[0].ParameterType.Name == "IAsyncAction")
                    {
                        _asTaskAction = m;
                    }
                }
            }
        }

        public static Task<T> AsTask<T>(object asyncOp)
        {
            MethodInfo closed = _asTaskGeneric.MakeGenericMethod(typeof(T));
            return (Task<T>)closed.Invoke(null, new object[] { asyncOp });
        }

        public static Task AsTask(object asyncAction)
        {
            return (Task)_asTaskAction.Invoke(null, new object[] { asyncAction });
        }
    }

    public enum CameraPresenceStatus
    {
        Unavailable = 0,
        FacePresent = 1,
        NoFace = 2
    }

    public class CameraPresenceResult
    {
        public CameraPresenceStatus Status { get; set; }
        public int FaceCount { get; set; }
        public long ElapsedMs { get; set; }
        public string Detail { get; set; }
    }

    public sealed class CameraPresenceVerifier : IDisposable
    {
        private readonly object _lock = new object();
        private MediaCapture _persistentCapture;
        private FaceDetector _detector;

        public static bool IsFaceDetectorSupported()
        {
            try { return FaceDetector.IsSupported; }
            catch { return false; }
        }

        public void ReleasePersistentCamera()
        {
            MediaCapture cap = null;
            lock (_lock)
            {
                cap = _persistentCapture;
                _persistentCapture = null;
            }
            if (cap != null)
            {
                try { cap.Dispose(); } catch { }
            }
        }

        public async Task<CameraPresenceResult> CheckOnceAsync(bool keepSessionOpen, int timeoutMs)
        {
            if (!IsFaceDetectorSupported())
            {
                return new CameraPresenceResult { Status = CameraPresenceStatus.Unavailable, Detail = "FaceDetectorUnsupported" };
            }

            Stopwatch sw = Stopwatch.StartNew();
            Task<CameraPresenceResult> work = Task.Run(async () =>
            {
                MediaCapture cap = null;
                bool ownsCap = false;
                try
                {
                    if (keepSessionOpen)
                    {
                        lock (_lock) { cap = _persistentCapture; }
                    }
                    if (cap == null)
                    {
                        cap = new MediaCapture();
                        MediaCaptureInitializationSettings settings = new MediaCaptureInitializationSettings();
                        settings.StreamingCaptureMode = StreamingCaptureMode.Video;
                        settings.MemoryPreference = MediaCaptureMemoryPreference.Cpu;
                        await WinRtHelper.AsTask(cap.InitializeAsync(settings));
                        if (keepSessionOpen)
                        {
                            lock (_lock)
                            {
                                if (_persistentCapture != null) { try { _persistentCapture.Dispose(); } catch { } }
                                _persistentCapture = cap;
                            }
                        }
                        else
                        {
                            ownsCap = true;
                        }
                    }

                    if (_detector == null)
                    {
                        _detector = await WinRtHelper.AsTask<FaceDetector>(FaceDetector.CreateAsync());
                    }

                    using (InMemoryRandomAccessStream stream = new InMemoryRandomAccessStream())
                    {
                        ImageEncodingProperties enc = ImageEncodingProperties.CreateJpeg();
                        await WinRtHelper.AsTask(cap.CapturePhotoToStreamAsync(enc, stream));
                        stream.Seek(0);

                        BitmapDecoder decoder = await WinRtHelper.AsTask<BitmapDecoder>(BitmapDecoder.CreateAsync(stream));
                        SoftwareBitmap rawBmp = await WinRtHelper.AsTask<SoftwareBitmap>(decoder.GetSoftwareBitmapAsync());
                        SoftwareBitmap grayBmp = null;
                        try
                        {
                            if (rawBmp.BitmapPixelFormat == BitmapPixelFormat.Gray8)
                            {
                                grayBmp = rawBmp;
                                rawBmp = null;
                            }
                            else
                            {
                                grayBmp = SoftwareBitmap.Convert(rawBmp, BitmapPixelFormat.Gray8);
                            }

                            IList<DetectedFace> faces = await WinRtHelper.AsTask<IList<DetectedFace>>(_detector.DetectFacesAsync(grayBmp));
                            int cnt = faces == null ? 0 : faces.Count;
                            sw.Stop();
                            return new CameraPresenceResult
                            {
                                Status = cnt > 0 ? CameraPresenceStatus.FacePresent : CameraPresenceStatus.NoFace,
                                FaceCount = cnt,
                                ElapsedMs = sw.ElapsedMilliseconds,
                                Detail = cnt > 0 ? ("faces=" + cnt) : "empty"
                            };
                        }
                        finally
                        {
                            if (grayBmp != null) { try { grayBmp.Dispose(); } catch { } }
                            if (rawBmp != null) { try { rawBmp.Dispose(); } catch { } }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (keepSessionOpen) ReleasePersistentCamera();
                    sw.Stop();
                    return new CameraPresenceResult
                    {
                        Status = CameraPresenceStatus.Unavailable,
                        ElapsedMs = sw.ElapsedMilliseconds,
                        Detail = ex.GetType().Name
                    };
                }
                finally
                {
                    if (ownsCap && cap != null) { try { cap.Dispose(); } catch { } }
                }
            });

            Task done = await Task.WhenAny(work, Task.Delay(timeoutMs));
            if (done == work) return await work;
            if (keepSessionOpen) ReleasePersistentCamera();
            sw.Stop();
            return new CameraPresenceResult { Status = CameraPresenceStatus.Unavailable, ElapsedMs = sw.ElapsedMilliseconds, Detail = "Timeout" };
        }

        public void Dispose()
        {
            ReleasePersistentCamera();
        }
    }

    public static class BluetoothHelper
    {
        public class ProbeResult
        {
            public bool Reachable { get; set; }
            public string Source { get; set; }
            public string Detail { get; set; }
            public long ElapsedMs { get; set; }
        }

        public static string FormatMac(ulong address)
        {
            byte[] bytes = BitConverter.GetBytes(address);
            return string.Format("{0:X2}:{1:X2}:{2:X2}:{3:X2}:{4:X2}:{5:X2}",
                bytes[5], bytes[4], bytes[3], bytes[2], bytes[1], bytes[0]);
        }

        public static string IdentifyManufacturer(BluetoothLEAdvertisement adv)
        {
            try
            {
                if (adv != null && adv.ManufacturerData != null && adv.ManufacturerData.Count > 0)
                {
                    ushort cid = adv.ManufacturerData[0].CompanyId;
                    if (cid == 0x004C) return "Apple";
                    if (cid == 0x0006) return "Microsoft";
                    if (cid == 0x0075) return "Samsung";
                    if (cid == 0x00E0) return "Google";
                    if (cid == 0x027D) return "Huawei";
                    if (cid == 0x038F) return "Xiaomi";
                    if (cid == 0x0157) return "Amazfit";
                    if (cid == 0x0087) return "Garmin";
                    return "0x" + cid.ToString("X4");
                }
            }
            catch { }
            return "";
        }

        public static bool IsDynamicLockEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Winlogon", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("EnableGoodbye");
                        if (val != null) return Convert.ToInt32(val) == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        public static void SetDynamicLockEnabled(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows NT\CurrentVersion\Winlogon"))
            {
                if (key != null) key.SetValue("EnableGoodbye", enabled ? 1 : 0, RegistryValueKind.DWord);
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null) return key.GetValue("NearVeil") != null;
                }
            }
            catch { }
            return false;
        }

        public static void SetAutoStartEnabled(bool enabled, string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (key != null)
                {
                    if (enabled) key.SetValue("NearVeil", "\"" + exePath + "\" --silent", RegistryValueKind.String);
                    else key.DeleteValue("NearVeil", false);
                }
            }
        }

        public static async Task<string> GetBluetoothRadioStatusAsync()
        {
            try
            {
                IReadOnlyList<Radio> radios = await WinRtHelper.AsTask<IReadOnlyList<Radio>>(Radio.GetRadiosAsync());
                foreach (Radio r in radios)
                {
                    if (r.Kind == RadioKind.Bluetooth)
                    {
                        return r.State == RadioState.On
                            ? I18n.T("蓝牙已开启", "Bluetooth On")
                            : I18n.T("蓝牙未开启 (" + r.State + ")", "Bluetooth " + r.State);
                    }
                }
                return I18n.T("未检测到蓝牙适配器", "No Bluetooth adapter");
            }
            catch (Exception ex)
            {
                return I18n.T("蓝牙异常: ", "BT Error: ") + ex.Message;
            }
        }

        public static async Task<List<DeviceCandidate>> GetPairedDevicesAsync()
        {
            List<DeviceCandidate> result = new List<DeviceCandidate>();
            HashSet<ulong> seen = new HashSet<ulong>();

            try
            {
                string selector = BluetoothDevice.GetDeviceSelectorFromPairingState(true);
                DeviceInformationCollection devs = await WinRtHelper.AsTask<DeviceInformationCollection>(DeviceInformation.FindAllAsync(selector));
                foreach (DeviceInformation di in devs)
                {
                    try
                    {
                        BluetoothDevice bt = await WinRtHelper.AsTask<BluetoothDevice>(BluetoothDevice.FromIdAsync(di.Id));
                        if (bt != null)
                        {
                            ulong addr = bt.BluetoothAddress;
                            if (!seen.Contains(addr))
                            {
                                seen.Add(addr);
                                result.Add(new DeviceCandidate
                                {
                                    Name = string.IsNullOrEmpty(bt.Name) ? di.Name : bt.Name,
                                    Address = addr,
                                    AddressText = FormatMac(addr),
                                    Kind = "PairedBT",
                                    LastRssi = 0,
                                    LastSeen = DateTime.MinValue
                                });
                            }
                            bt.Dispose();
                        }
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                string bleSelector = BluetoothLEDevice.GetDeviceSelectorFromPairingState(true);
                DeviceInformationCollection bleDevs = await WinRtHelper.AsTask<DeviceInformationCollection>(DeviceInformation.FindAllAsync(bleSelector));
                foreach (DeviceInformation di in bleDevs)
                {
                    try
                    {
                        BluetoothLEDevice ble = await WinRtHelper.AsTask<BluetoothLEDevice>(BluetoothLEDevice.FromIdAsync(di.Id));
                        if (ble != null)
                        {
                            ulong addr = ble.BluetoothAddress;
                            if (!seen.Contains(addr))
                            {
                                seen.Add(addr);
                                result.Add(new DeviceCandidate
                                {
                                    Name = string.IsNullOrEmpty(ble.Name) ? di.Name : ble.Name,
                                    Address = addr,
                                    AddressText = FormatMac(addr),
                                    Kind = "PairedBLE",
                                    LastRssi = 0,
                                    LastSeen = DateTime.MinValue
                                });
                            }
                            ble.Dispose();
                        }
                    }
                    catch { }
                }
            }
            catch { }

            return result;
        }

        public static async Task<ulong> FindMatchingBleAddressAsync(string name, ulong classicAddress)
        {
            try
            {
                string bleSelector = BluetoothLEDevice.GetDeviceSelectorFromPairingState(true);
                DeviceInformationCollection bleDevs = await WinRtHelper.AsTask<DeviceInformationCollection>(DeviceInformation.FindAllAsync(bleSelector));
                foreach (DeviceInformation di in bleDevs)
                {
                    try
                    {
                        BluetoothLEDevice ble = await WinRtHelper.AsTask<BluetoothLEDevice>(BluetoothLEDevice.FromIdAsync(di.Id));
                        if (ble != null)
                        {
                            ulong addr = ble.BluetoothAddress;
                            string bname = string.IsNullOrEmpty(ble.Name) ? di.Name : ble.Name;
                            ble.Dispose();
                            if (addr == classicAddress) return addr;
                            if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(bname) &&
                                bname.Equals(name, StringComparison.OrdinalIgnoreCase))
                            {
                                return addr;
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return 0;
        }

        public static async Task<ProbeResult> ProbePhoneOverTheAirAsync(ulong classicAddress, ulong bleAddress, string targetName, int timeoutMs)
        {
            Stopwatch sw = Stopwatch.StartNew();

            if (bleAddress == 0 && !string.IsNullOrEmpty(targetName))
                bleAddress = await FindMatchingBleAddressAsync(targetName, classicAddress);

            if (bleAddress != 0)
            {
                try
                {
                    Task<ProbeResult> bleTask = Task.Run(async () =>
                    {
                        BluetoothLEDevice ble = null;
                        Stopwatch bsw = Stopwatch.StartNew();
                        try
                        {
                            ble = await WinRtHelper.AsTask<BluetoothLEDevice>(BluetoothLEDevice.FromBluetoothAddressAsync(bleAddress));
                            if (ble == null)
                            {
                                bsw.Stop();
                                return new ProbeResult { Reachable = false, Source = "BLE-GATT", Detail = "Device missing", ElapsedMs = bsw.ElapsedMilliseconds };
                            }
                            var gatt = await WinRtHelper.AsTask<Windows.Devices.Bluetooth.GenericAttributeProfile.GattDeviceServicesResult>(
                                ble.GetGattServicesAsync(BluetoothCacheMode.Uncached));
                            bsw.Stop();
                            bool ok = (gatt != null && gatt.Status == Windows.Devices.Bluetooth.GenericAttributeProfile.GattCommunicationStatus.Success);
                            int cnt = 0;
                            if (gatt != null && gatt.Services != null)
                            {
                                cnt = gatt.Services.Count;
                                foreach (var svc in gatt.Services) { try { svc.Dispose(); } catch { } }
                            }
                            return new ProbeResult
                            {
                                Reachable = ok,
                                Source = "BLE-GATT",
                                Detail = ok ? string.Format("{0} svcs", cnt) : (gatt == null ? "null" : gatt.Status.ToString()),
                                ElapsedMs = bsw.ElapsedMilliseconds
                            };
                        }
                        catch (Exception ex)
                        {
                            bsw.Stop();
                            return new ProbeResult { Reachable = false, Source = "BLE-GATT", Detail = ex.Message, ElapsedMs = bsw.ElapsedMilliseconds };
                        }
                        finally { if (ble != null) ble.Dispose(); }
                    });

                    Task bleDone = await Task.WhenAny(bleTask, Task.Delay(timeoutMs));
                    if (bleDone == bleTask) return await bleTask;
                    sw.Stop();
                    return new ProbeResult { Reachable = false, Source = "BLE-GATT", Detail = "Timeout", ElapsedMs = sw.ElapsedMilliseconds };
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    return new ProbeResult { Reachable = false, Source = "BLE-GATT", Detail = ex.Message, ElapsedMs = sw.ElapsedMilliseconds };
                }
            }

            if (classicAddress == 0)
                return new ProbeResult { Reachable = false, Source = "BT", Detail = "No address", ElapsedMs = 0 };

            try
            {
                Task<ProbeResult> probeTask = Task.Run(async () =>
                {
                    BluetoothDevice dev = null;
                    Stopwatch csw = Stopwatch.StartNew();
                    try
                    {
                        dev = await WinRtHelper.AsTask<BluetoothDevice>(BluetoothDevice.FromBluetoothAddressAsync(classicAddress));
                        if (dev == null)
                        {
                            csw.Stop();
                            return new ProbeResult { Reachable = false, Source = "ClassicBT", Detail = "Not found", ElapsedMs = csw.ElapsedMilliseconds };
                        }
                        if (dev.ConnectionStatus == BluetoothConnectionStatus.Connected)
                        {
                            csw.Stop();
                            return new ProbeResult { Reachable = true, Source = "ClassicBT", Detail = "Connected", ElapsedMs = csw.ElapsedMilliseconds };
                        }
                        var rfcomm = await WinRtHelper.AsTask<Windows.Devices.Bluetooth.Rfcomm.RfcommDeviceServicesResult>(
                            dev.GetRfcommServicesAsync(BluetoothCacheMode.Uncached));
                        csw.Stop();
                        bool ok = (dev.ConnectionStatus == BluetoothConnectionStatus.Connected) && (rfcomm != null && rfcomm.Error == BluetoothError.Success);
                        return new ProbeResult
                        {
                            Reachable = ok,
                            Source = "ClassicBT",
                            Detail = ok ? "Connected" : "Disconnected",
                            ElapsedMs = csw.ElapsedMilliseconds
                        };
                    }
                    catch (Exception ex)
                    {
                        csw.Stop();
                        return new ProbeResult { Reachable = false, Source = "ClassicBT", Detail = ex.Message, ElapsedMs = csw.ElapsedMilliseconds };
                    }
                    finally { if (dev != null) dev.Dispose(); }
                });

                Task finished = await Task.WhenAny(probeTask, Task.Delay(timeoutMs));
                if (finished == probeTask) return await probeTask;
                sw.Stop();
                return new ProbeResult { Reachable = false, Source = "ClassicBT", Detail = "Timeout", ElapsedMs = sw.ElapsedMilliseconds };
            }
            catch (Exception ex)
            {
                sw.Stop();
                return new ProbeResult { Reachable = false, Source = "ClassicBT", Detail = ex.Message, ElapsedMs = sw.ElapsedMilliseconds };
            }
        }
    }

    static class UiTheme
    {
        public static readonly Color BgPage = Color.FromArgb(247, 248, 250);
        public static readonly Color BgCard = Color.White;
        public static readonly Color BorderHairline = Color.FromArgb(226, 232, 240);
        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        public static readonly Color TextSecondary = Color.FromArgb(71, 85, 105);
        public static readonly Color TextMuted = Color.FromArgb(148, 163, 184);
        public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        public static readonly Color StatusGreen = Color.FromArgb(22, 163, 74);
        public static readonly Color StatusAmber = Color.FromArgb(217, 119, 6);
        public static readonly Color StatusRed = Color.FromArgb(220, 38, 38);

        public static Font FontUi(float size, FontStyle style)
        {
            return new Font(I18n.IsZh ? "Microsoft YaHei UI" : "Segoe UI", size, style);
        }

        public static void StylePrimaryButton(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = AccentBlue;
            btn.ForeColor = Color.White;
            btn.Font = FontUi(9.5f, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
        }

        public static void StyleSecondaryButton(Button btn)
        {
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = BorderHairline;
            btn.BackColor = Color.White;
            btn.ForeColor = TextPrimary;
            btn.Font = FontUi(9f, FontStyle.Regular);
            btn.Cursor = Cursors.Hand;
        }

        public static System.Windows.Forms.Panel CreateCard(int x, int y, int w, int h)
        {
            System.Windows.Forms.Panel p = new System.Windows.Forms.Panel();
            p.Location = new Point(x, y);
            p.Size = new Size(w, h);
            p.BackColor = BgCard;
            p.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(BorderHairline, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        // High-contrast vivid rounded padlock icon unmistakable on both dark & light Windows 11 taskbars
        public static Icon CreateStatusIcon(Color badgeColor, Color dotColor)
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using (GraphicsPath bg = RoundedRect(1f, 1f, 30f, 30f, 7f))
                using (SolidBrush br = new SolidBrush(badgeColor))
                {
                    g.FillPath(br, bg);
                }

                using (Pen shackle = new Pen(Color.White, 3.4f))
                {
                    shackle.StartCap = LineCap.Round;
                    shackle.EndCap = LineCap.Round;
                    g.DrawArc(shackle, 10f, 6f, 12f, 11f, 180, 180);
                }

                using (GraphicsPath body = RoundedRect(7f, 14f, 18f, 12.5f, 3.2f))
                using (SolidBrush w = new SolidBrush(Color.White))
                {
                    g.FillPath(w, body);
                }

                using (SolidBrush dot = new SolidBrush(dotColor))
                {
                    g.FillEllipse(dot, 13f, 17.2f, 6f, 6f);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddArc(x, y, r, r, 180, 90);
            p.AddArc(x + w - r, y, r, r, 270, 90);
            p.AddArc(x + w - r, y + h - r, r, r, 0, 90);
            p.AddArc(x, y + h - r, r, r, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Icon GetEmbeddedExeIcon()
        {
            try
            {
                Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ic != null) return ic;
            }
            catch { }
            return CreateStatusIcon(AccentBlue, StatusGreen);
        }
    }

    public class PreDimForm : Form
    {
        private readonly bool _isPrimary;
        private Label _lblBanner;

        public PreDimForm(Screen screen, bool isPrimary)
        {
            _isPrimary = isPrimary;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(10, 14, 22);
            Opacity = 0.46;
            DoubleBuffered = true;

            if (isPrimary)
            {
                _lblBanner = new Label();
                _lblBanner.AutoSize = false;
                _lblBanner.Size = new Size(460, 46);
                _lblBanner.BackColor = Color.FromArgb(18, 24, 38);
                _lblBanner.ForeColor = Color.FromArgb(241, 245, 249);
                _lblBanner.Font = UiTheme.FontUi(11f, FontStyle.Bold);
                _lblBanner.TextAlign = ContentAlignment.MiddleCenter;
                _lblBanner.Text = I18n.T("⏳ 检测到手机移开 · 即将自动锁屏...", "⏳ Phone moving away · Veiling in a moment...");
                Controls.Add(_lblBanner);
                CenterBanner();
                Resize += (s, e) => CenterBanner();
            }

            Load += (s, e) =>
            {
                try { NativeMethods.SetWindowDisplayAffinity(Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE); } catch { }
                try
                {
                    int exStyle = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                    NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT);
                }
                catch { }
            };
        }

        private void CenterBanner()
        {
            if (_lblBanner != null)
            {
                _lblBanner.Location = new Point(
                    Math.Max(0, (ClientSize.Width - _lblBanner.Width) / 2),
                    Math.Max(40, (int)(ClientSize.Height * 0.14)));
            }
        }

        public void UpdateMessage(string text)
        {
            if (_isPrimary && _lblBanner != null && !IsDisposed)
            {
                _lblBanner.Text = text;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }
    }

    public class DoubleBufferedPanel : System.Windows.Forms.Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }
    }

    public class LockCurtainForm : Form
    {
        private enum VerifyPhase
        {
            IdleTap,
            VerifyingPhone,
            PinFallback,
            UnlockAnimating
        }

        private struct VeilParticle
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Size;
            public float Phase;
            public float Depth;
        }

        private struct ClickRipple
        {
            public float X;
            public float Y;
            public float Age;
        }

        private readonly bool _isPrimary;
        private readonly bool _persistentManual;
        private readonly bool _remoteClickThrough;
        private readonly GuardController _controller;
        private readonly string _theme;
        private readonly string _palette;
        private readonly Color _accentPrimary;
        private readonly Color _accentSecondary;
        private readonly Color _accentGlow;

        private Label _lblTime;
        private Label _lblDate;
        private Label _lblTitle;
        private Label _lblStatus;
        private Label _lblSessionNote;
        private Label _lblHint;
        private Button _btnTapVerify;
        private Button _btnSwitchToPin;
        private System.Windows.Forms.Panel _pinWrap;
        private TextBox _txtPin;
        private Button _btnUnlock;
        private Button _btnRetryPhone;
        private Button _btnCancelInline;
        private Label _lblError;
        private System.Windows.Forms.Timer _uiTimer;
        private System.Windows.Forms.Timer _animTimer;
        private DoubleBufferedPanel _card;

        private bool _inlinePinActive;
        private VerifyPhase _phase;
        private bool _verifyInFlight = false;
        private double _baseOpacity;
        private float _animTime = 0f;
        private float _unlockAnimProgress = 0f;
        private float _shakeRemaining = 0f;
        private Point _cardBaseLocation;
        private readonly VeilParticle[] _particles;
        private readonly List<ClickRipple> _ripples = new List<ClickRipple>();

        public LockCurtainForm(Screen screen, bool isPrimary, bool persistentManual, bool remoteClickThrough, GuardController controller)
        {
            _isPrimary = isPrimary;
            _persistentManual = persistentManual;
            _remoteClickThrough = remoteClickThrough;
            _controller = controller;

            _theme = NormalizeTheme(controller.Config.VeilTheme);
            _palette = NormalizePalette(controller.Config.AccentPalette);
            ResolvePaletteColors(_palette, out _accentPrimary, out _accentSecondary, out _accentGlow);

            bool useClickToVerify = !remoteClickThrough && !persistentManual && controller.Config.ClickToVerifyUnlock;
            _phase = useClickToVerify ? VerifyPhase.IdleTap : VerifyPhase.PinFallback;
            _inlinePinActive = !remoteClickThrough && !useClickToVerify;
            _baseOpacity = Math.Max(0.6, Math.Min(1.0, controller.Config.OpacityPercent / 100.0));

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(9, 13, 22);
            DoubleBuffered = true;
            KeyPreview = true;
            Opacity = _baseOpacity;

            _particles = InitParticles(screen.Bounds.Width, screen.Bounds.Height);

            if (isPrimary) BuildPrimaryUi();
            else BuildSecondaryUi();

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 500;
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 25; // smooth 40 FPS only while locked (0% CPU when unlocked)
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();

            Resize += (s, e) => CenterCard();
            MouseDown += (s, e) => OnCurtainSurfaceClicked(e.Location, e.Button);
            KeyDown += (s, e) =>
            {
                if (!_isPrimary) return;
                if (_remoteClickThrough && _inlinePinActive && e.KeyCode == Keys.Escape)
                {
                    e.SuppressKeyPress = true;
                    ExitInlinePinMode();
                    return;
                }
                if (!_remoteClickThrough && _phase == VerifyPhase.IdleTap && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter))
                {
                    e.SuppressKeyPress = true;
                    StartClickPhoneVerifyAsync();
                }
            };
            KeyPress += (s, e) =>
            {
                if (!_isPrimary || _remoteClickThrough || _phase == VerifyPhase.UnlockAnimating) return;
                if (!char.IsControl(e.KeyChar))
                {
                    if (_phase != VerifyPhase.PinFallback)
                    {
                        SwitchToPinMode(I18n.T("已切换至同屏 PIN 解锁", "Switched to same-window PIN unlock"), false);
                    }
                    if (_inlinePinActive && _txtPin != null && !_txtPin.Focused)
                    {
                        FocusPinBox();
                        _txtPin.AppendText(e.KeyChar.ToString());
                        e.Handled = true;
                    }
                }
            };
            Activated += (s, e) => UpdateFocusVisual();
            Deactivate += (s, e) => UpdateFocusVisual();
            Shown += (s, e) =>
            {
                if (_isPrimary)
                {
                    FocusCurtainWindow();
                    System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                    t.Interval = 120;
                    t.Tick += (ts, te) =>
                    {
                        t.Stop();
                        t.Dispose();
                        if (!IsDisposed && Visible) FocusCurtainWindow();
                    };
                    t.Start();
                }
            };
            Load += (s, e) =>
            {
                CenterCard();
                ApplyCaptureAndClickThroughModes();
                UpdateStatus();
                UpdatePhaseControls();
            };
        }

        public static string NormalizeTheme(string t)
        {
            if (t == "RadarPulse" || t == "NeonCurtain" || t == "StarfieldWarp" || t == "MinimalFade") return t;
            return "AuroraWave";
        }

        public static string NormalizePalette(string p)
        {
            if (p == "EmeraldMint" || p == "CyberViolet" || p == "SunsetAmber" || p == "RoseNeon") return p;
            return "AuroraBlue";
        }

        private static void ResolvePaletteColors(string palette, out Color primary, out Color secondary, out Color glow)
        {
            if (palette == "EmeraldMint")
            {
                primary = Color.FromArgb(16, 185, 129);
                secondary = Color.FromArgb(52, 211, 153);
                glow = Color.FromArgb(110, 231, 183);
            }
            else if (palette == "CyberViolet")
            {
                primary = Color.FromArgb(139, 92, 246);
                secondary = Color.FromArgb(236, 72, 153);
                glow = Color.FromArgb(192, 132, 252);
            }
            else if (palette == "SunsetAmber")
            {
                primary = Color.FromArgb(245, 158, 11);
                secondary = Color.FromArgb(251, 113, 133);
                glow = Color.FromArgb(252, 211, 77);
            }
            else if (palette == "RoseNeon")
            {
                primary = Color.FromArgb(244, 63, 94);
                secondary = Color.FromArgb(168, 85, 247);
                glow = Color.FromArgb(253, 164, 175);
            }
            else
            {
                primary = Color.FromArgb(59, 130, 246);
                secondary = Color.FromArgb(34, 211, 238);
                glow = Color.FromArgb(96, 165, 250);
            }
        }

        private static VeilParticle[] InitParticles(int w, int h)
        {
            int count = 44;
            VeilParticle[] arr = new VeilParticle[count];
            Random rng = new Random(Environment.TickCount ^ (w * 31 + h));
            for (int i = 0; i < count; i++)
            {
                arr[i] = new VeilParticle
                {
                    X = (float)(rng.NextDouble() * Math.Max(640, w)),
                    Y = (float)(rng.NextDouble() * Math.Max(480, h)),
                    Vx = (float)((rng.NextDouble() - 0.5) * 0.9),
                    Vy = (float)(-0.35 - rng.NextDouble() * 0.85),
                    Size = (float)(1.8 + rng.NextDouble() * 3.4),
                    Phase = (float)(rng.NextDouble() * Math.PI * 2.0),
                    Depth = (float)(0.25 + rng.NextDouble() * 0.95)
                };
            }
            return arr;
        }

        private void OnCurtainSurfaceClicked(Point pt, MouseButtons btn)
        {
            if (!_isPrimary || _remoteClickThrough || _phase == VerifyPhase.UnlockAnimating) return;
            if (btn != MouseButtons.Left) return;

            _ripples.Add(new ClickRipple { X = pt.X, Y = pt.Y, Age = 0f });
            if (_ripples.Count > 6) _ripples.RemoveAt(0);

            if (_phase == VerifyPhase.IdleTap)
            {
                StartClickPhoneVerifyAsync();
            }
            else if (_inlinePinActive)
            {
                FocusPinBox();
            }
        }

        private void TriggerShake()
        {
            _shakeRemaining = 0.28f;
        }

        public void BeginUnlockAnimation()
        {
            if (IsDisposed) return;
            _phase = VerifyPhase.UnlockAnimating;
            _unlockAnimProgress = 0f;
            if (_isPrimary)
            {
                if (_lblTitle != null)
                {
                    _lblTitle.ForeColor = Color.FromArgb(74, 222, 128);
                    _lblTitle.Text = I18n.T("✓ 验证通过 · 正在拉开防窥幕...", "✓ Verified · Unveiling Desktop...");
                }
                if (_lblError != null) _lblError.Text = "";
                UpdatePhaseControls();
            }
            Invalidate();
        }

        private async void StartClickPhoneVerifyAsync()
        {
            if (!_isPrimary || _remoteClickThrough || _verifyInFlight || _phase == VerifyPhase.UnlockAnimating) return;
            _verifyInFlight = true;
            _phase = VerifyPhase.VerifyingPhone;
            _inlinePinActive = false;
            if (_lblError != null) _lblError.Text = "";
            if (_card != null)
            {
                _ripples.Add(new ClickRipple { X = ClientSize.Width / 2f, Y = ClientSize.Height / 2f, Age = 0f });
            }
            UpdatePhaseControls();
            UpdateStatus();

            try
            {
                GuardController.ClickVerifyResult res = await _controller.VerifyPhoneForClickUnlockAsync();
                if (IsDisposed || !Visible || !_controller.IsLocked) return;

                if (res.Verified)
                {
                    _controller.StartAnimatedUnlock(res.Detail, false);
                    return;
                }

                TriggerShake();
                SwitchToPinMode(
                    string.Format(I18n.T("未感应到附近手机（{0}）· 请直接输入 PIN 或点重试", "Phone not nearby ({0}) · Enter PIN or retry"), res.Detail),
                    true);
            }
            catch
            {
                if (!IsDisposed && Visible && _controller.IsLocked)
                {
                    TriggerShake();
                    SwitchToPinMode(I18n.T("蓝牙验证暂不可用 · 请直接输入 PIN 解锁", "Bluetooth check unavailable · Enter PIN here"), true);
                }
            }
            finally
            {
                _verifyInFlight = false;
            }
        }

        private void SwitchToPinMode(string reasonMsg, bool showAsWarning)
        {
            if (!_isPrimary || IsDisposed) return;
            _phase = VerifyPhase.PinFallback;
            _inlinePinActive = true;
            _controller.SetInlinePinGuard(true);
            UpdatePhaseControls();
            if (_lblError != null)
            {
                _lblError.ForeColor = showAsWarning ? Color.FromArgb(251, 191, 36) : Color.FromArgb(148, 163, 184);
                _lblError.Text = reasonMsg ?? "";
            }
            FocusPinBox();
        }

        private void SetClickThroughStyle(bool clickThrough)
        {
            try
            {
                int exStyle = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                if (clickThrough)
                    NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT);
                else
                    NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, (exStyle | NativeMethods.WS_EX_LAYERED) & ~NativeMethods.WS_EX_TRANSPARENT);
            }
            catch { }
        }

        private void ApplyCaptureAndClickThroughModes()
        {
            try
            {
                if (_controller.Config.RemoteCapturePassthrough || _remoteClickThrough)
                {
                    NativeMethods.SetWindowDisplayAffinity(Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
                }
            }
            catch { }

            if (_remoteClickThrough && !_inlinePinActive)
            {
                SetClickThroughStyle(true);
            }
        }

        public void EnterInlinePinMode()
        {
            if (!_isPrimary || IsDisposed || !Visible) return;
            _phase = VerifyPhase.PinFallback;
            _inlinePinActive = true;
            if (_remoteClickThrough) SetClickThroughStyle(false);
            _controller.SetInlinePinGuard(true);
            UpdatePhaseControls();
            if (_lblError != null) _lblError.Text = "";
            if (_txtPin != null) _txtPin.Clear();
            FocusPinBox();
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 120;
            t.Tick += (ts, te) =>
            {
                t.Stop();
                t.Dispose();
                if (!IsDisposed && Visible && _inlinePinActive) FocusPinBox();
            };
            t.Start();
        }

        public void ExitInlinePinMode()
        {
            if (!_isPrimary || !_remoteClickThrough || IsDisposed) return;
            _inlinePinActive = false;
            if (_txtPin != null) _txtPin.Clear();
            if (_lblError != null) _lblError.Text = "";
            UpdatePhaseControls();
            SetClickThroughStyle(true);
            _controller.SetInlinePinGuard(false);
        }

        private void UpdatePhaseControls()
        {
            if (!_isPrimary || IsDisposed) return;
            bool isUnlocking = (_phase == VerifyPhase.UnlockAnimating);
            bool showTap = (!_remoteClickThrough && (_phase == VerifyPhase.IdleTap || _phase == VerifyPhase.VerifyingPhone));
            bool showPin = (_inlinePinActive && !isUnlocking && (_phase == VerifyPhase.PinFallback || _remoteClickThrough));

            if (_btnTapVerify != null)
            {
                _btnTapVerify.Visible = showTap;
                _btnTapVerify.Enabled = (_phase == VerifyPhase.IdleTap);
                _btnTapVerify.BackColor = (_phase == VerifyPhase.VerifyingPhone) ? Color.FromArgb(30, 64, 175) : _accentPrimary;
                _btnTapVerify.Text = (_phase == VerifyPhase.VerifyingPhone)
                    ? I18n.T("正在感应附近手机...", "Verifying phone nearby...")
                    : I18n.T("点击验证手机解锁（或按空格）", "Tap to Verify Phone & Unlock (Space)");
            }
            if (_btnSwitchToPin != null)
            {
                _btnSwitchToPin.Visible = showTap;
            }
            if (_pinWrap != null) _pinWrap.Visible = showPin;
            if (_btnUnlock != null) _btnUnlock.Visible = showPin;
            if (_btnRetryPhone != null) _btnRetryPhone.Visible = (showPin && !_remoteClickThrough && !_persistentManual && _controller.Config.ClickToVerifyUnlock);
            if (_btnCancelInline != null) _btnCancelInline.Visible = (showPin && _remoteClickThrough);

            if (isUnlocking && _lblHint != null)
            {
                _lblHint.ForeColor = Color.FromArgb(134, 239, 172);
                _lblHint.Text = I18n.T("✦ 桌面会话全程未中断 · 欢迎回来！", "✦ Active desktop never paused · Welcome back!");
            }
            else if (!showPin && _remoteClickThrough && _lblHint != null)
            {
                _lblHint.ForeColor = Color.FromArgb(148, 163, 184);
                _lblHint.Text = I18n.T("解锁方式：按 Win+Alt+U（或 Ctrl+Alt+Shift+U）在本屏输入 PIN 解锁",
                    "To unlock: press Win+Alt+U (or Ctrl+Alt+Shift+U) to enter PIN right here");
            }
            else if (showTap && _lblHint != null)
            {
                _lblHint.ForeColor = _accentGlow;
                _lblHint.Text = (_phase == VerifyPhase.VerifyingPhone)
                    ? I18n.T("● 正在检测蓝牙信号与近场距离 · 也可直接键入 PIN", "● Checking nearby phone Bluetooth · or start typing PIN anytime")
                    : I18n.T("点击屏幕任意位置 / 按空格验证手机 · 直接打字可输 PIN", "Click anywhere or press Space to verify phone · Start typing for PIN");
            }
            else
            {
                UpdateFocusVisual();
            }
        }

        private void BuildSecondaryUi()
        {
            Label lbl = new Label();
            lbl.BackColor = Color.Transparent;
            lbl.Text = I18n.T("NearVeil · 屏幕已遮罩（AI 与后台任务持续运行）", "NearVeil · Screen Veiled (AI & Background Tasks Running)");
            lbl.ForeColor = Color.FromArgb(148, 163, 184);
            lbl.Font = UiTheme.FontUi(13f, FontStyle.Regular);
            lbl.AutoSize = true;
            Controls.Add(lbl);
            _lblTitle = lbl;
        }

        private void BuildPrimaryUi()
        {
            _card = new DoubleBufferedPanel();
            _card.Size = new Size(560, 444);
            _card.BackColor = Color.FromArgb(16, 22, 36);
            _card.MouseDown += (s, e) => OnCurtainSurfaceClicked(new Point(_card.Left + e.X, _card.Top + e.Y), e.Button);
            _card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color borderCol = (_phase == VerifyPhase.UnlockAnimating)
                    ? Color.FromArgb(34, 197, 94)
                    : ((_phase == VerifyPhase.VerifyingPhone) ? _accentSecondary : Color.FromArgb(120, _accentPrimary));
                using (Pen pen = new Pen(borderCol, (_phase == VerifyPhase.VerifyingPhone || _phase == VerifyPhase.UnlockAnimating) ? 2f : 1.2f))
                {
                    e.Graphics.DrawRectangle(pen, 1, 1, _card.Width - 3, _card.Height - 3);
                }
                using (LinearGradientBrush accentBar = new LinearGradientBrush(
                    new Rectangle(0, 0, _card.Width, 4), _accentPrimary, _accentSecondary, 0f))
                {
                    e.Graphics.FillRectangle(accentBar, 0, 0, _card.Width, 4);
                }
            };
            Controls.Add(_card);

            _lblTime = new Label();
            _lblTime.BackColor = Color.Transparent;
            _lblTime.Font = new Font("Segoe UI Light", 54f, FontStyle.Regular);
            _lblTime.ForeColor = Color.FromArgb(248, 250, 252);
            _lblTime.TextAlign = ContentAlignment.MiddleCenter;
            _lblTime.Bounds = new Rectangle(20, 22, 520, 88);
            _lblTime.MouseDown += (s, e) => OnCurtainSurfaceClicked(new Point(_card.Left + _lblTime.Left + e.X, _card.Top + _lblTime.Top + e.Y), e.Button);
            _card.Controls.Add(_lblTime);

            _lblDate = new Label();
            _lblDate.BackColor = Color.Transparent;
            _lblDate.Font = UiTheme.FontUi(11f, FontStyle.Regular);
            _lblDate.ForeColor = Color.FromArgb(148, 163, 184);
            _lblDate.TextAlign = ContentAlignment.MiddleCenter;
            _lblDate.Bounds = new Rectangle(20, 110, 520, 26);
            _card.Controls.Add(_lblDate);

            string customGreet = (_controller.Config.CustomGreeting ?? "").Trim();
            _lblTitle = new Label();
            _lblTitle.BackColor = Color.Transparent;
            _lblTitle.Text = !string.IsNullOrEmpty(customGreet)
                ? ("NearVeil · " + customGreet)
                : (_persistentManual
                    ? I18n.T("NearVeil · 下班持久锁（UU 远程穿透 · 禁自动解锁）", "NearVeil · Persistent Lock (Remote-Ready)")
                    : (_controller.Config.ClickToVerifyUnlock
                        ? I18n.T("NearVeil · 轻点验证手机或密码解锁", "NearVeil · Tap to Verify Phone or PIN")
                        : I18n.T("NearVeil · 离开锁屏（手机回来自动解 / 同屏输 PIN）", "NearVeil · Privacy Veil (Auto-Unlock or PIN)")));
            _lblTitle.Font = UiTheme.FontUi(12.2f, FontStyle.Bold);
            _lblTitle.ForeColor = _persistentManual ? Color.FromArgb(251, 191, 36) : _accentGlow;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.Bounds = new Rectangle(20, 150, 520, 30);
            _card.Controls.Add(_lblTitle);

            _lblStatus = new Label();
            _lblStatus.BackColor = Color.Transparent;
            _lblStatus.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);
            _lblStatus.ForeColor = Color.FromArgb(203, 213, 225);
            _lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            _lblStatus.Bounds = new Rectangle(24, 184, 512, 42);
            _card.Controls.Add(_lblStatus);

            _lblSessionNote = new Label();
            _lblSessionNote.BackColor = Color.Transparent;
            _lblSessionNote.UseMnemonic = false;
            _lblSessionNote.Text = _remoteClickThrough
                ? I18n.T("● 远程控 AI 已就绪（UU/ToDesk 正常操作桌面，旁人只见锁屏）", "● Remote-control AI ready (remote desktop sees real screen; onlookers see veil)")
                : (_controller.Config.AntiBumpInputShield
                    ? I18n.T("● AI Agent 与自动化持续运行 · 物理防误触护盾已开启（放行 AI 注入输入）", "● AI agents & GUI bots keep running · Physical anti-bump shield ON (INJECTED passes)")
                    : I18n.T("● 桌面会话保持活跃 · AI Agent 与后台界面自动化持续运行", "● Desktop session stays active — AI agents & GUI automation keep running"));
            _lblSessionNote.Font = UiTheme.FontUi(9.1f, FontStyle.Regular);
            _lblSessionNote.ForeColor = Color.FromArgb(74, 222, 128);
            _lblSessionNote.TextAlign = ContentAlignment.MiddleCenter;
            _lblSessionNote.Bounds = new Rectangle(20, 232, 520, 26);
            _card.Controls.Add(_lblSessionNote);

            _lblHint = new Label();
            _lblHint.BackColor = Color.Transparent;
            _lblHint.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblHint.ForeColor = Color.FromArgb(148, 163, 184);
            _lblHint.TextAlign = ContentAlignment.MiddleCenter;
            _lblHint.Bounds = new Rectangle(20, 272, 520, 26);
            _card.Controls.Add(_lblHint);

            _btnTapVerify = new Button();
            _btnTapVerify.TabStop = false;
            _btnTapVerify.FlatStyle = FlatStyle.Flat;
            _btnTapVerify.FlatAppearance.BorderSize = 0;
            _btnTapVerify.BackColor = _accentPrimary;
            _btnTapVerify.ForeColor = Color.White;
            _btnTapVerify.Font = UiTheme.FontUi(10.5f, FontStyle.Bold);
            _btnTapVerify.Cursor = Cursors.Hand;
            _btnTapVerify.Bounds = new Rectangle(110, 308, 340, 44);
            _btnTapVerify.Click += (s, e) => StartClickPhoneVerifyAsync();
            _card.Controls.Add(_btnTapVerify);

            _btnSwitchToPin = new Button();
            _btnSwitchToPin.TabStop = false;
            _btnSwitchToPin.Text = I18n.T("改用 PIN 密码解锁", "Use PIN Instead");
            _btnSwitchToPin.FlatStyle = FlatStyle.Flat;
            _btnSwitchToPin.FlatAppearance.BorderSize = 0;
            _btnSwitchToPin.BackColor = Color.Transparent;
            _btnSwitchToPin.ForeColor = Color.FromArgb(148, 163, 184);
            _btnSwitchToPin.Font = UiTheme.FontUi(8.8f, FontStyle.Underline);
            _btnSwitchToPin.Cursor = Cursors.Hand;
            _btnSwitchToPin.Bounds = new Rectangle(190, 358, 180, 26);
            _btnSwitchToPin.Click += (s, e) => SwitchToPinMode("", false);
            _card.Controls.Add(_btnSwitchToPin);

            bool hasPin = !string.IsNullOrEmpty(_controller.Config.PinHash);
            if (hasPin)
            {
                bool hasThirdBtn = _remoteClickThrough || (!_persistentManual && _controller.Config.ClickToVerifyUnlock);
                int startX = hasThirdBtn ? 70 : 134;
                _pinWrap = new System.Windows.Forms.Panel();
                _pinWrap.Bounds = new Rectangle(startX, 310, 194, 40);
                _pinWrap.BackColor = UiTheme.StatusAmber;
                _pinWrap.Padding = new Padding(2);
                _pinWrap.MouseDown += (s, e) => FocusPinBox();
                _card.Controls.Add(_pinWrap);

                _txtPin = new TextBox();
                _txtPin.PasswordChar = '●';
                _txtPin.ImeMode = ImeMode.Disable;
                _txtPin.Font = new Font("Segoe UI", 13.5f, FontStyle.Regular);
                _txtPin.BackColor = Color.FromArgb(11, 15, 23);
                _txtPin.ForeColor = Color.White;
                _txtPin.BorderStyle = BorderStyle.None;
                _txtPin.TextAlign = HorizontalAlignment.Center;
                _txtPin.Dock = DockStyle.Fill;
                _txtPin.GotFocus += (s, e) => UpdateFocusVisual();
                _txtPin.LostFocus += (s, e) => UpdateFocusVisual();
                _txtPin.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryManualUnlock(); }
                    else if (e.KeyCode == Keys.Escape && _remoteClickThrough) { e.SuppressKeyPress = true; ExitInlinePinMode(); }
                };
                _pinWrap.Controls.Add(_txtPin);

                _btnUnlock = new Button();
                _btnUnlock.TabStop = false;
                _btnUnlock.Text = I18n.T("解锁", "Unlock");
                UiTheme.StylePrimaryButton(_btnUnlock);
                _btnUnlock.BackColor = _accentPrimary;
                _btnUnlock.Bounds = new Rectangle(startX + 204, 312, 92, 36);
                _btnUnlock.Click += (s, e) => TryManualUnlock();
                _card.Controls.Add(_btnUnlock);

                if (_remoteClickThrough)
                {
                    _btnCancelInline = new Button();
                    _btnCancelInline.TabStop = false;
                    _btnCancelInline.Text = I18n.T("返回穿透", "Back");
                    UiTheme.StyleSecondaryButton(_btnCancelInline);
                    _btnCancelInline.Bounds = new Rectangle(startX + 304, 312, 108, 36);
                    _btnCancelInline.Click += (s, e) => ExitInlinePinMode();
                    _card.Controls.Add(_btnCancelInline);
                }
                else if (!_persistentManual && _controller.Config.ClickToVerifyUnlock)
                {
                    _btnRetryPhone = new Button();
                    _btnRetryPhone.TabStop = false;
                    _btnRetryPhone.Text = I18n.T("重试感应手机", "Retry Phone");
                    UiTheme.StyleSecondaryButton(_btnRetryPhone);
                    _btnRetryPhone.Bounds = new Rectangle(startX + 304, 312, 112, 36);
                    _btnRetryPhone.Click += (s, e) => StartClickPhoneVerifyAsync();
                    _card.Controls.Add(_btnRetryPhone);
                }
            }
            else
            {
                _btnUnlock = new Button();
                _btnUnlock.TabStop = false;
                _btnUnlock.Text = I18n.T("手动解锁（蓝牙失效兜底）", "Unlock Manually");
                UiTheme.StylePrimaryButton(_btnUnlock);
                _btnUnlock.BackColor = _accentPrimary;
                _btnUnlock.Bounds = new Rectangle(160, 312, 240, 36);
                _btnUnlock.Click += (s, e) => TryManualUnlock();
                _card.Controls.Add(_btnUnlock);
            }

            _lblError = new Label();
            _lblError.BackColor = Color.Transparent;
            _lblError.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblError.ForeColor = Color.FromArgb(248, 113, 113);
            _lblError.TextAlign = ContentAlignment.MiddleCenter;
            _lblError.Bounds = new Rectangle(24, 390, 512, 28);
            _card.Controls.Add(_lblError);
        }

        private void CenterCard()
        {
            if (_isPrimary && _card != null)
            {
                _cardBaseLocation = new Point(
                    Math.Max(0, (ClientSize.Width - _card.Width) / 2),
                    Math.Max(0, (ClientSize.Height - _card.Height) / 2));
                _card.Location = _cardBaseLocation;
                try
                {
                    if (IsHandleCreated && _card.IsHandleCreated)
                    {
                        _controller.UpdatePrimaryCardScreenBounds(_card.RectangleToScreen(_card.ClientRectangle));
                        _controller.UpdatePrimaryScreenBounds(Bounds);
                    }
                }
                catch { }
            }
            else if (!_isPrimary && _lblTitle != null)
            {
                _lblTitle.Location = new Point(
                    Math.Max(0, (ClientSize.Width - _lblTitle.Width) / 2),
                    Math.Max(0, (ClientSize.Height - _lblTitle.Height) / 2));
            }
        }

        public void FocusCurtainWindow()
        {
            if (!_isPrimary || IsDisposed || !Visible) return;
            if (_inlinePinActive)
            {
                FocusPinBox();
            }
            else if (!_remoteClickThrough)
            {
                NativeMethods.ForceForegroundWindow(Handle);
                Activate();
            }
        }

        public void FocusPinBox()
        {
            if (!_isPrimary || IsDisposed || !Visible) return;
            if (!_inlinePinActive)
            {
                SwitchToPinMode("", false);
                return;
            }
            NativeMethods.ForceForegroundWindow(Handle);
            Activate();
            if (_txtPin != null && !_txtPin.IsDisposed) _txtPin.Focus();
            UpdateFocusVisual();
        }

        private void UpdateFocusVisual()
        {
            if (!_isPrimary || !_inlinePinActive || IsDisposed || _lblHint == null) return;
            if (_txtPin == null || _pinWrap == null)
            {
                _lblHint.ForeColor = Color.FromArgb(148, 163, 184);
                _lblHint.Text = I18n.T("未设 PIN · 可点击下方按钮或按 Win+Alt+U 手动解锁", "No PIN set — click below or press Win+Alt+U to unlock");
                return;
            }
            bool focused = _txtPin.Focused && NativeMethods.GetForegroundWindow() == Handle;
            _pinWrap.BackColor = focused ? _accentPrimary : UiTheme.StatusAmber;
            _lblHint.ForeColor = focused ? _accentGlow : Color.FromArgb(251, 191, 36);
            _lblHint.Text = focused
                ? I18n.T("✓ 同屏密码框已锁定焦点，直接输 PIN 按回车解锁", "✓ Same-window PIN box focused — type PIN + Enter anytime")
                : I18n.T("⚠ 请点击密码框聚焦（后台误输入已自动拦截）", "⚠ Click PIN box to focus (background typing blocked)");
        }

        private void TryManualUnlock()
        {
            if (!string.IsNullOrEmpty(_controller.Config.PinHash))
            {
                string pin = _txtPin != null ? _txtPin.Text : "";
                if (!SecurityHelper.VerifyPin(pin, _controller.Config))
                {
                    TriggerShake();
                    if (_lblError != null)
                    {
                        _lblError.ForeColor = Color.FromArgb(248, 113, 113);
                        _lblError.Text = I18n.T("PIN 不正确，请重试", "Incorrect PIN, try again");
                    }
                    if (_txtPin != null) { _txtPin.Clear(); _txtPin.Focus(); }
                    return;
                }
            }
            _controller.StartAnimatedUnlock(I18n.T("手动解锁", "Manual unlock"), true);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_isPrimary && _inlinePinActive && _txtPin != null && !_txtPin.Focused && keyData != Keys.Escape)
            {
                FocusPinBox();
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (IsDisposed || !Visible) return;
            float dt = 0.025f;
            _animTime += dt;

            float speedMul = (_phase == VerifyPhase.VerifyingPhone) ? 2.6f : ((_phase == VerifyPhase.UnlockAnimating) ? 5.2f : 1.0f);
            int cw = Math.Max(1, ClientSize.Width);
            int ch = Math.Max(1, ClientSize.Height);
            float cx = cw * 0.5f;
            float cy = ch * 0.5f;

            for (int i = 0; i < _particles.Length; i++)
            {
                VeilParticle p = _particles[i];
                if (_theme == "StarfieldWarp")
                {
                    float dx = p.X - cx;
                    float dy = p.Y - cy;
                    if (Math.Abs(dx) < 1f && Math.Abs(dy) < 1f) { dx = 2f; dy = 1f; }
                    float radial = (0.014f + 0.024f * p.Depth) * speedMul;
                    p.X += dx * radial;
                    p.Y += dy * radial;
                    if (p.X < 0 || p.X > cw || p.Y < 0 || p.Y > ch)
                    {
                        double ang = p.Phase + _animTime * 1.7;
                        float r = 18f + (i % 9) * 14f;
                        p.X = cx + (float)(Math.Cos(ang) * r);
                        p.Y = cy + (float)(Math.Sin(ang) * r);
                    }
                }
                else if (_theme == "NeonCurtain")
                {
                    p.Y += (1.1f + p.Depth * 1.6f) * speedMul;
                    if (p.Y > ch + 10) { p.Y = -10; p.X = (p.X + 97f) % cw; }
                }
                else
                {
                    p.X += p.Vx * speedMul + (float)Math.Sin(_animTime * 0.9f + p.Phase) * 0.35f;
                    p.Y += p.Vy * speedMul;
                    if (p.Y < -8) { p.Y = ch + 8; p.X = (p.X + 131f) % cw; }
                    if (p.X < -8) p.X = cw + 8;
                    else if (p.X > cw + 8) p.X = -8;
                }
                _particles[i] = p;
            }

            for (int i = _ripples.Count - 1; i >= 0; i--)
            {
                ClickRipple r = _ripples[i];
                r.Age += dt;
                if (r.Age > 0.95f) _ripples.RemoveAt(i);
                else _ripples[i] = r;
            }

            if (_isPrimary && _card != null && _shakeRemaining > 0f)
            {
                _shakeRemaining = Math.Max(0f, _shakeRemaining - dt);
                int dx = _shakeRemaining > 0f ? (int)Math.Round(Math.Sin(_shakeRemaining * 55f) * 10f * (_shakeRemaining / 0.28f)) : 0;
                _card.Location = new Point(_cardBaseLocation.X + dx, _cardBaseLocation.Y);
            }

            if (_phase == VerifyPhase.UnlockAnimating)
            {
                _unlockAnimProgress = Math.Min(1f, _unlockAnimProgress + dt / 0.42f);
                float ease = 1f - (1f - _unlockAnimProgress) * (1f - _unlockAnimProgress);
                try { Opacity = Math.Max(0.02, _baseOpacity * (1.0 - ease * 0.96)); } catch { }
                if (_isPrimary && _card != null)
                {
                    int lift = (int)(ease * 42f);
                    _card.Location = new Point(_cardBaseLocation.X, _cardBaseLocation.Y - lift);
                }
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            float cx = w * 0.5f;
            float cy = h * 0.5f;

            using (SolidBrush bg = new SolidBrush(Color.FromArgb(9, 13, 22)))
                g.FillRectangle(bg, 0, 0, w, h);

            if (_theme == "AuroraWave")
            {
                PaintAuroraWave(g, w, h);
            }
            else if (_theme == "RadarPulse")
            {
                PaintRadarPulse(g, w, h, cx, cy);
            }
            else if (_theme == "NeonCurtain")
            {
                PaintNeonCurtain(g, w, h);
            }
            else if (_theme == "StarfieldWarp")
            {
                PaintStarfieldWarp(g, cx, cy);
            }
            else
            {
                PaintMinimalFade(g, cx, cy);
            }

            if (_phase == VerifyPhase.VerifyingPhone || _phase == VerifyPhase.UnlockAnimating)
            {
                Color ringCol = (_phase == VerifyPhase.UnlockAnimating) ? Color.FromArgb(74, 222, 128) : _accentSecondary;
                for (int k = 0; k < 3; k++)
                {
                    float t = ((_animTime * 1.15f + k * 0.33f) % 1f);
                    float radius = 150f + t * 290f;
                    int alpha = Math.Max(0, Math.Min(180, (int)((1f - t) * 165f)));
                    using (Pen p = new Pen(Color.FromArgb(alpha, ringCol), 2.5f))
                        g.DrawEllipse(p, cx - radius, cy - radius, radius * 2f, radius * 2f);
                }
            }

            foreach (ClickRipple r in _ripples)
            {
                float t = Math.Min(1f, r.Age / 0.95f);
                float rad = 14f + t * 180f;
                int alpha = Math.Max(0, (int)((1f - t) * 170f));
                using (Pen p = new Pen(Color.FromArgb(alpha, _accentGlow), 2.2f))
                    g.DrawEllipse(p, r.X - rad, r.Y - rad, rad * 2f, rad * 2f);
            }
        }

        private void PaintAuroraWave(Graphics g, int w, int h)
        {
            for (int band = 0; band < 3; band++)
            {
                PointF[] pts = new PointF[16];
                float baseY = h * (0.20f + band * 0.28f);
                float amp = 38f + band * 16f;
                for (int i = 0; i < pts.Length; i++)
                {
                    float x = (float)i / (pts.Length - 1) * w;
                    float y = baseY + (float)Math.Sin(_animTime * (0.85f + band * 0.25f) + i * 0.65f + band) * amp;
                    pts[i] = new PointF(x, y);
                }
                Color c = (_phase == VerifyPhase.UnlockAnimating) ? Color.FromArgb(52, 211, 153) : ((band % 2 == 0) ? _accentPrimary : _accentSecondary);
                int alpha = (_phase == VerifyPhase.UnlockAnimating) ? 95 : 46;
                using (Pen pen = new Pen(Color.FromArgb(alpha, c), 44f - band * 8f))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawCurve(pen, pts, 0.5f);
                }
            }
            for (int i = 0; i < _particles.Length; i++)
            {
                VeilParticle p = _particles[i];
                int a = 70 + (int)((Math.Sin(_animTime * 2.2f + p.Phase) * 0.5 + 0.5) * 120);
                using (SolidBrush br = new SolidBrush(Color.FromArgb(a, i % 3 == 0 ? _accentGlow : Color.White)))
                    g.FillEllipse(br, p.X, p.Y, p.Size, p.Size);
            }
        }

        private void PaintRadarPulse(Graphics g, int w, int h, float cx, float cy)
        {
            float maxR = Math.Min(w, h) * 0.48f;
            for (int r = 1; r <= 5; r++)
            {
                float rad = maxR * r / 5f;
                using (Pen pen = new Pen(Color.FromArgb(32, _accentPrimary), 1.2f))
                    g.DrawEllipse(pen, cx - rad, cy - rad, rad * 2f, rad * 2f);
            }
            float sweepDeg = (_animTime * ((_phase == VerifyPhase.VerifyingPhone) ? 185f : 58f)) % 360f;
            using (SolidBrush wedge = new SolidBrush(Color.FromArgb(34, _accentSecondary)))
                g.FillPie(wedge, cx - maxR, cy - maxR, maxR * 2f, maxR * 2f, sweepDeg, 36f);

            float pulseT = (_animTime * 0.55f) % 1f;
            float pRad = pulseT * maxR;
            using (Pen pulsePen = new Pen(Color.FromArgb((int)((1f - pulseT) * 140), _accentGlow), 2f))
                g.DrawEllipse(pulsePen, cx - pRad, cy - pRad, pRad * 2f, pRad * 2f);

            for (int i = 0; i < _particles.Length; i++)
            {
                VeilParticle p = _particles[i];
                using (SolidBrush br = new SolidBrush(Color.FromArgb(95, _accentGlow)))
                    g.FillEllipse(br, p.X, p.Y, 2.5f, 2.5f);
            }
        }

        private void PaintNeonCurtain(Graphics g, int w, int h)
        {
            float splitOffset = (_phase == VerifyPhase.UnlockAnimating) ? (_unlockAnimProgress * w * 0.52f) : 0f;
            int stripes = 12;
            float stripeW = (float)w / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float shift = (i < stripes / 2) ? -splitOffset : splitOffset;
                float x = i * stripeW + shift;
                int a = 14 + (int)((Math.Sin(_animTime * 1.4f + i * 0.8f) * 0.5 + 0.5) * 26);
                using (SolidBrush br = new SolidBrush(Color.FromArgb(a, i % 2 == 0 ? _accentPrimary : _accentSecondary)))
                    g.FillRectangle(br, x, 0, stripeW - 4, h);
            }
            if (splitOffset > 2f)
            {
                using (Pen seam = new Pen(Color.FromArgb(200, Color.FromArgb(74, 222, 128)), 4f))
                {
                    g.DrawLine(seam, w * 0.5f - splitOffset, 0, w * 0.5f - splitOffset, h);
                    g.DrawLine(seam, w * 0.5f + splitOffset, 0, w * 0.5f + splitOffset, h);
                }
            }
            for (int i = 0; i < _particles.Length; i++)
            {
                VeilParticle p = _particles[i];
                using (Pen streak = new Pen(Color.FromArgb(115, i % 2 == 0 ? _accentSecondary : _accentPrimary), 1.8f))
                    g.DrawLine(streak, p.X, p.Y, p.X, p.Y + 12f + p.Depth * 14f);
            }
        }

        private void PaintStarfieldWarp(Graphics g, float cx, float cy)
        {
            float stretch = (_phase == VerifyPhase.VerifyingPhone) ? 0.10f : ((_phase == VerifyPhase.UnlockAnimating) ? 0.22f : 0.03f);
            for (int i = 0; i < _particles.Length; i++)
            {
                VeilParticle p = _particles[i];
                float dx = p.X - cx;
                float dy = p.Y - cy;
                int a = Math.Min(230, (int)(90 + p.Depth * 130));
                Color c = (i % 4 == 0) ? _accentGlow : Color.White;
                using (Pen trail = new Pen(Color.FromArgb(a, c), 1.2f + p.Depth * 1.4f))
                    g.DrawLine(trail, p.X, p.Y, p.X - dx * stretch, p.Y - dy * stretch);
            }
        }

        private void PaintMinimalFade(Graphics g, float cx, float cy)
        {
            float breath = (float)(Math.Sin(_animTime * 1.3f) * 0.5 + 0.5);
            float rad = 260f + breath * 50f;
            using (Pen halo = new Pen(Color.FromArgb(28 + (int)(breath * 28), _accentPrimary), 24f))
                g.DrawEllipse(halo, cx - rad, cy - rad, rad * 2f, rad * 2f);
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            UpdateStatus();
            if (_isPrimary && _inlinePinActive && _phase != VerifyPhase.UnlockAnimating && !IsDisposed && Visible && NativeMethods.GetForegroundWindow() != Handle)
            {
                FocusPinBox();
            }
            UpdateFocusVisual();
            if (!IsDisposed && Visible && _phase != VerifyPhase.UnlockAnimating)
            {
                NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
        }

        private void UpdateStatus()
        {
            if (!_isPrimary) return;
            DateTime now = DateTime.Now;
            _lblTime.Text = now.ToString("HH:mm:ss");
            _lblDate.Text = I18n.IsZh
                ? now.ToString("yyyy年MM月dd日  dddd")
                : now.ToString("dddd, MMM dd, yyyy", CultureInfo.InvariantCulture);
            if (_phase != VerifyPhase.UnlockAnimating)
                _lblStatus.Text = _controller.GetLockScreenStatusText();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_controller.AllowCurtainClose && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            if (_uiTimer != null) { _uiTimer.Stop(); _uiTimer.Dispose(); _uiTimer = null; }
            if (_animTimer != null) { _animTimer.Stop(); _animTimer.Dispose(); _animTimer = null; }
            base.OnFormClosing(e);
        }
    }

    public class HotkeyWindow : NativeWindow, IDisposable
    {
        public event Action<int> HotkeyPressed;
        public const int ID_LOCK_PERSIST = 1001;
        public const int ID_UNLOCK_LEGACY = 1002;
        public const int ID_LOCK_SMART = 1003;
        public const int ID_LOCK_PERSIST_WIN = 1004;
        public const int ID_UNLOCK_WIN = 1005;

        public bool WinAltLRegistered { get; private set; }
        public bool WinAltURegistered { get; private set; }
        public bool WinAltShiftLRegistered { get; private set; }

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
            // Primary ergonomic hotkeys (feel like Win+L, zero IDE/browser conflict)
            WinAltLRegistered = NativeMethods.RegisterHotKey(Handle, ID_LOCK_SMART,
                NativeMethods.MOD_WIN | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.L);
            WinAltURegistered = NativeMethods.RegisterHotKey(Handle, ID_UNLOCK_WIN,
                NativeMethods.MOD_WIN | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.U);
            WinAltShiftLRegistered = NativeMethods.RegisterHotKey(Handle, ID_LOCK_PERSIST_WIN,
                NativeMethods.MOD_WIN | NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.L);
            // Legacy hotkeys preserved for backwards compatibility
            NativeMethods.RegisterHotKey(Handle, ID_LOCK_PERSIST,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.L);
            NativeMethods.RegisterHotKey(Handle, ID_UNLOCK_LEGACY,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.U);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY && HotkeyPressed != null) HotkeyPressed(m.WParam.ToInt32());
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(Handle, ID_LOCK_PERSIST);
                NativeMethods.UnregisterHotKey(Handle, ID_UNLOCK_LEGACY);
                NativeMethods.UnregisterHotKey(Handle, ID_LOCK_SMART);
                NativeMethods.UnregisterHotKey(Handle, ID_LOCK_PERSIST_WIN);
                NativeMethods.UnregisterHotKey(Handle, ID_UNLOCK_WIN);
                DestroyHandle();
            }
        }
    }

    public class GuardController : IDisposable
    {
        public string BaseDir { get; private set; }
        public string ConfigPath { get; private set; }
        public string ExePath { get; private set; }
        public AppConfig Config { get; private set; }
        public bool IsLocked { get; private set; }
        public bool IsManualPersistentLock { get; private set; }
        public bool IsRemoteClickThrough { get; private set; }
        public bool IsAutoUnlockArmed { get; private set; }
        public bool IsCalibrating { get; set; }
        public bool AllowCurtainClose { get; private set; }

        public event Action<int> LiveTargetRssiReceived;

        public int EffectiveRssi { get; private set; }
        public DateTime LastBlePacketTime { get; private set; }
        public DateTime LastSeenTime { get; private set; }
        public string LastStateMessage { get; private set; }
        public string CliLangOverride { get; private set; }

        private readonly object _logLock = new object();
        private readonly List<string> _logs = new List<string>();
        private readonly object _bleLock = new object();
        private readonly Dictionary<ulong, DeviceCandidate> _discoveredBle = new Dictionary<ulong, DeviceCandidate>();
        private readonly List<RssiSample> _rssiSamples = new List<RssiSample>();

        private BluetoothLEAdvertisementWatcher _watcher;
        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _mnuToggle;
        private ToolStripMenuItem _mnuStatus;
        private HotkeyWindow _hotkeyWindow;
        private System.Windows.Forms.Timer _tickTimer;
        private List<LockCurtainForm> _curtains = new List<LockCurtainForm>();
        private List<PreDimForm> _preDims = new List<PreDimForm>();
        private MainForm _mainForm;
        private SetupWizardForm _wizardForm;
        private CalibrationForm _calibForm;
        private SynchronizationContext _uiContext;

        private bool _probeRunning = false;
        private bool _silentCheckInFlight = false;
        private bool _silentCheckConfirmedGone = false;
        private int _silentGattFailCount = 0;
        private DateTime _lastSilentCheckAt = DateTime.MinValue;
        private DateTime _lastGattAliveAt = DateTime.MinValue;
        private DateTime _nextProbeTime = DateTime.MinValue;
        private DateTime _manualUnlockCooldownUntil = DateTime.MinValue;
        private DateTime _manualLockHoldUntil = DateTime.MinValue;
        private DateTime _startedAt = DateTime.Now;
        private DateTime _lockedAt = DateTime.MinValue;
        private DateTime _awayStartedAt = DateTime.MinValue;
        private DateTime _arriveStartedAt = DateTime.MinValue;
        private DateTime _preDimShownAt = DateTime.MinValue;
        private double _cusumScore = 0;
        private int _cusumWeakCount = 0;
        private DateTime _cusumStartedAt = DateTime.MinValue;
        private DateTime _cusumLastWeakAt = DateTime.MinValue;
        private int _lastRawRssi = 0;
        private int _lastBurstRssi = 0;
        private DateTime _lastCommittedBurstAt = DateTime.MinValue;
        private int _deskStableStreak = 0;
        private int _unlockRecoveryStreak = 0;
        private bool _burstPending = false;
        private DateTime _burstStart = DateTime.MinValue;
        private int _burstMaxRssi = -127;
        private int _burstRawCount = 0;
        private readonly object _burstLock = new object();
        private readonly List<int> _recentBurstHistory = new List<int>();
        private readonly object _telemetryLock = new object();
        private DateTime _lastActiveGuardLogAt = DateTime.MinValue;
        private readonly uint _currentPid = (uint)Process.GetCurrentProcess().Id;
        private IntPtr _kbHookHandle = IntPtr.Zero;
        private NativeMethods.LowLevelKeyboardProc _kbHookProc;
        private IntPtr _mouseHookHandle = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _mouseHookProc;
        private Rectangle _primaryCardScreenRect = Rectangle.Empty;
        private Rectangle _primaryScreenBounds = Rectangle.Empty;
        private bool _unlockAnimInFlight = false;
        private volatile bool _inlinePinGuardActive = false;
        private IntPtr _primaryCurtainHandle = IntPtr.Zero;
        private DateTime _lastRefocusPostAt = DateTime.MinValue;
        private readonly CameraPresenceVerifier _cameraVerifier = new CameraPresenceVerifier();
        private bool _camCheckInFlight = false;
        private DateTime _lastCamCheckAt = DateTime.MinValue;
        private DateTime _lastCamFaceSeenAt = DateTime.MinValue;
        private DateTime _lastCamNoFaceAt = DateTime.MinValue;
        private int _camConsecutiveNoFace = 0;
        private ToolStripMenuItem _mnuCamOff;
        private ToolStripMenuItem _mnuCamOnDemand;
        private ToolStripMenuItem _mnuCamContinuous;
        private readonly object _cusumLock = new object();
        private bool _awayLoggedForCurrentEpisode = false;
        private DateTime _lastWatcherRestartAt = DateTime.MinValue;
        private int _consecutiveMisses = 0;
        private DateTime _firstMissAt = DateTime.MinValue;
        private bool _disposed = false;

        public GuardController(string baseDir, string cliLangOverride)
        {
            BaseDir = baseDir;
            CliLangOverride = cliLangOverride;
            ConfigPath = Path.Combine(baseDir, "config.json");
            ExePath = Application.ExecutablePath;
            _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            EffectiveRssi = 0;
            LastBlePacketTime = DateTime.MinValue;
            LastSeenTime = DateTime.MinValue;

            LoadConfig();
            I18n.Apply(Config.Language, CliLangOverride);
            LastStateMessage = I18n.T("待配置", "Not configured");

            ApplyPowerExecutionState();
            SetupTray();
            SetupHotkeys();
            StartBleWatcher();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;

            _tickTimer = new System.Windows.Forms.Timer();
            _tickTimer.Interval = 250;
            _tickTimer.Tick += OnGuardTick;
            _tickTimer.Start();

            Log(I18n.T("▶ NearVeil v2.2 已启动", "▶ NearVeil v2.2 started"));
            if (Config.MonitoringEnabled)
            {
                string modeLabel = Config.ClickToVerifyUnlock
                    ? I18n.T("手动锁屏(Win+Alt+L) + 点击验证手机/PIN", "Manual-Lock (Win+Alt+L) + Click-to-Verify Phone/PIN")
                    : (Config.AutoLockOnLeave
                        ? I18n.T("含自动离开锁", "Auto-lock + Auto-unlock")
                        : I18n.T("手动锁屏(Win+Alt+L) + 靠近自动解锁", "Manual-Lock (Win+Alt+L) + Auto-Unlock"));
                Log(string.Format(I18n.T("● 已就绪 · 模式={0} · 手机={1} · 解锁≥{2} / 离开判定<{3} dBm",
                    "● Ready · mode={0} · phone={1} · unlock>={2} / leave<{3} dBm"),
                    modeLabel, GetTargetDisplay(), Config.UnlockRssi, Config.LockRssi));
            }
            if (!string.IsNullOrEmpty(Config.PersistedLockMode) && Config.PersistedLockMode != "None")
            {
                _uiContext.Post(_ => ResumePersistedLock(), null);
            }
        }

        private void ResumePersistedLock()
        {
            if (_disposed || IsLocked) return;
            string mode = Config.PersistedLockMode ?? "None";
            if (mode == "None") return;

            DateTime since = DateTime.Now;
            if (!string.IsNullOrEmpty(Config.PersistedLockSinceIso))
            {
                DateTime parsed;
                if (DateTime.TryParse(Config.PersistedLockSinceIso, null, DateTimeStyles.RoundtripKind, out parsed))
                    since = parsed;
            }
            _lockedAt = since;
            _arriveStartedAt = DateTime.MinValue;
            _manualLockHoldUntil = DateTime.MinValue;
            _awayStartedAt = DateTime.MinValue;
            _awayLoggedForCurrentEpisode = false;
            AllowCurtainClose = false;
            IsLocked = true;

            if (mode == "PersistentRemote" || mode == "PersistentLocal")
            {
                IsManualPersistentLock = true;
                IsRemoteClickThrough = (mode == "PersistentRemote");
                IsAutoUnlockArmed = false;
                LogTelemetry("LOCK_RESUMED", _lastRawRssi, EffectiveRssi, 0, 0, NativeMethods.GetUserIdleSeconds(), "mode=" + mode);
                Log(I18n.T("🔒 进程重启自动续锁（下班持久锁）", "🔒 Resumed persistent lock after restart"));
            }
            else
            {
                IsManualPersistentLock = false;
                IsRemoteClickThrough = false;
                IsAutoUnlockArmed = Config.PersistedLockArmed;
                LogTelemetry("LOCK_RESUMED", _lastRawRssi, EffectiveRssi, 0, 0, NativeMethods.GetUserIdleSeconds(), "mode=Smart;armed=" + IsAutoUnlockArmed);
                Log(string.Format(I18n.T("🔒 进程重启自动续锁（离座武装={0}）", "🔒 Resumed smart lock after restart (armed={0})"), IsAutoUnlockArmed));
            }
            ShowCurtains();
            UpdateTrayUi();
        }

        public string GetTargetDisplay()
        {
            if (Config.Mode == "WiFiPing")
                return string.IsNullOrEmpty(Config.PingHost) ? I18n.T("未设置 IP", "No IP set") : Config.PingHost;
            if (Config.TargetAddress == 0)
                return I18n.T("未绑定手机", "No phone paired");
            return string.IsNullOrEmpty(Config.TargetName) ? Config.TargetAddressText : Config.TargetName;
        }

        public string GetLastLockSummaryText()
        {
            if (string.IsNullOrEmpty(Config.LastLockAt))
                return I18n.T("最近锁屏：本次运行尚未触发锁屏", "Last veil: No veil events yet");

            if (IsLocked)
                return string.Format(I18n.T("当前锁屏中：开始于 {0}", "Currently veiled since {0}"), Config.LastLockAt);

            string dur = I18n.FormatDuration(Config.LastLockDurationSec);
            return string.Format(I18n.T("上次锁屏：{0} → {1}（共 {2}）", "Last veil: {0} → {1} ({2})"),
                Config.LastLockAt, Config.LastUnlockAt, dur);
        }

        public string GetLockScreenStatusText()
        {
            if (IsManualPersistentLock)
                return I18n.T("下班 / UU 远程穿透模式 · 禁自动解锁 · 按 Win+Alt+U 同屏输 PIN",
                    "Persistent remote mode · Auto-unlock OFF · Press Win+Alt+U for inline PIN");

            if (!Config.MonitoringEnabled)
                return I18n.T("已锁屏 · 靠近自动解锁已暂停 · 可直接同屏输 PIN",
                    "Veiled · Auto-unlock paused · Enter PIN right here");

            if (Config.ClickToVerifyUnlock)
            {
                double sinceBleTap = LastBlePacketTime == DateTime.MinValue ? 999 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
                string liveRssi = (sinceBleTap <= 20 && EffectiveRssi < 0)
                    ? string.Format(" · {0} dBm", EffectiveRssi)
                    : "";
                return string.Format(I18n.T("已锁屏守护中 · {0}{1} · 轻点画面验证手机或输入 PIN",
                    "Veiled & guarding · {0}{1} · Tap anywhere to verify phone or enter PIN"),
                    GetTargetDisplay(), liveRssi);
            }

            if (!IsAutoUnlockArmed)
                return I18n.T("已手动锁屏 · 拿手机离开工位后激活自动解锁（也可直接同屏输 PIN）",
                    "Veiled · Leave desk with phone to arm auto-unlock (or enter PIN here)");

            double sinceBle = LastBlePacketTime == DateTime.MinValue ? 999 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
            if (sinceBle > 20)
                return I18n.T("等待手机回到工位 · 若手机息屏未感应，可直接同屏输 PIN 或点亮手机屏",
                    "Waiting for phone · If BLE sleeps, enter PIN here or wake phone screen");

            string rssiPart = EffectiveRssi < 0 ? string.Format(" · {0} dBm", EffectiveRssi) : "";
            if (IsDistanceGatedMode())
            {
                return string.Format(I18n.T("{0}{1}（≥ {2} dBm 自动解锁 · 或直接同屏输 PIN）",
                    "{0}{1} (>= {2} dBm auto-unlock · or enter PIN here)"),
                    GetTargetDisplay(), rssiPart, Config.UnlockRssi);
            }
            return string.Format(I18n.T("等待 {0} 蓝牙靠近（或直接同屏输 PIN）...", "Waiting for {0} (or enter PIN here)..."), GetTargetDisplay());
        }

        public bool IsDistanceGatedMode()
        {
            if (Config.Mode == "WiFiPing") return false;
            if (Config.Mode == "BLE") return true;
            return Config.DistancePreset != "Far";
        }

        public void ApplyPreset(string preset)
        {
            Config.DistancePreset = preset;
            if (preset == "Desk")
            {
                Config.UnlockRssi = -60;
                Config.LockRssi = -74;
            }
            else if (preset == "Room")
            {
                Config.UnlockRssi = -68;
                Config.LockRssi = -82;
            }
        }

        public void LoadConfig()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    AppConfig loaded = ser.Deserialize<AppConfig>(json);
                    if (loaded != null)
                    {
                        Config = loaded;
                        bool migrated = false;
                        if (string.IsNullOrEmpty(Config.Language)) Config.Language = "auto";
                        if (string.IsNullOrEmpty(Config.Mode)) Config.Mode = "Hybrid";
                        if (string.IsNullOrEmpty(Config.CameraAssistMode)) Config.CameraAssistMode = "Off";
                        if (string.IsNullOrEmpty(Config.PersistedLockMode)) Config.PersistedLockMode = "None";
                        if (string.IsNullOrEmpty(Config.DistancePreset))
                        {
                            Config.DistancePreset = "Desk";
                            if (Config.UnlockRssi <= -68) Config.UnlockRssi = -60;
                            if (Config.LockRssi <= -78) Config.LockRssi = -74;
                        }
                        if (Config.ArriveConfirmSeconds < 1) Config.ArriveConfirmSeconds = 1;
                        if (Config.BleSilentTimeoutSeconds < 15) Config.BleSilentTimeoutSeconds = 45;
                        if (Config.NearBaselineRssi == 0) Config.NearBaselineRssi = Config.UnlockRssi + 4;
                        if (Config.AwayBaselineRssi == 0) Config.AwayBaselineRssi = Config.LockRssi - 4;
                        if (Config.ConfigVersion < 4)
                        {
                            // v1.4 anti-false-lock guardrail migration for overly tight legacy calibrations
                            if (Config.DistancePreset == "Desk")
                            {
                                if (Config.UnlockRssi > -58) Config.UnlockRssi = -60;
                                if (Config.LockRssi > Math.Min(Config.UnlockRssi - 12, -72))
                                    Config.LockRssi = Math.Min(Config.UnlockRssi - 12, -74);
                            }
                            if (Config.BleSilentTimeoutSeconds < 45) Config.BleSilentTimeoutSeconds = 45;
                            Config.ConfigVersion = 4;
                            migrated = true;
                        }
                        if (Config.ConfigVersion < 5)
                        {
                            // v2.0 Manual-Lock-First pivot: zero desk false locks, auto-unlock on return
                            Config.AutoLockOnLeave = false;
                            Config.MonitoringEnabled = true;
                            Config.ConfigVersion = 5;
                            migrated = true;
                        }
                        if (Config.ConfigVersion < 6)
                        {
                            // v2.1 Anti-Bump Physical Input Shield (blocks bystander bumps while passing INJECTED AI/GUI input)
                            Config.AntiBumpInputShield = true;
                            Config.ConfigVersion = 6;
                            migrated = true;
                        }
                        if (Config.ConfigVersion < 7)
                        {
                            // v2.2 Click-to-Verify Phone/PIN + Customizable Lively Animated Veil Themes
                            Config.ClickToVerifyUnlock = true;
                            if (string.IsNullOrEmpty(Config.VeilTheme)) Config.VeilTheme = "AuroraWave";
                            if (string.IsNullOrEmpty(Config.AccentPalette)) Config.AccentPalette = "AuroraBlue";
                            if (Config.CustomGreeting == null) Config.CustomGreeting = "";
                            Config.ConfigVersion = 7;
                            migrated = true;
                        }
                        Config.VeilTheme = LockCurtainForm.NormalizeTheme(Config.VeilTheme);
                        Config.AccentPalette = LockCurtainForm.NormalizePalette(Config.AccentPalette);
                        if (migrated) SaveConfig();
                        return;
                    }
                }
            }
            catch { }
            Config = new AppConfig();
            Config.ConfigVersion = 7;
            SaveConfig();
        }

        public void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(BaseDir);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                File.WriteAllText(ConfigPath, ser.Serialize(Config), Encoding.UTF8);
                ApplyPowerExecutionState();
                UpdateTrayUi();
            }
            catch { }
        }

        public void ApplyPowerExecutionState()
        {
            uint flags = NativeMethods.ES_CONTINUOUS;
            if (Config.KeepSystemAwake) flags |= NativeMethods.ES_SYSTEM_REQUIRED;
            if (Config.KeepDisplayAwake) flags |= NativeMethods.ES_DISPLAY_REQUIRED;
            NativeMethods.SetThreadExecutionState(flags);
        }

        public void Log(string msg)
        {
            string line = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, msg);
            lock (_logLock)
            {
                _logs.Add(line);
                if (_logs.Count > 120) _logs.RemoveAt(0);
            }
            try
            {
                string logPath = Path.Combine(BaseDir, "nearveil.log");
                File.AppendAllText(logPath,
                    string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}", DateTime.Now, msg, Environment.NewLine),
                    Encoding.UTF8);
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > 512 * 1024)
                {
                    string[] lines = File.ReadAllLines(logPath, Encoding.UTF8);
                    File.WriteAllLines(logPath, lines.Skip(Math.Max(0, lines.Length - 400)).ToArray(), Encoding.UTF8);
                }
            }
            catch { }
        }

        public List<string> GetLogsSnapshot()
        {
            lock (_logLock) { return new List<string>(_logs); }
        }

        public List<DeviceCandidate> GetDiscoveredBleSnapshot()
        {
            lock (_bleLock)
            {
                DateTime cutoff = DateTime.Now.AddMinutes(-2);
                return _discoveredBle.Values
                    .Where(d => d.LastSeen >= cutoff)
                    .OrderByDescending(d => d.LastRssi)
                    .Take(35)
                    .Select(d => new DeviceCandidate
                    {
                        Name = d.Name,
                        Address = d.Address,
                        AddressText = d.AddressText,
                        Kind = d.Kind,
                        LastRssi = d.LastRssi,
                        LastSeen = d.LastSeen
                    })
                    .ToList();
            }
        }

        public int GetRecentBleRssi(ulong addr1, ulong addr2)
        {
            lock (_bleLock)
            {
                DateTime cutoff = DateTime.Now.AddSeconds(-10);
                DeviceCandidate c;
                if (addr2 != 0 && _discoveredBle.TryGetValue(addr2, out c) && c.LastSeen >= cutoff) return c.LastRssi;
                if (addr1 != 0 && _discoveredBle.TryGetValue(addr1, out c) && c.LastSeen >= cutoff) return c.LastRssi;
            }
            return 0;
        }

        public void ResetProbeState()
        {
            _consecutiveMisses = 0;
            _firstMissAt = DateTime.MinValue;
            _awayStartedAt = DateTime.MinValue;
            _arriveStartedAt = DateTime.MinValue;
            _awayLoggedForCurrentEpisode = false;
            _nextProbeTime = DateTime.MinValue;
            _silentGattFailCount = 0;
            _silentCheckConfirmedGone = false;
            _deskStableStreak = 0;
            _unlockRecoveryStreak = 0;
            _camConsecutiveNoFace = 0;
            _lastCamNoFaceAt = DateTime.MinValue;
            if (Config == null || Config.CameraAssistMode != "Continuous") _cameraVerifier.ReleasePersistentCamera();
            lock (_burstLock)
            {
                _burstPending = false;
                _burstRawCount = 0;
                _burstMaxRssi = -127;
            }
            ResetCusum();
            ClosePreDims();
        }

        private void ResetCusum()
        {
            lock (_cusumLock)
            {
                _cusumScore = 0;
                _cusumWeakCount = 0;
                _cusumStartedAt = DateTime.MinValue;
                _cusumLastWeakAt = DateTime.MinValue;
            }
        }

        private string GetRecentBurstsTag()
        {
            lock (_rssiSamples)
            {
                if (_recentBurstHistory.Count == 0) return "";
                return string.Join(",", _recentBurstHistory.Select(x => x.ToString()).ToArray());
            }
        }

        private void LogTelemetry(string ev, int burstRssi, int effRssi, int rawPkts, double gapSec, double idleSec, string note)
        {
            try
            {
                double cScore;
                int cCount;
                lock (_cusumLock)
                {
                    cScore = _cusumScore;
                    cCount = _cusumWeakCount;
                }
                string state = IsLocked ? (IsManualPersistentLock ? "MANUAL_LOCK" : "LOCKED")
                    : (_preDimShownAt != DateTime.MinValue ? "PREDIM" : "UNLOCKED");
                string safeNote = string.IsNullOrEmpty(note) ? "" : note.Replace(",", ";").Replace("\r", " ").Replace("\n", " ");
                string row = string.Format(CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss.fff},{1},{2},{3},{4},{5:F1},{6:F1},{7:F1},{8},{9},{10}",
                    DateTime.Now, ev, burstRssi, effRssi, rawPkts, gapSec, idleSec, cScore, cCount, state, safeNote);

                string path = Path.Combine(BaseDir, "telemetry.csv");
                lock (_telemetryLock)
                {
                    bool needHeader = !File.Exists(path);
                    if (needHeader)
                    {
                        File.WriteAllText(path,
                            "time,event,burst_rssi,eff_rssi,raw_pkts,gap_s,idle_s,cusum,weak_cnt,state,note" + Environment.NewLine,
                            Encoding.UTF8);
                    }
                    File.AppendAllText(path, row + Environment.NewLine, Encoding.UTF8);
                    FileInfo fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 320 * 1024)
                    {
                        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                        if (lines.Length > 2100)
                        {
                            List<string> keep = new List<string>();
                            keep.Add(lines[0]);
                            keep.AddRange(lines.Skip(lines.Length - 1800));
                            File.WriteAllLines(path, keep.ToArray(), Encoding.UTF8);
                        }
                    }
                }
            }
            catch { }
        }

        public void ShowFromExternalSignal()
        {
            _uiContext.Post(_ => ShowMainWindow(), null);
        }

        private void SetupTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _mnuStatus = new ToolStripMenuItem("NearVeil");
            _mnuStatus.Enabled = false;
            menu.Items.Add(_mnuStatus);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuSmartLock = new ToolStripMenuItem(I18n.T("🔒 一键锁屏（回来自动解锁 · Win+Alt+L）", "🔒 Lock Screen (Auto-Unlock · Win+Alt+L)"));
            mnuSmartLock.Font = new Font(menu.Font, FontStyle.Bold);
            mnuSmartLock.Click += (s, e) => LockAutoUnlockReady();
            menu.Items.Add(mnuSmartLock);

            ToolStripMenuItem mnuManualLock = new ToolStripMenuItem(I18n.T("🌙 下班持久锁（UU 远程穿透 · 不自动解锁）", "🌙 Persistent Lock (Remote-Ready · No Auto-Unlock)"));
            mnuManualLock.Click += (s, e) => LockPersistentManual(true);
            menu.Items.Add(mnuManualLock);

            ToolStripMenuItem mnuUnlock = new ToolStripMenuItem(I18n.T("🔓 同屏解锁（Win+Alt+U）", "🔓 Unlock Inline (Win+Alt+U)"));
            mnuUnlock.Click += (s, e) => RequestInteractiveUnlock();
            menu.Items.Add(mnuUnlock);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuOpen = new ToolStripMenuItem(I18n.T("打开 NearVeil 主界面", "Open NearVeil"));
            mnuOpen.Click += (s, e) => ShowMainWindow();
            menu.Items.Add(mnuOpen);

            _mnuToggle = new ToolStripMenuItem(I18n.T("暂停靠近自动解锁", "Pause Auto-Unlock"));
            _mnuToggle.Click += (s, e) => ToggleMonitoring();
            menu.Items.Add(_mnuToggle);

            ToolStripMenuItem mnuCamRoot = new ToolStripMenuItem(I18n.T("📷 摄像头本地人脸融合（离线）", "📷 Local Camera Face Fusion"));
            _mnuCamOff = new ToolStripMenuItem(I18n.T("关闭（仅蓝牙 + 键鼠）", "Off (BLE + Input only)"));
            _mnuCamOff.Click += (s, e) => SetCameraAssistMode("Off");
            _mnuCamOnDemand = new ToolStripMenuItem(I18n.T("按需验证（推荐 · 平时不亮灯）", "On-Demand (Recommended · LED off at desk)"));
            _mnuCamOnDemand.Click += (s, e) => SetCameraAssistMode("OnDemand");
            _mnuCamContinuous = new ToolStripMenuItem(I18n.T("低频常驻（每 2.5s · 离开最快）", "Continuous (Every 2.5s · Fastest lock)"));
            _mnuCamContinuous.Click += (s, e) => SetCameraAssistMode("Continuous");
            mnuCamRoot.DropDownItems.Add(_mnuCamOff);
            mnuCamRoot.DropDownItems.Add(_mnuCamOnDemand);
            mnuCamRoot.DropDownItems.Add(_mnuCamContinuous);
            menu.Items.Add(mnuCamRoot);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuWizard = new ToolStripMenuItem(I18n.T("运行配置向导...", "Run Setup Wizard..."));
            mnuWizard.Click += (s, e) => ShowSetupWizard();
            menu.Items.Add(mnuWizard);

            ToolStripMenuItem mnuExit = new ToolStripMenuItem(I18n.T("退出 NearVeil", "Quit NearVeil"));
            mnuExit.Click += (s, e) => { Unlock(I18n.T("退出程序", "Exit"), true); Application.Exit(); };
            menu.Items.Add(mnuExit);

            _trayIcon = new NotifyIcon();
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += (s, e) => ShowMainWindow();
            UpdateTrayUi();
        }

        public void SetCameraAssistMode(string mode)
        {
            if (mode != "OnDemand" && mode != "Continuous") mode = "Off";
            Config.CameraAssistMode = mode;
            _camConsecutiveNoFace = 0;
            _lastCamNoFaceAt = DateTime.MinValue;
            if (mode != "Continuous") _cameraVerifier.ReleasePersistentCamera();
            SaveConfig();
            Log(string.Format(I18n.T("📷 摄像头本地融合模式已切换为：{0}", "📷 Local camera fusion set to: {0}"), mode));
        }

        public void ToggleMonitoring()
        {
            if (!Config.MonitoringEnabled && Config.Mode != "WiFiPing" && Config.TargetAddress == 0)
            {
                ShowSetupWizard();
                return;
            }
            Config.MonitoringEnabled = !Config.MonitoringEnabled;
            if (!Config.MonitoringEnabled) _cameraVerifier.ReleasePersistentCamera();
            ResetProbeState();
            SaveConfig();
            Log(Config.MonitoringEnabled
                ? I18n.T("▶ 已开启自动守护", "▶ Auto-guard enabled")
                : I18n.T("⏸ 已暂停自动守护", "⏸ Auto-guard paused"));
        }

        public void UpdateTrayUi()
        {
            if (_trayIcon == null) return;
            Color bg;
            Color dot;
            string tip;
            if (IsLocked)
            {
                bg = UiTheme.AccentBlue;
                dot = Color.FromArgb(147, 197, 253);
                tip = I18n.T("NearVeil · 已锁屏遮罩", "NearVeil · Veiled");
            }
            else if (Config.MonitoringEnabled)
            {
                bg = UiTheme.AccentBlue;
                dot = Color.FromArgb(34, 197, 94);
                tip = "NearVeil · " + GetTargetDisplay() + (EffectiveRssi < 0 ? (" (" + EffectiveRssi + " dBm)") : "");
            }
            else
            {
                bg = UiTheme.StatusAmber;
                dot = Color.FromArgb(254, 243, 199);
                tip = I18n.T("NearVeil · 已暂停", "NearVeil · Paused");
            }

            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            Icon old = _trayIcon.Icon;
            _trayIcon.Icon = UiTheme.CreateStatusIcon(bg, dot);
            if (old != null) old.Dispose();

            if (_mnuToggle != null)
                _mnuToggle.Text = Config.MonitoringEnabled ? I18n.T("暂停靠近自动解锁", "Pause Auto-Unlock") : I18n.T("开启靠近自动解锁", "Resume Auto-Unlock");
            if (_mnuCamOff != null) _mnuCamOff.Checked = (Config.CameraAssistMode != "OnDemand" && Config.CameraAssistMode != "Continuous");
            if (_mnuCamOnDemand != null) _mnuCamOnDemand.Checked = (Config.CameraAssistMode == "OnDemand");
            if (_mnuCamContinuous != null) _mnuCamContinuous.Checked = (Config.CameraAssistMode == "Continuous");
            if (_mnuStatus != null)
                _mnuStatus.Text = IsLocked ? I18n.T("状态：🔒 已锁屏", "Status: 🔒 Veiled") : (Config.MonitoringEnabled ? (Config.AutoLockOnLeave ? I18n.T("状态：● 自动锁+解", "Status: ● Auto Lock+Unlock") : I18n.T("状态：● 就绪（手动锁+靠近解）", "Status: ● Ready (Manual Lock)")) : I18n.T("状态：⏸ 已暂停", "Status: ⏸ Paused"));
        }

        private void SetupHotkeys()
        {
            try
            {
                _hotkeyWindow = new HotkeyWindow();
                _hotkeyWindow.HotkeyPressed += (id) =>
                {
                    if (id == HotkeyWindow.ID_LOCK_SMART) LockAutoUnlockReady();
                    else if (id == HotkeyWindow.ID_LOCK_PERSIST || id == HotkeyWindow.ID_LOCK_PERSIST_WIN) LockPersistentManual(true);
                    else if ((id == HotkeyWindow.ID_UNLOCK_LEGACY || id == HotkeyWindow.ID_UNLOCK_WIN) && IsLocked) RequestInteractiveUnlock();
                };
                if (!_hotkeyWindow.WinAltLRegistered || !_hotkeyWindow.WinAltURegistered)
                {
                    Log(string.Format(I18n.T("⚠ 部分快捷键被系统或其他软件占用（Win+Alt+L={0}, Win+Alt+U={1}），仍可用 Ctrl+Alt+Shift+L/U 或托盘图标。",
                        "⚠ Some hotkeys already taken (Win+Alt+L={0}, Win+Alt+U={1}); Ctrl+Alt+Shift+L/U and tray still work."),
                        _hotkeyWindow.WinAltLRegistered, _hotkeyWindow.WinAltURegistered));
                }
            }
            catch { }
        }

        private void StartBleWatcher()
        {
            try
            {
                if (_watcher != null)
                {
                    try { _watcher.Stop(); } catch { }
                    _watcher = null;
                }
                _watcher = new BluetoothLEAdvertisementWatcher();
                // Active scanning yields faster, steadier RSSI updates for 0.5-1.5m office desk control
                _watcher.ScanningMode = BluetoothLEScanningMode.Active;
                EventInfo ev = _watcher.GetType().GetEvent("Received");
                Delegate handler = Delegate.CreateDelegate(ev.EventHandlerType, this, "OnBleAdvertisementReceived");
                WindowsRuntimeMarshal.AddEventHandler(
                    d => (EventRegistrationToken)ev.AddMethod.Invoke(_watcher, new object[] { d }),
                    t => ev.RemoveMethod.Invoke(_watcher, new object[] { t }),
                    handler);
                _watcher.Start();
            }
            catch (Exception ex) { Log(I18n.T("BLE 扫描启动失败: ", "BLE watcher failed: ") + ex.Message); }
        }

        private void RestartBleWatcher(string reason)
        {
            DateTime now = DateTime.Now;
            if ((now - _lastWatcherRestartAt).TotalSeconds < 45.0) return;
            _lastWatcherRestartAt = now;
            _uiContext.Post(_ =>
            {
                if (_disposed) return;
                StartBleWatcher();
                LogTelemetry("WATCHER_RESTART", _lastRawRssi, EffectiveRssi, 0, 0, NativeMethods.GetUserIdleSeconds(), reason);
            }, null);
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                _uiContext.Post(_ =>
                {
                    if (_disposed) return;
                    _startedAt = DateTime.Now;
                    _silentGattFailCount = 0;
                    _silentCheckConfirmedGone = false;
                    _awayStartedAt = DateTime.MinValue;
                    _awayLoggedForCurrentEpisode = false;
                    ResetCusum();
                    ClosePreDims();
                    RestartBleWatcher("power_resume");
                    Log(I18n.T("▶ 系统唤醒 · 已自动重置蓝牙扫描状态", "▶ System resumed · BLE scanner refreshed"));
                }, null);
            }
        }

        private void OnBleAdvertisementReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            ulong addr = args.BluetoothAddress;
            short rssi = args.RawSignalStrengthInDBm;
            if (rssi >= 0 || rssi < -115) return;

            string name = "";
            try { name = args.Advertisement.LocalName ?? ""; } catch { }
            if (string.IsNullOrEmpty(name))
            {
                string mfg = BluetoothHelper.IdentifyManufacturer(args.Advertisement);
                if (!string.IsNullOrEmpty(mfg)) name = mfg + " BLE";
            }

            DateTime now = DateTime.Now;
            lock (_bleLock)
            {
                DeviceCandidate existing;
                if (_discoveredBle.TryGetValue(addr, out existing))
                {
                    if (!string.IsNullOrEmpty(name) && !name.EndsWith(" BLE")) existing.Name = name;
                    else if (string.IsNullOrEmpty(existing.Name) && !string.IsNullOrEmpty(name)) existing.Name = name;
                    existing.LastRssi = rssi;
                    existing.LastSeen = now;
                }
                else
                {
                    _discoveredBle[addr] = new DeviceCandidate
                    {
                        Name = name,
                        Address = addr,
                        AddressText = BluetoothHelper.FormatMac(addr),
                        Kind = "BLEAdv",
                        LastRssi = rssi,
                        LastSeen = now
                    };
                }
                if (_discoveredBle.Count > 250)
                {
                    var oldKeys = _discoveredBle.OrderBy(kv => kv.Value.LastSeen).Take(80).Select(kv => kv.Key).ToList();
                    foreach (var k in oldKeys) _discoveredBle.Remove(k);
                }
            }

            bool matchTarget = (Config.TargetAddress != 0 && addr == Config.TargetAddress) ||
                               (Config.TargetBleAddress != 0 && addr == Config.TargetBleAddress);
            if (matchTarget && Config.Mode != "WiFiPing")
            {
                // Always refresh liveness immediately so silent timer never drifts while bursts arrive
                LastSeenTime = now;
                _consecutiveMisses = 0;
                _firstMissAt = DateTime.MinValue;
                _silentGattFailCount = 0;
                _silentCheckConfirmedGone = false;

                // Fast-path immediate auto-unlock on strong return packet (< 0.5s, zero coalescer lag)
                if (IsLocked && !IsManualPersistentLock && rssi >= Config.UnlockRssi)
                {
                    EffectiveRssi = rssi;
                    _lastRawRssi = rssi;
                    LastBlePacketTime = now;
                }

                // 600ms Burst Coalescer: collapses Active-scan ScanResponse 1ms duplicates AND
                // takes max RSSI across BLE channels 37/38/39 to reject destructive multipath nulls!
                bool commitPrev = false;
                DateTime prevStart = DateTime.MinValue;
                int prevMax = -127;
                int prevCount = 0;

                lock (_burstLock)
                {
                    if (!_burstPending)
                    {
                        _burstPending = true;
                        _burstStart = now;
                        _burstMaxRssi = rssi;
                        _burstRawCount = 1;
                    }
                    else if ((now - _burstStart).TotalMilliseconds < 600.0)
                    {
                        if (rssi > _burstMaxRssi) _burstMaxRssi = rssi;
                        _burstRawCount++;
                    }
                    else
                    {
                        commitPrev = true;
                        prevStart = _burstStart;
                        prevMax = _burstMaxRssi;
                        prevCount = _burstRawCount;

                        _burstStart = now;
                        _burstMaxRssi = rssi;
                        _burstRawCount = 1;
                    }
                }

                if (commitPrev)
                {
                    CommitBurst(prevStart, prevMax, prevCount);
                }
            }
        }

        private void FlushPendingBurstIfReady(DateTime now)
        {
            bool shouldCommit = false;
            DateTime bStart = DateTime.MinValue;
            int bMax = -127;
            int bCount = 0;

            lock (_burstLock)
            {
                if (_burstPending && (now - _burstStart).TotalMilliseconds >= 600.0)
                {
                    shouldCommit = true;
                    bStart = _burstStart;
                    bMax = _burstMaxRssi;
                    bCount = _burstRawCount;
                    _burstPending = false;
                    _burstRawCount = 0;
                    _burstMaxRssi = -127;
                }
            }

            if (shouldCommit)
            {
                CommitBurst(bStart, bMax, bCount);
            }
        }

        private void CommitBurst(DateTime burstTime, int burstRssi, int rawPkts)
        {
            double gapSec = (_lastCommittedBurstAt == DateTime.MinValue)
                ? 0.0
                : Math.Max(0.0, (burstTime - _lastCommittedBurstAt).TotalSeconds);
            _lastCommittedBurstAt = burstTime;

            int peak;
            lock (_rssiSamples)
            {
                _rssiSamples.Add(new RssiSample { Time = burstTime, Rssi = burstRssi });
                DateTime cut = burstTime.AddSeconds(-4.5);
                _rssiSamples.RemoveAll(s => s.Time < cut);
                var top = _rssiSamples.OrderByDescending(s => s.Rssi).Take(2).ToList();
                peak = (int)Math.Round(top.Average(s => s.Rssi));

                _recentBurstHistory.Add(burstRssi);
                if (_recentBurstHistory.Count > 6) _recentBurstHistory.RemoveAt(0);
            }

            EffectiveRssi = peak;
            _lastRawRssi = burstRssi;
            _lastBurstRssi = burstRssi;
            LastBlePacketTime = burstTime;
            LastSeenTime = burstTime;
            _consecutiveMisses = 0;
            _firstMissAt = DateTime.MinValue;
            _silentGattFailCount = 0;
            _silentCheckConfirmedGone = false;

            if (burstRssi >= Config.LockRssi + 6) _unlockRecoveryStreak++;
            else _unlockRecoveryStreak = 0;

            if (burstRssi >= Config.LockRssi + 4) _deskStableStreak++;
            else _deskStableStreak = 0;

            // Burst-level CUSUM sequential change-point update (immune to 1ms ScanResponse doubling)
            lock (_cusumLock)
            {
                if (burstRssi < Config.LockRssi)
                {
                    if (_cusumWeakCount == 0) _cusumStartedAt = burstTime;
                    _cusumWeakCount++;
                    _cusumLastWeakAt = burstTime;
                    double delta = Math.Min(12.0, (Config.LockRssi - burstRssi) + 4.0);
                    _cusumScore += delta;
                }
                else if (burstRssi >= Config.UnlockRssi)
                {
                    _cusumScore = 0;
                    _cusumWeakCount = 0;
                    _cusumStartedAt = DateTime.MinValue;
                    _cusumLastWeakAt = DateTime.MinValue;
                }
                else if (burstRssi >= Config.LockRssi + 4)
                {
                    // Comfortably above lock floor: strong recovery decay
                    _cusumScore = Math.Max(0, _cusumScore - 8.0);
                    if (_deskStableStreak >= 2 || _cusumScore < 1.0)
                    {
                        _cusumScore = 0;
                        _cusumWeakCount = 0;
                        _cusumStartedAt = DateTime.MinValue;
                        _cusumLastWeakAt = DateTime.MinValue;
                    }
                }
                else
                {
                    // Narrow borderline zone: gentle decay
                    _cusumScore = Math.Max(0, _cusumScore - 4.0);
                    if (_cusumScore < 1.0)
                    {
                        _cusumScore = 0;
                        _cusumWeakCount = 0;
                        _cusumStartedAt = DateTime.MinValue;
                        _cusumLastWeakAt = DateTime.MinValue;
                    }
                }
            }

            double idleSec = NativeMethods.GetUserIdleSeconds();
            LogTelemetry("BURST", burstRssi, peak, rawPkts, gapSec, idleSec, "");

            if (LiveTargetRssiReceived != null)
            {
                try { LiveTargetRssiReceived(burstRssi); } catch { }
            }
        }

        public async Task<int> CalibrateDeskRssiAsync(ulong classicAddr, ulong bleAddr, string name)
        {
            if (bleAddr == 0 && !string.IsNullOrEmpty(name))
                bleAddr = await BluetoothHelper.FindMatchingBleAddressAsync(name, classicAddr);

            List<int> readings = new List<int>();
            DateTime end = DateTime.Now.AddSeconds(4);
            while (DateTime.Now < end)
            {
                int r = GetRecentBleRssi(classicAddr, bleAddr);
                if (r < 0) readings.Add(r);
                await Task.Delay(400);
            }
            if (readings.Count == 0) return 0;
            var top = readings.OrderByDescending(x => x).Take(Math.Max(1, Math.Min(3, readings.Count))).ToList();
            return (int)Math.Round(top.Average());
        }

        private void OnGuardTick(object sender, EventArgs e)
        {
            if (_disposed) return;
            if (!Config.MonitoringEnabled)
            {
                LastStateMessage = I18n.T("自动守护已暂停", "Auto-guard paused");
                return;
            }

            DateTime now = DateTime.Now;
            FlushPendingBurstIfReady(now);

            // Auto-link paired BLE address once if missing
            if (Config.Mode != "WiFiPing" && Config.TargetAddress != 0 && Config.TargetBleAddress == 0 && !_probeRunning)
            {
                ResolvePairedBleOnceAsync();
            }

            if (Config.Mode == "WiFiPing")
            {
                if (string.IsNullOrEmpty(Config.PingHost)) { LastStateMessage = I18n.T("未填写手机 IP", "No IP configured"); return; }
                if (!_probeRunning && now >= _nextProbeTime)
                {
                    StartPingProbeAsync(Config.PingHost);
                    _nextProbeTime = now.AddSeconds(Math.Max(3, Config.ProbeIntervalSeconds));
                }
                EvaluateReachabilityMode(now);
            }
            else if (IsDistanceGatedMode())
            {
                if (Config.TargetAddress == 0) { LastStateMessage = I18n.T("未绑定手机", "No phone paired"); return; }
                EvaluateDistanceMode(now);
            }
            else
            {
                if (Config.TargetAddress == 0) { LastStateMessage = I18n.T("未绑定手机", "No phone paired"); return; }
                int silentThreshold = Math.Max(8, Config.ProbeIntervalSeconds);
                if (!_probeRunning && now >= _nextProbeTime)
                {
                    double silentSec = LastSeenTime == DateTime.MinValue ? 9999 : (now - LastSeenTime).TotalSeconds;
                    if (silentSec >= silentThreshold || IsLocked) StartOverTheAirProbeAsync();
                    int eff = _consecutiveMisses > 0 ? 4 : Math.Max(4, Config.ProbeIntervalSeconds);
                    _nextProbeTime = now.AddSeconds(eff);
                }
                EvaluateReachabilityMode(now);
            }
        }

        private async void ResolvePairedBleOnceAsync()
        {
            _probeRunning = true;
            try
            {
                ulong found = await BluetoothHelper.FindMatchingBleAddressAsync(Config.TargetName, Config.TargetAddress);
                if (found != 0)
                {
                    Config.TargetBleAddress = found;
                    SaveConfig();
                    Log(I18n.T("已自动关联 BLE 地址：", "Linked paired BLE address: ") + BluetoothHelper.FormatMac(found));
                }
            }
            finally { _probeRunning = false; }
        }

        private void EvaluateDistanceMode(DateTime now)
        {
            if (IsCalibrating)
            {
                LastStateMessage = I18n.T("正在后台校准解锁距离（不会自动锁屏）...", "Calibrating unlock distance in background...");
                return;
            }

            // Persistent Manual Lock NEVER auto-unlocks by proximity!
            if (IsLocked && IsManualPersistentLock)
            {
                LastStateMessage = I18n.T("🔒 手工持久锁（需手动按 Ctrl+Alt+Shift+U 解锁）", "🔒 Manual persistent lock (manual unlock only)");
                return;
            }

            if (LastBlePacketTime == DateTime.MinValue && (now - _startedAt).TotalSeconds < 12)
            {
                LastStateMessage = I18n.T("正在接收手机蓝牙信号...", "Listening for phone BLE signal...");
                return;
            }

            double sinceBle = LastBlePacketTime == DateTime.MinValue
                ? (now - _startedAt).TotalSeconds
                : (now - LastBlePacketTime).TotalSeconds;
            int silentLimit = Math.Max(30, Config.BleSilentTimeoutSeconds);
            bool hasFreshBle = LastBlePacketTime != DateTime.MinValue && sinceBle <= 20;
            int rssi = EffectiveRssi;
            double userIdleSec = NativeMethods.GetUserIdleSeconds();

            bool isNear = hasFreshBle && rssi < 0 && rssi >= Config.UnlockRssi;
            bool isDeskHealthy = hasFreshBle && rssi < 0 && (rssi >= Config.UnlockRssi || (_deskStableStreak >= 2 && rssi >= Config.LockRssi + 4));
            bool isWeakSignal = hasFreshBle && rssi < 0 && rssi < Config.LockRssi;
            bool isSilent = !hasFreshBle;

            if (!IsLocked)
            {
                _arriveStartedAt = DateTime.MinValue;

                // v2.0 Manual-Lock-First default: 0% desk false locks while sitting at PC!
                if (!Config.AutoLockOnLeave)
                {
                    _awayStartedAt = DateTime.MinValue;
                    _awayLoggedForCurrentEpisode = false;
                    ResetCusum();
                    ClosePreDims();
                    LastStateMessage = (hasFreshBle && rssi < 0)
                        ? string.Format(I18n.T("就绪 · 手机 {0} dBm · 离开按 Win+Alt+L 锁屏", "Ready · Phone {0} dBm · Press Win+Alt+L to lock"), rssi)
                        : I18n.T("就绪 · 离开按 Win+Alt+L 锁屏（回来靠近自动解）", "Ready · Press Win+Alt+L to lock (auto-unlock on return)");
                    return;
                }

                string camMode = Config.CameraAssistMode ?? "Off";
                bool camContinuous = (camMode == "Continuous");
                bool camOnDemand = (camMode == "OnDemand");
                bool camFaceRecent = (camContinuous || camOnDemand) &&
                    _lastCamFaceSeenAt != DateTime.MinValue && (now - _lastCamFaceSeenAt).TotalSeconds < 20.0;
                bool camNoFaceRecent = (camContinuous || camOnDemand) &&
                    _lastCamNoFaceAt != DateTime.MinValue && (now - _lastCamNoFaceAt).TotalSeconds < 8.0;

                // Continuous local camera mode: check every 2.5s when user is idle >= 2.5s
                if (camContinuous && userIdleSec >= 2.5 && !_camCheckInFlight && (now - _lastCamCheckAt).TotalSeconds >= 2.5)
                {
                    RunCameraPresenceCheckAsync(true);
                }

                // In Continuous mode, 3 consecutive empty-seat checks (~7s) + user idle >= 4.5s locks even if phone was left on desk!
                // (Unlock still requires paired phone BLE near — never face-only unlock.)
                if (camContinuous && now >= _manualUnlockCooldownUntil && _camConsecutiveNoFace >= 3 && userIdleSec >= 4.5 && camNoFaceRecent)
                {
                    ResetCusum();
                    ClosePreDims();
                    _camConsecutiveNoFace = 0;
                    _cameraVerifier.ReleasePersistentCamera();
                    LogTelemetry("LOCK_CAM_EMPTY", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "cam=continuous_3empty");
                    Lock(string.Format(I18n.T("摄像头确认座位已空（连续无人 · 空闲={0:F0}s）", "Camera confirmed empty seat (idle={0:F0}s)"), userIdleSec), false);
                    return;
                }

                // Expire stale single-burst CUSUM noise after 12s with no corroborating weak burst
                lock (_cusumLock)
                {
                    if (_cusumWeakCount > 0 && _preDimShownAt == DateTime.MinValue &&
                        _cusumLastWeakAt != DateTime.MinValue && (now - _cusumLastWeakAt).TotalSeconds >= 12.0)
                    {
                        _cusumScore = 0;
                        _cusumWeakCount = 0;
                        _cusumStartedAt = DateTime.MinValue;
                        _cusumLastWeakAt = DateTime.MinValue;
                    }
                }

                // Snapshot CUSUM state
                double cScore;
                int cCount;
                DateTime cStart;
                lock (_cusumLock)
                {
                    cScore = _cusumScore;
                    cCount = _cusumWeakCount;
                    cStart = _cusumStartedAt;
                }

                // Trigger 1 (Corroborated Multi-Burst CUSUM Fast-Lock + Safe Pre-Dim Veil)
                if (Config.FastLockEnabled && now >= _manualUnlockCooldownUntil && (cCount >= 2 || _preDimShownAt != DateTime.MinValue))
                {
                    // Active user cancels Pre-Dim immediately with generous 1.5s input window + 8s grace
                    if (_preDimShownAt != DateTime.MinValue && (now - _preDimShownAt).TotalSeconds >= 0.3 && userIdleSec < 1.5)
                    {
                        ResetCusum();
                        ClosePreDims();
                        _manualUnlockCooldownUntil = now.AddSeconds(8);
                        LogTelemetry("PREDIM_CANCEL_ACTIVE", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "");
                        Log(I18n.T("↩ 已取消预告锁屏（检测到键鼠操作）", "↩ Pre-veil cancelled (user active)"));
                        LastStateMessage = I18n.T("已取消预告锁屏（检测到键鼠操作）", "Pre-veil cancelled (user active)");
                        return;
                    }

                    // Healthy desk signal recovers and cancels Pre-Dim immediately
                    if (isDeskHealthy || (_lastBurstRssi < 0 && _lastBurstRssi >= Config.LockRssi + 5 && sinceBle <= 4.0))
                    {
                        if (_preDimShownAt != DateTime.MinValue)
                            LogTelemetry("PREDIM_CANCEL_SIGNAL", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "");
                        ResetCusum();
                        ClosePreDims();
                        _awayStartedAt = DateTime.MinValue;
                        _awayLoggedForCurrentEpisode = false;
                        LastStateMessage = string.Format(I18n.T("手机在工位 · {0} dBm · {1}s 前", "Phone at desk · {0} dBm · {1}s ago"), rssi, (int)sinceBle);
                        return;
                    }

                    // Active-User Guard: never show Pre-Dim or fast-lock while user is actively typing/mousing!
                    if (userIdleSec < 3.0)
                    {
                        ClosePreDims();
                        if ((now - _lastActiveGuardLogAt).TotalSeconds >= 30.0)
                        {
                            _lastActiveGuardLogAt = now;
                            LogTelemetry("ACTIVE_USER_GUARD", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "");
                        }
                        LastStateMessage = string.Format(I18n.T("键鼠活跃防误锁 · {0} dBm", "Active input guard · {0} dBm"), rssi);
                        return;
                    }

                    // Camera Face-Present Guard: if local camera confirmed human at desk within 20s, suppress false BLE lock!
                    if (camFaceRecent)
                    {
                        ResetCusum();
                        ClosePreDims();
                        LastStateMessage = string.Format(I18n.T("摄像头确认人在座位 · 防误锁 ({0} dBm)", "Camera confirms presence · guard ({0} dBm)"), rssi);
                        return;
                    }

                    // On-Demand Camera Verification: flash 1 quick local frame when BLE turns weak & user idle >= 3s
                    if (camOnDemand && !_camCheckInFlight && (now - _lastCamCheckAt).TotalSeconds >= 8.0)
                    {
                        RunCameraPresenceCheckAsync(false);
                    }

                    double cElapsed = cStart == DateTime.MinValue ? 0 : (now - cStart).TotalSeconds;
                    double preDimAge = _preDimShownAt == DateTime.MinValue ? 0 : (now - _preDimShownAt).TotalSeconds;

                    // Pre-Dim requires >= 2 distinct deduplicated bursts spanning >= 1.2s AND user idle >= 3.0s
                    bool hitPreDim = (cScore >= 16.0 && cCount >= 2 && cElapsed >= 1.2 && userIdleSec >= 3.0);

                    // Full Lock NEVER blindly fires on 2.2s silence! Requires real corroboration:
                    // (A) >= 3 distinct weak bursts over >= 2.8s with score >= 28, OR
                    // (B) Pre-Dim >= 2.5s + confirmed 2-strike GATT unreachable, OR
                    // (C) Pre-Dim >= 6.5s with ZERO recovery bursts AND user idle >= 6.5s, OR
                    // (D) Camera corroboration: BLE weak (>= 2 bursts) + local camera just confirmed NO face!
                    bool hitFullLock =
                        (userIdleSec >= 3.5 && cScore >= 28.0 && cCount >= 3 && cElapsed >= 2.8) ||
                        (userIdleSec >= 3.5 && preDimAge >= 2.5 && _silentCheckConfirmedGone) ||
                        (userIdleSec >= 6.5 && preDimAge >= 6.5 && sinceBle >= 4.0) ||
                        (userIdleSec >= 3.0 && cCount >= 2 && camNoFaceRecent);

                    if (hitFullLock)
                    {
                        double totalSec = cStart == DateTime.MinValue ? 3.5 : Math.Max(1.0, (now - cStart).TotalSeconds);
                        int dispRssi = _lastRawRssi < 0 ? _lastRawRssi : rssi;
                        string burstTag = GetRecentBurstsTag();
                        ResetCusum();
                        ClosePreDims();
                        LogTelemetry("LOCK_FAST", dispRssi, rssi, 0, sinceBle, userIdleSec, "bursts=" + burstTag);
                        Lock(string.Format(I18n.T("手机移开快锁（{0} dBm < {1} dBm · {2:F1}s · 近包=[{3}] · 空闲={4:F0}s）",
                            "Fast lock ({0} dBm < {1} dBm · {2:F1}s · bursts=[{3}] · idle={4:F0}s)"),
                            dispRssi, Config.LockRssi, totalSec, burstTag, userIdleSec), false);
                        return;
                    }

                    if (hitPreDim)
                    {
                        int dispRssi = _lastRawRssi < 0 ? _lastRawRssi : rssi;
                        if (_preDimShownAt == DateTime.MinValue)
                            LogTelemetry("PREDIM_SHOW", dispRssi, rssi, 0, sinceBle, userIdleSec, "bursts=" + GetRecentBurstsTag());
                        string dimMsg = string.Format(I18n.T("⏳ 检测到手机移开（{0} dBm）· 动鼠标可取消...", "⏳ Phone moving away ({0} dBm) · Move mouse to cancel..."), dispRssi);
                        if (Config.PreDimEnabled) ShowOrUpdatePreDims(dimMsg);
                        LastStateMessage = string.Format(I18n.T("正在快锁（{0} dBm < {1} dBm）...", "Fast-locking ({0} dBm < {1} dBm)..."), dispRssi, Config.LockRssi);
                        return;
                    }
                }
                else
                {
                    ClosePreDims();
                }

                // Fallback Trigger 1b (when FastLockEnabled is OFF): classic grace countdown
                if (!Config.FastLockEnabled && isWeakSignal)
                {
                    if (userIdleSec < 4.0)
                    {
                        _awayStartedAt = DateTime.MinValue;
                        _awayLoggedForCurrentEpisode = false;
                        LastStateMessage = string.Format(I18n.T("键鼠活跃防误锁 · {0} dBm", "Active input guard · {0} dBm"), rssi);
                        return;
                    }
                    if (_awayStartedAt == DateTime.MinValue)
                    {
                        _awayStartedAt = now;
                        if (!_awayLoggedForCurrentEpisode)
                        {
                            _awayLoggedForCurrentEpisode = true;
                            Log(string.Format(I18n.T("⏳ 检测到离开（信号 {0} dBm < {1} dBm），{2}s 后自动锁屏...",
                                "⏳ Signal weak ({0} dBm < {1} dBm), veiling in {2}s..."), rssi, Config.LockRssi, Config.LeaveGraceSeconds));
                        }
                    }
                    double awaySec = (now - _awayStartedAt).TotalSeconds;
                    int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)awaySec);
                    LastStateMessage = string.Format(I18n.T("信号偏弱 ({0} dBm)，{1}s 后锁屏", "Weak signal ({0} dBm), veil in {1}s"), rssi, remain);

                    if (awaySec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                    {
                        string burstTag = GetRecentBurstsTag();
                        LogTelemetry("LOCK_WEAK", rssi, rssi, 0, sinceBle, userIdleSec, "bursts=" + burstTag);
                        Lock(string.Format(I18n.T("离开工位（信号 {0} dBm < {1} dBm · 近包=[{2}]）", "Moved away ({0} dBm < {1} dBm · bursts=[{2}])"),
                            rssi, Config.LockRssi, burstTag), false);
                    }
                    return;
                }

                // Trigger 2: BLE went silent (common when Xiaomi/Android phone screen locks right on your desk!)
                if (isSilent)
                {
                    // Run non-blocking 9s GATT liveness check (retries faster after 1st miss to confirm true BT-off/far-away)
                    int retryInterval = _silentGattFailCount > 0 ? 3 : 12;
                    if (!_silentCheckInFlight && (now - _lastSilentCheckAt).TotalSeconds >= retryInterval)
                    {
                        CheckSilentPhoneLivenessAsync();
                    }

                    // Case 2a: Confirmed unreachable by 2 consecutive 9s GATT probes (phone BT off or >10m away)
                    if (_silentCheckConfirmedGone)
                    {
                        // FIRST-PRINCIPLES GUARD: NEVER slam lock in an actively typing/mousing user's face!
                        // Also respect manual PIN unlock cooldown and recent local camera face confirmation.
                        if (userIdleSec < 8.0 || camFaceRecent || now < _manualUnlockCooldownUntil)
                        {
                            _awayStartedAt = DateTime.MinValue;
                            _awayLoggedForCurrentEpisode = false;
                            if ((now - _lastActiveGuardLogAt).TotalSeconds >= 30.0)
                            {
                                _lastActiveGuardLogAt = now;
                                LogTelemetry("OFFLINE_ACTIVE_GUARD", _lastRawRssi, rssi, _silentGattFailCount, sinceBle, userIdleSec,
                                    now < _manualUnlockCooldownUntil ? "manual_cooldown" : (camFaceRecent ? "cam_face" : "active_input"));
                            }
                            LastStateMessage = I18n.T("手机蓝牙暂静默/未响应 · 键鼠活跃防误锁", "Phone BLE quiet/unreachable · Active input guard");
                            return;
                        }

                        if (_awayStartedAt == DateTime.MinValue)
                        {
                            _awayStartedAt = now;
                            if (!_awayLoggedForCurrentEpisode)
                            {
                                _awayLoggedForCurrentEpisode = true;
                                Log(string.Format(I18n.T("⏳ 手机蓝牙连续离线且键鼠空闲，{0}s 后自动锁屏...", "⏳ Phone unreachable & PC idle, veiling in {0}s..."), Config.LeaveGraceSeconds));
                            }
                        }
                        double awaySec = (now - _awayStartedAt).TotalSeconds;
                        int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)awaySec);
                        LastStateMessage = string.Format(I18n.T("手机蓝牙离线，{0}s 后锁屏", "Phone offline, veil in {0}s"), remain);
                        if (awaySec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                        {
                            LogTelemetry("LOCK_OFFLINE", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "gatt_fails=" + _silentGattFailCount);
                            Lock(string.Format(I18n.T("手机蓝牙离开/已关闭（静默 {0}s · 空闲 {1:F0}s · GATT离线）", "Phone out of Bluetooth range ({0}s silent · idle {1:F0}s · GATT offline)"), (int)sinceBle, userIdleSec), false);
                        }
                        return;
                    }

                    // Case 2b: Phone is still reachable over radio (Xiaomi/Android screen-off BLE sleep!)
                    if (camFaceRecent || (!camOnDemand && userIdleSec < 30) || (camOnDemand && userIdleSec < 12))
                    {
                        _awayStartedAt = DateTime.MinValue;
                        _awayLoggedForCurrentEpisode = false;
                        LastStateMessage = camFaceRecent
                            ? I18n.T("手机息屏静默 · 摄像头确认人在座位", "Phone BLE idle · Camera confirms presence")
                            : I18n.T("手机息屏省电静默中 · 键鼠活跃保持解锁", "Phone BLE idle · Keyboard/mouse active");
                        return;
                    }

                    // On-demand camera verification when BLE silent >= 25s and user idle >= 12s
                    if (camOnDemand && sinceBle >= 25 && userIdleSec >= 12 && !_camCheckInFlight && (now - _lastCamCheckAt).TotalSeconds >= 12.0)
                    {
                        RunCameraPresenceCheckAsync(false);
                    }
                    if (camOnDemand && sinceBle >= 25 && userIdleSec >= 12 && camNoFaceRecent && now >= _manualUnlockCooldownUntil)
                    {
                        LogTelemetry("LOCK_SILENT_CAM", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "cam=ondemand_empty");
                        Lock(string.Format(I18n.T("离开工位（蓝牙静默 {0}s + 摄像头确认无人）", "Away (BLE silent {0}s + camera empty)"), (int)sinceBle), false);
                        return;
                    }
                    if (camOnDemand && userIdleSec < 30)
                    {
                        _awayStartedAt = DateTime.MinValue;
                        LastStateMessage = I18n.T("手机息屏静默 · 正在按需校验在位状态...", "Phone BLE idle · Verifying presence...");
                        return;
                    }

                    // If GATT just confirmed phone is STILL ALIVE AND last burst before silence was clearly on-desk,
                    // extend silent tolerance so screen-off phones sitting next to the PC don't false-lock!
                    bool gattAliveRecent = _lastGattAliveAt != DateTime.MinValue && (now - _lastGattAliveAt).TotalSeconds <= 30;
                    bool lastWasOnDesk = _lastBurstRssi < 0 && _lastBurstRssi >= Config.LockRssi + 4;
                    int effectiveSilentLimit = (gattAliveRecent && lastWasOnDesk)
                        ? Math.Max(120, silentLimit * 2)
                        : silentLimit;

                    if (sinceBle < effectiveSilentLimit)
                    {
                        _awayStartedAt = DateTime.MinValue;
                        LastStateMessage = string.Format(I18n.T("手机息屏静默 ({0}s / 容忍 {1}s{2})", "Phone BLE quiet ({0}s / {1}s{2})"),
                            (int)sinceBle, effectiveSilentLimit, gattAliveRecent ? I18n.T(" · GATT在线", " · GATT OK") : "");
                        return;
                    }

                    if (_awayStartedAt == DateTime.MinValue)
                    {
                        _awayStartedAt = now;
                        if (!_awayLoggedForCurrentEpisode)
                        {
                            _awayLoggedForCurrentEpisode = true;
                            Log(string.Format(I18n.T("⏳ 持续 {0}s 无蓝牙广播且键鼠空闲，即将自动锁屏...", "⏳ No BLE adv for {0}s and PC idle, veiling soon..."), (int)sinceBle));
                        }
                    }
                    double silentAway = (now - _awayStartedAt).TotalSeconds;
                    int remS = Math.Max(0, 6 - (int)silentAway);
                    LastStateMessage = string.Format(I18n.T("无信号且键鼠空闲，{0}s 后锁屏", "No BLE & idle, veil in {0}s"), remS);
                    if (silentAway >= 6 && now >= _manualUnlockCooldownUntil)
                    {
                        LogTelemetry("LOCK_SILENT", _lastRawRssi, rssi, 0, sinceBle, userIdleSec, "gattAlive=" + gattAliveRecent);
                        Lock(string.Format(I18n.T("离开工位（静默 {0}s 且键鼠空闲 {1:F0}s）", "Away (BLE silent {0}s & idle {1:F0}s)"), (int)sinceBle, userIdleSec), false);
                    }
                    return;
                }

                // Healthy strong BLE signal at desk
                _awayStartedAt = DateTime.MinValue;
                _awayLoggedForCurrentEpisode = false;
                _silentCheckConfirmedGone = false;
                LastStateMessage = string.Format(I18n.T("手机在工位 · {0} dBm · {1}s 前", "Phone at desk · {0} dBm · {1}s ago"), rssi, (int)sinceBle);
            }
            else
            {
                _awayStartedAt = DateTime.MinValue;
                _awayLoggedForCurrentEpisode = false;
                if (now < _manualLockHoldUntil)
                {
                    int holdRem = Math.Max(1, (int)(_manualLockHoldUntil - now).TotalSeconds);
                    LastStateMessage = string.Format(I18n.T("手动锁屏保护中（{0}s 后恢复自动靠近解锁）", "Manual veil hold ({0}s before auto-unlock)"), holdRem);
                    return;
                }

                // v2.2 Click-to-Verify mode: stay deterministically locked until user taps the veil (0 accidental unlocks!)
                if (Config.ClickToVerifyUnlock)
                {
                    if (!hasFreshBle && sinceBle >= 45.0) RestartBleWatcher("locked_click_verify_silent");
                    LastStateMessage = GetLockScreenStatusText();
                    return;
                }

                // Leave-Armed State Machine: after a manual lock while standing at desk, wait until the
                // phone actually moves away or goes quiet once before arming proximity auto-unlock!
                if (!IsAutoUnlockArmed)
                {
                    double lockedSec = _lockedAt == DateTime.MinValue ? 0 : (now - _lockedAt).TotalSeconds;
                    bool leftWeak = hasFreshBle && _lastBurstRssi < 0 && _lastBurstRssi < Config.LockRssi;
                    bool leftQuiet = sinceBle >= 12.0;
                    if (lockedSec >= 6.0 && (leftWeak || leftQuiet))
                    {
                        IsAutoUnlockArmed = true;
                        _arriveStartedAt = DateTime.MinValue;
                        Config.PersistedLockArmed = true;
                        SaveConfig();
                        LogTelemetry("AUTO_UNLOCK_ARMED", _lastBurstRssi, rssi, 0, sinceBle, userIdleSec, leftWeak ? "weak_signal" : "ble_quiet");
                        Log(I18n.T("● 已检测到离开，靠近自动解锁已激活（也可随时同屏输 PIN）", "● Departure detected — proximity auto-unlock armed (or enter PIN here)"));
                    }
                    else
                    {
                        LastStateMessage = GetLockScreenStatusText();
                        return;
                    }
                }

                // Dual-Path Resilient Auto-Unlock:
                // Path A: Strong desk signal (>= UnlockRssi) -> instant unlock (< 0.5s)
                // Path B: 2 consecutive committed bursts comfortably above lock floor (>= LockRssi + 6) -> handles face-down/angled phone!
                bool fallbackDeskNear = hasFreshBle && _unlockRecoveryStreak >= 2 && _lastBurstRssi < 0 && _lastBurstRssi >= Config.LockRssi + 6;
                if (isNear || fallbackDeskNear)
                {
                    if (_arriveStartedAt == DateTime.MinValue) _arriveStartedAt = now;
                    double needHold = isNear ? 0.35 : 0.6;
                    if ((now - _arriveStartedAt).TotalSeconds >= needHold)
                    {
                        int dispRssi = isNear ? rssi : _lastBurstRssi;
                        ResetCusum();
                        LogTelemetry("UNLOCK_AUTO", dispRssi, rssi, 0, sinceBle, userIdleSec, isNear ? "direct" : "fallback_2burst");
                        Unlock(string.Format(I18n.T("手机回到工位（{0} dBm · 近包=[{1}]）", "Phone returned to desk ({0} dBm · bursts=[{1}])"),
                            dispRssi, GetRecentBurstsTag()), false);
                    }
                }
                else
                {
                    _arriveStartedAt = DateTime.MinValue;
                    if (!hasFreshBle && sinceBle >= 45.0) RestartBleWatcher("locked_silent");
                    LastStateMessage = GetLockScreenStatusText();
                }
            }
        }

        private async void RunCameraPresenceCheckAsync(bool keepSessionOpen)
        {
            _camCheckInFlight = true;
            _lastCamCheckAt = DateTime.Now;
            try
            {
                CameraPresenceResult res = await _cameraVerifier.CheckOnceAsync(keepSessionOpen, 3500);
                double idleSec = NativeMethods.GetUserIdleSeconds();
                double sinceBle = LastBlePacketTime == DateTime.MinValue ? 0 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
                if (res.Status == CameraPresenceStatus.FacePresent)
                {
                    _lastCamFaceSeenAt = DateTime.Now;
                    _camConsecutiveNoFace = 0;
                    _lastCamNoFaceAt = DateTime.MinValue;
                    LogTelemetry("CAM_FACE_KEEP", _lastRawRssi, EffectiveRssi, res.FaceCount, sinceBle, idleSec, res.ElapsedMs + "ms");
                }
                else if (res.Status == CameraPresenceStatus.NoFace)
                {
                    _lastCamNoFaceAt = DateTime.Now;
                    _camConsecutiveNoFace++;
                    LogTelemetry("CAM_NO_FACE", _lastRawRssi, EffectiveRssi, _camConsecutiveNoFace, sinceBle, idleSec, res.ElapsedMs + "ms");
                }
                else
                {
                    _camConsecutiveNoFace = 0;
                    LogTelemetry("CAM_UNAVAIL", _lastRawRssi, EffectiveRssi, 0, sinceBle, idleSec, res.Detail + ":" + res.ElapsedMs + "ms");
                }
            }
            catch { }
            finally
            {
                _camCheckInFlight = false;
            }
        }

        private async void CheckSilentPhoneLivenessAsync()
        {
            _silentCheckInFlight = true;
            _lastSilentCheckAt = DateTime.Now;
            try
            {
                // 9000ms timeout accounts for Xiaomi/Android deep-sleep BLE connection intervals (~4.5-7s)
                var res = await BluetoothHelper.ProbePhoneOverTheAirAsync(
                    Config.TargetAddress, Config.TargetBleAddress, Config.TargetName, 9000);
                double idleSec = NativeMethods.GetUserIdleSeconds();
                double sinceBle = LastBlePacketTime == DateTime.MinValue ? 0 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
                if (res.Reachable)
                {
                    _silentGattFailCount = 0;
                    _silentCheckConfirmedGone = false;
                    _lastGattAliveAt = DateTime.Now;
                    LogTelemetry("GATT_OK", _lastRawRssi, EffectiveRssi, 0, sinceBle, idleSec, res.Source + ":" + res.ElapsedMs + "ms");
                    // Phone is alive over GATT yet BLE watcher saw no packets for >= 45s -> refresh Windows BLE watcher
                    if (sinceBle >= 45.0) RestartBleWatcher("gatt_ok_ble_stale");
                }
                else
                {
                    _silentGattFailCount++;
                    // Require 2 consecutive failed GATT probes before declaring truly offline (eliminates single-timeout false locks)
                    _silentCheckConfirmedGone = (_silentGattFailCount >= 2);
                    LogTelemetry("GATT_FAIL", _lastRawRssi, EffectiveRssi, _silentGattFailCount, sinceBle, idleSec, res.Source + ":" + res.Detail + ":" + res.ElapsedMs + "ms");
                    if (_silentGattFailCount == 2) RestartBleWatcher("gatt_fail_2");
                }
            }
            catch (Exception ex)
            {
                _silentGattFailCount++;
                _silentCheckConfirmedGone = (_silentGattFailCount >= 2);
                LogTelemetry("GATT_ERR", _lastRawRssi, EffectiveRssi, _silentGattFailCount, 0, NativeMethods.GetUserIdleSeconds(), ex.Message);
            }
            finally
            {
                _silentCheckInFlight = false;
            }
        }

        private void EvaluateReachabilityMode(DateTime now)
        {
            if (IsCalibrating) return;
            if (IsLocked && IsManualPersistentLock)
            {
                LastStateMessage = I18n.T("🔒 手工持久锁（需手动按 Ctrl+Alt+Shift+U 解锁）", "🔒 Manual persistent lock (manual unlock only)");
                return;
            }
            double sinceSeen = LastSeenTime == DateTime.MinValue ? 999999 : (now - LastSeenTime).TotalSeconds;
            if (!IsLocked)
            {
                if (!Config.AutoLockOnLeave)
                {
                    LastStateMessage = I18n.T("就绪（远距模式）· 离开按 Win+Alt+L 锁屏", "Ready (Far) · Press Win+Alt+L to lock");
                    return;
                }
                if (_consecutiveMisses > 0 && _firstMissAt != DateTime.MinValue)
                {
                    double missSec = (now - _firstMissAt).TotalSeconds;
                    int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)missSec);
                    LastStateMessage = string.Format(I18n.T("手机离线检测中，{0}s 后锁屏", "Phone unreachable, veil in {0}s"), remain);
                    if (_consecutiveMisses >= 2 && missSec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                    {
                        Lock(string.Format(I18n.T("手机断开离开（持续 {0}s）", "Phone disconnected ({0}s)"), (int)missSec), false);
                    }
                }
                else
                {
                    string seenPart = LastSeenTime == DateTime.MinValue
                        ? I18n.T("连接检查中...", "Checking...")
                        : string.Format(I18n.T("{0}s 前在线", "Online {0}s ago"), (int)sinceSeen);
                    LastStateMessage = I18n.T("手机在线（远距兼容） · ", "Phone online (Far) · ") + seenPart;
                }
            }
            else
            {
                if (now < _manualLockHoldUntil) return;
                if (_consecutiveMisses == 0 && LastSeenTime != DateTime.MinValue && sinceSeen <= Math.Max(10, Config.ProbeIntervalSeconds + 4))
                {
                    Unlock(I18n.T("手机重新连回", "Phone reconnected"), false);
                }
                else
                {
                    LastStateMessage = I18n.T("已锁屏 · 等待手机返回...", "Veiled · Waiting for phone...");
                }
            }
        }

        public async Task<BluetoothHelper.ProbeResult> RunDiagnosticProbeAsync(ulong classicAddr, ulong bleAddr, string name)
        {
            int rssi = GetRecentBleRssi(classicAddr, bleAddr);
            if (rssi < 0)
            {
                var fast = new BluetoothHelper.ProbeResult { Reachable = true, Source = "BLE", Detail = rssi + " dBm", ElapsedMs = 0 };
                Log(string.Format(I18n.T("✓ 连通测试成功 [BLE] {0} dBm", "✓ Signal test OK [BLE] {0} dBm"), rssi));
                return fast;
            }
            var res = await BluetoothHelper.ProbePhoneOverTheAirAsync(classicAddr, bleAddr, name, 6000);
            Log(string.Format(I18n.T("测试 [{0}] 结果={1} ({2}ms · {3})", "Test [{0}] ok={1} ({2}ms · {3})"),
                res.Source, res.Reachable ? I18n.T("在线", "Online") : I18n.T("离线", "Offline"), res.ElapsedMs, res.Detail));
            return res;
        }

        private async void StartOverTheAirProbeAsync()
        {
            _probeRunning = true;
            try
            {
                BluetoothHelper.ProbeResult res = await BluetoothHelper.ProbePhoneOverTheAirAsync(
                    Config.TargetAddress, Config.TargetBleAddress, Config.TargetName, 6000);
                if (res.Reachable)
                {
                    _consecutiveMisses = 0;
                    _firstMissAt = DateTime.MinValue;
                    LastSeenTime = DateTime.Now;
                }
                else
                {
                    if (_consecutiveMisses == 0)
                    {
                        _firstMissAt = DateTime.Now;
                        if (!IsLocked) Log(I18n.T("⏳ 蓝牙未响应，开始离开倒计时...", "⏳ Bluetooth unreachable, starting leave timer..."));
                    }
                    _consecutiveMisses++;
                }
            }
            finally { _probeRunning = false; }
        }

        private async void StartPingProbeAsync(string host)
        {
            _probeRunning = true;
            try
            {
                bool ok = await Task.Run(() =>
                {
                    try { using (Ping p = new Ping()) { PingReply r = p.Send(host, 1800); return r != null && r.Status == IPStatus.Success; } }
                    catch { return false; }
                });
                if (ok)
                {
                    _consecutiveMisses = 0;
                    _firstMissAt = DateTime.MinValue;
                    LastSeenTime = DateTime.Now;
                }
                else
                {
                    if (_consecutiveMisses == 0)
                    {
                        _firstMissAt = DateTime.Now;
                        if (!IsLocked) Log(I18n.T("⏳ 局域网 Ping 无响应，开始倒计时...", "⏳ LAN ping timeout, starting leave timer..."));
                    }
                    _consecutiveMisses++;
                }
            }
            finally { _probeRunning = false; }
        }

        public class ClickVerifyResult
        {
            public bool Verified { get; set; }
            public string Detail { get; set; }
        }

        public async Task<ClickVerifyResult> VerifyPhoneForClickUnlockAsync()
        {
            if (Config.Mode == "WiFiPing")
            {
                string host = (Config.PingHost ?? "").Trim();
                if (string.IsNullOrEmpty(host))
                    return new ClickVerifyResult { Verified = false, Detail = I18n.T("未设置局域网 IP", "No LAN IP set") };
                bool ok = await Task.Run(() =>
                {
                    try { using (Ping p = new Ping()) { PingReply r = p.Send(host, 1500); return r != null && r.Status == IPStatus.Success; } }
                    catch { return false; }
                });
                return new ClickVerifyResult
                {
                    Verified = ok,
                    Detail = ok ? I18n.T("点击验证手机在线 (LAN)", "Click-verified phone online (LAN)") : I18n.T("局域网未响应", "LAN unreachable")
                };
            }

            if (Config.TargetAddress == 0)
                return new ClickVerifyResult { Verified = false, Detail = I18n.T("未绑定手机", "No phone paired") };

            // Fast path: fresh desk-range BLE packet already in cache (show crisp 260ms pulse before unveiling)
            DateTime now = DateTime.Now;
            double sinceBle = LastBlePacketTime == DateTime.MinValue ? 999 : (now - LastBlePacketTime).TotalSeconds;
            bool fastNear = sinceBle <= 12.0 && EffectiveRssi < 0 &&
                (EffectiveRssi >= Config.UnlockRssi || (_unlockRecoveryStreak >= 2 && EffectiveRssi >= Config.LockRssi + 6));
            if (fastNear)
            {
                await Task.Delay(260);
                return new ClickVerifyResult
                {
                    Verified = true,
                    Detail = string.Format(I18n.T("点击验证手机在附近（{0} dBm）", "Click-verified phone nearby ({0} dBm)"), EffectiveRssi)
                };
            }

            // Active window (~2.4s): fire parallel over-the-air GATT wakeup probe while polling fresh BLE packets
            Task<BluetoothHelper.ProbeResult> gattTask = BluetoothHelper.ProbePhoneOverTheAirAsync(
                Config.TargetAddress, Config.TargetBleAddress, Config.TargetName, 2200);

            DateTime deadline = DateTime.Now.AddMilliseconds(2400);
            while (DateTime.Now < deadline)
            {
                await Task.Delay(120);
                DateTime cur = DateTime.Now;
                double age = LastBlePacketTime == DateTime.MinValue ? 999 : (cur - LastBlePacketTime).TotalSeconds;
                if (age <= 8.0 && EffectiveRssi < 0 &&
                    (EffectiveRssi >= Config.UnlockRssi || (_lastBurstRssi < 0 && _lastBurstRssi >= Config.LockRssi + 6)))
                {
                    return new ClickVerifyResult
                    {
                        Verified = true,
                        Detail = string.Format(I18n.T("点击验证手机在附近（{0} dBm）", "Click-verified phone nearby ({0} dBm)"), EffectiveRssi)
                    };
                }
                if (gattTask.IsCompleted) break;
            }

            BluetoothHelper.ProbeResult gattRes = null;
            if (gattTask.IsCompleted && !gattTask.IsFaulted && !gattTask.IsCanceled)
                gattRes = gattTask.Result;

            double finalAge = LastBlePacketTime == DateTime.MinValue ? 999 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
            bool explicitlyFar = (finalAge <= 15.0 && EffectiveRssi < 0 && EffectiveRssi < Config.LockRssi);

            if (gattRes != null && gattRes.Reachable && !explicitlyFar)
            {
                return new ClickVerifyResult
                {
                    Verified = true,
                    Detail = string.Format(I18n.T("点击验证手机在线 [{0} {1}ms]", "Click-verified phone reachable [{0} {1}ms]"), gattRes.Source, gattRes.ElapsedMs)
                };
            }

            string failReason = explicitlyFar
                ? string.Format(I18n.T("信号偏远 {0} dBm", "Too far {0} dBm"), EffectiveRssi)
                : I18n.T("蓝牙无响应或手机较远", "No nearby BLE signal");
            return new ClickVerifyResult { Verified = false, Detail = failReason };
        }

        public void StartAnimatedUnlock(string reason, bool isManual)
        {
            if (!IsLocked || _unlockAnimInFlight) return;
            _unlockAnimInFlight = true;
            foreach (LockCurtainForm f in _curtains) f.BeginUnlockAnimation();
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 430;
            t.Tick += (s, e) =>
            {
                t.Stop();
                t.Dispose();
                _unlockAnimInFlight = false;
                Unlock(reason, isManual);
            };
            t.Start();
        }

        public void LockAutoUnlockReady()
        {
            if (IsLocked) return;
            IsLocked = true;
            IsManualPersistentLock = false;
            IsRemoteClickThrough = false;
            IsAutoUnlockArmed = false;
            AllowCurtainClose = false;
            _lockedAt = DateTime.Now;
            _arriveStartedAt = DateTime.MinValue;
            _manualLockHoldUntil = DateTime.MinValue;
            _awayStartedAt = DateTime.MinValue;
            _awayLoggedForCurrentEpisode = false;
            ResetCusum();

            Config.LastLockAt = _lockedAt.ToString("HH:mm:ss");
            Config.PersistedLockMode = "Smart";
            Config.PersistedLockArmed = false;
            Config.PersistedLockSinceIso = _lockedAt.ToString("o");
            SaveConfig();

            LogTelemetry("LOCK_MANUAL_SMART", _lastRawRssi, EffectiveRssi, 0, 0, NativeMethods.GetUserIdleSeconds(), "leave_armed=pending");
            Log(I18n.T("🔒 已手动锁屏（离座后自动激活靠近解锁 · 同屏可随时输 PIN）", "🔒 Locked (leave desk to arm auto-unlock · inline PIN ready)"));
            ShowCurtains();
            UpdateTrayUi();
        }

        public void LockPersistentManual(bool enableRemoteClickThrough)
        {
            if (IsLocked) CloseCurtains();
            IsLocked = true;
            IsManualPersistentLock = true;
            IsRemoteClickThrough = enableRemoteClickThrough;
            IsAutoUnlockArmed = false;
            AllowCurtainClose = false;
            _lockedAt = DateTime.Now;
            _arriveStartedAt = DateTime.MinValue;

            Config.LastLockAt = _lockedAt.ToString("HH:mm:ss");
            Config.PersistedLockMode = enableRemoteClickThrough ? "PersistentRemote" : "PersistentLocal";
            Config.PersistedLockArmed = false;
            Config.PersistedLockSinceIso = _lockedAt.ToString("o");
            SaveConfig();

            Log(enableRemoteClickThrough
                ? I18n.T("🌙 已开启下班持久锁（不自动解锁 · UU 远程穿透兼容）", "🌙 Persistent manual lock ON (no auto-unlock · remote-ready)")
                : I18n.T("🌙 已开启下班持久锁（不自动解锁）", "🌙 Persistent manual lock ON (no auto-unlock)"));
            ShowCurtains();
            UpdateTrayUi();
        }

        public void Lock(string reason, bool isManual)
        {
            if (IsLocked) return;
            IsLocked = true;
            IsManualPersistentLock = false;
            IsRemoteClickThrough = false;
            IsAutoUnlockArmed = !isManual;
            AllowCurtainClose = false;
            _lockedAt = DateTime.Now;
            _arriveStartedAt = DateTime.MinValue;
            if (isManual) _manualLockHoldUntil = DateTime.Now.AddSeconds(10);

            Config.LastLockAt = _lockedAt.ToString("HH:mm:ss");
            Config.PersistedLockMode = "Smart";
            Config.PersistedLockArmed = !isManual;
            Config.PersistedLockSinceIso = _lockedAt.ToString("o");
            SaveConfig();

            Log(string.Format(I18n.T("🔒 已锁屏 · {0}", "🔒 Veiled · {0}"), reason));
            ShowCurtains();
            UpdateTrayUi();
        }

        public void SetInlinePinGuard(bool active)
        {
            _inlinePinGuardActive = active;
            if (active || (IsLocked && !IsRemoteClickThrough)) InstallKeyboardGuard();
            else UninstallKeyboardGuard();
        }

        public void RequestInteractiveUnlock()
        {
            if (!IsLocked) return;
            if (string.IsNullOrEmpty(Config.PinHash))
            {
                Unlock(I18n.T("手动解锁", "Manual unlock"), true);
                return;
            }
            // ZERO separate popup dialogs! Always enter/focus PIN input INSIDE the lock curtain itself.
            foreach (var c in _curtains) c.EnterInlinePinMode();
        }

        public void Unlock(string reason, bool isManual)
        {
            if (!IsLocked) return;
            IsLocked = false;
            IsManualPersistentLock = false;
            IsRemoteClickThrough = false;
            IsAutoUnlockArmed = false;
            _inlinePinGuardActive = false;
            AllowCurtainClose = true;
            _awayStartedAt = DateTime.MinValue;
            _arriveStartedAt = DateTime.MinValue;
            _awayLoggedForCurrentEpisode = false;
            _manualLockHoldUntil = DateTime.MinValue;
            _silentGattFailCount = 0;
            _silentCheckConfirmedGone = false;
            ResetCusum();
            if (isManual)
            {
                _manualUnlockCooldownUntil = DateTime.Now.AddSeconds(60);
                double sinceBle = LastBlePacketTime == DateTime.MinValue ? 999 : (DateTime.Now - LastBlePacketTime).TotalSeconds;
                if (sinceBle >= 20.0) RestartBleWatcher("manual_unlock");
            }

            int durSec = _lockedAt == DateTime.MinValue ? 0 : Math.Max(0, (int)(DateTime.Now - _lockedAt).TotalSeconds);
            Config.LastUnlockAt = DateTime.Now.ToString("HH:mm:ss");
            Config.LastLockDurationSec = durSec;
            Config.PersistedLockMode = "None";
            Config.PersistedLockArmed = false;
            Config.PersistedLockSinceIso = "";
            SaveConfig();

            Log(string.Format(I18n.T("🔓 已解锁 · {0}（本次共锁屏 {1}）", "🔓 Unveiled · {0} (veiled for {1})"),
                reason, I18n.FormatDuration(durSec)));
            CloseCurtains();
            UpdateTrayUi();
            if (_trayIcon != null && durSec >= 3 && !reason.Contains("退出") && !reason.Contains("Exit"))
            {
                try
                {
                    _trayIcon.ShowBalloonTip(2500,
                        I18n.T("NearVeil · 已解锁", "NearVeil · Unlocked"),
                        string.Format(I18n.T("本次已锁屏 {0}（{1}）", "Veiled for {0} ({1})"), I18n.FormatDuration(durSec), reason),
                        ToolTipIcon.Info);
                }
                catch { }
            }
        }

        private void ShowOrUpdatePreDims(string message)
        {
            if (_preDims.Count == 0)
            {
                _preDimShownAt = DateTime.Now;
                Screen[] screens = Screen.AllScreens;
                for (int i = 0; i < screens.Length; i++)
                {
                    bool isPrimary = screens[i].Primary || (i == 0 && !screens.Any(s => s.Primary));
                    PreDimForm f = new PreDimForm(screens[i], isPrimary);
                    f.UpdateMessage(message);
                    _preDims.Add(f);
                    f.Show();
                }
            }
            else
            {
                foreach (PreDimForm f in _preDims) f.UpdateMessage(message);
            }
        }

        private void ClosePreDims()
        {
            _preDimShownAt = DateTime.MinValue;
            if (_preDims.Count == 0) return;
            foreach (PreDimForm f in _preDims) { try { f.Close(); f.Dispose(); } catch { } }
            _preDims.Clear();
        }

        public void UpdatePrimaryCardScreenBounds(Rectangle screenRect)
        {
            _primaryCardScreenRect = screenRect;
        }

        public void UpdatePrimaryScreenBounds(Rectangle screenRect)
        {
            _primaryScreenBounds = screenRect;
        }

        private void InstallMouseGuard()
        {
            if (_mouseHookHandle != IntPtr.Zero) return;
            if (!Config.AntiBumpInputShield) return;
            try
            {
                _mouseHookProc = OnLowLevelMouse;
                IntPtr hMod = IntPtr.Zero;
                try
                {
                    using (Process cur = Process.GetCurrentProcess())
                    using (ProcessModule mod = cur.MainModule)
                    {
                        if (mod != null) hMod = NativeMethods.GetModuleHandle(mod.ModuleName);
                    }
                }
                catch { }
                _mouseHookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _mouseHookProc, hMod, 0);
            }
            catch { }
        }

        private void UninstallMouseGuard()
        {
            if (_mouseHookHandle == IntPtr.Zero) return;
            try { NativeMethods.UnhookWindowsHookEx(_mouseHookHandle); } catch { }
            _mouseHookHandle = IntPtr.Zero;
        }

        private IntPtr OnLowLevelMouse(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                // Active ONLY in Smart Veil (never during click-through Remote Lock so kernel HID remote tools keep working)
                if (nCode >= 0 && IsLocked && !IsRemoteClickThrough && Config.AntiBumpInputShield)
                {
                    int msg = wParam.ToInt32();
                    bool isButtonOrWheel = (msg == NativeMethods.WM_LBUTTONDOWN ||
                                            msg == NativeMethods.WM_RBUTTONDOWN ||
                                            msg == NativeMethods.WM_MBUTTONDOWN ||
                                            msg == NativeMethods.WM_MOUSEWHEEL ||
                                            msg == NativeMethods.WM_MOUSEHWHEEL ||
                                            msg == NativeMethods.WM_XBUTTONDOWN);
                    if (isButtonOrWheel)
                    {
                        NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(
                            lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                        // CRITICAL: Always allow injected mouse input (LLMHF_INJECTED / LLMHF_LOWER_IL_INJECTED) for AI agents & GUI automation!
                        if ((info.flags & (NativeMethods.LLMHF_INJECTED | NativeMethods.LLMHF_LOWER_IL_INJECTED)) == 0)
                        {
                            // Allow clicks inside the PIN card, and in Click-to-Verify mode allow left-click anywhere on the solid primary curtain (zero leak underneath!)
                            Rectangle card = _primaryCardScreenRect;
                            bool insideCard = !card.IsEmpty && card.Contains(info.pt.X, info.pt.Y);
                            bool isTapOnPrimaryCurtain = (msg == NativeMethods.WM_LBUTTONDOWN) &&
                                Config.ClickToVerifyUnlock && !_primaryScreenBounds.IsEmpty &&
                                _primaryScreenBounds.Contains(info.pt.X, info.pt.Y);
                            if (!insideCard && !isTapOnPrimaryCurtain)
                            {
                                DateTime now = DateTime.Now;
                                if ((now - _lastRefocusPostAt).TotalMilliseconds >= 200)
                                {
                                    _lastRefocusPostAt = now;
                                    _uiContext.Post(_ => RefocusUnlockInput(), null);
                                }
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }
            catch { }
            return NativeMethods.CallNextHookEx(_mouseHookHandle, nCode, wParam, lParam);
        }

        private void InstallKeyboardGuard()
        {
            if (_kbHookHandle != IntPtr.Zero) return;
            try
            {
                _kbHookProc = OnLowLevelKeyboard;
                IntPtr hMod = IntPtr.Zero;
                try
                {
                    using (Process cur = Process.GetCurrentProcess())
                    using (ProcessModule mod = cur.MainModule)
                    {
                        if (mod != null) hMod = NativeMethods.GetModuleHandle(mod.ModuleName);
                    }
                }
                catch { }
                _kbHookHandle = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _kbHookProc, hMod, 0);
            }
            catch { }
        }

        private void UninstallKeyboardGuard()
        {
            if (_kbHookHandle == IntPtr.Zero) return;
            try { NativeMethods.UnhookWindowsHookEx(_kbHookHandle); } catch { }
            _kbHookHandle = IntPtr.Zero;
        }

        private IntPtr OnLowLevelKeyboard(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                bool activeGuard = _inlinePinGuardActive || (IsLocked && !IsRemoteClickThrough);
                if (nCode >= 0 && activeGuard)
                {
                    int msg = wParam.ToInt32();
                    // Only intercept key-DOWN; never block key-UP so modifier keys can never stick
                    if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                    {
                        NativeMethods.KBDLLHOOKSTRUCT info = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(
                            lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));

                        // CRITICAL: Always allow injected keystrokes (LLKHF_INJECTED) so background AI/GUI automation keeps working!
                        if ((info.flags & NativeMethods.LLKHF_INJECTED) == 0)
                        {
                            uint vk = info.vkCode;
                            bool isModifier = (vk == 0x10 || vk == 0xA0 || vk == 0xA1 || // Shift
                                               vk == 0x11 || vk == 0xA2 || vk == 0xA3 || // Ctrl
                                               vk == 0x12 || vk == 0xA4 || vk == 0xA5 || // Alt
                                               vk == 0x5B || vk == 0x5C);                // LWin / RWin
                            bool altDown = (NativeMethods.GetAsyncKeyState((int)Keys.Menu) & 0x8000) != 0;
                            bool winDown = ((NativeMethods.GetAsyncKeyState((int)Keys.LWin) & 0x8000) != 0) ||
                                           ((NativeMethods.GetAsyncKeyState((int)Keys.RWin) & 0x8000) != 0);
                            bool ctrlDown = (NativeMethods.GetAsyncKeyState((int)Keys.ControlKey) & 0x8000) != 0;
                            bool shiftDown = (NativeMethods.GetAsyncKeyState((int)Keys.ShiftKey) & 0x8000) != 0;
                            bool isEmergencyLegacy = (vk == (uint)Keys.U) && altDown && ctrlDown && shiftDown;
                            bool isEmergencyWinAlt = (vk == (uint)Keys.U) && altDown && winDown;
                            bool isRealOsLock = (vk == (uint)Keys.L) && winDown && !altDown;

                            if (!isModifier && !isEmergencyLegacy && !isEmergencyWinAlt && !isRealOsLock)
                            {
                                // Anti-Bump Shield: in Smart Veil, block physical window/desktop escape combos
                                // (Alt+Tab, Alt+Esc, Alt+F4, Ctrl+Esc, Win+D/M/E/R/Tab/X/I/S/Q) while INJECTED AI input still passes!
                                bool isBumpEscapeCombo = false;
                                if (Config.AntiBumpInputShield && IsLocked && !IsRemoteClickThrough)
                                {
                                    if (altDown && (vk == (uint)Keys.Tab || vk == (uint)Keys.Escape || vk == (uint)Keys.F4))
                                        isBumpEscapeCombo = true;
                                    else if (ctrlDown && vk == (uint)Keys.Escape)
                                        isBumpEscapeCombo = true;
                                    else if (winDown && (vk == (uint)Keys.D || vk == (uint)Keys.M || vk == (uint)Keys.E ||
                                                         vk == (uint)Keys.R || vk == (uint)Keys.Tab || vk == (uint)Keys.X ||
                                                         vk == (uint)Keys.I || vk == (uint)Keys.S || vk == (uint)Keys.Q))
                                        isBumpEscapeCombo = true;
                                }

                                // Exact-HWND focus lock: if foreground window is NOT our primary lock curtain
                                // (blocks hidden chat windows AND even MainForm in the same process), swallow physical keystrokes!
                                if (isBumpEscapeCombo || _primaryCurtainHandle == IntPtr.Zero || NativeMethods.GetForegroundWindow() != _primaryCurtainHandle)
                                {
                                    DateTime now = DateTime.Now;
                                    if ((now - _lastRefocusPostAt).TotalMilliseconds >= 150)
                                    {
                                        _lastRefocusPostAt = now;
                                        _uiContext.Post(_ => RefocusUnlockInput(), null);
                                    }
                                    return (IntPtr)1;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return NativeMethods.CallNextHookEx(_kbHookHandle, nCode, wParam, lParam);
        }

        private void RefocusUnlockInput()
        {
            if (IsLocked && (_inlinePinGuardActive || !IsRemoteClickThrough))
            {
                foreach (LockCurtainForm f in _curtains) f.FocusCurtainWindow();
            }
        }

        private void ShowCurtains()
        {
            _cameraVerifier.ReleasePersistentCamera();
            ClosePreDims();
            CloseCurtains();
            AllowCurtainClose = false;
            Screen[] screens = Screen.AllScreens;
            LockCurtainForm primaryForm = null;
            for (int i = 0; i < screens.Length; i++)
            {
                bool isPrimary = screens[i].Primary || (i == 0 && !screens.Any(s => s.Primary));
                LockCurtainForm form = new LockCurtainForm(screens[i], isPrimary, IsManualPersistentLock, IsRemoteClickThrough, this);
                _curtains.Add(form);
                if (isPrimary) primaryForm = form;
                else form.Show();
            }
            // Show primary curtain LAST so secondary monitors never steal focus from the PIN box / tap CTA
            if (primaryForm != null)
            {
                primaryForm.Show();
                _primaryCurtainHandle = primaryForm.Handle;
                if (!IsRemoteClickThrough) primaryForm.FocusCurtainWindow();
            }
            if (!IsRemoteClickThrough)
            {
                InstallKeyboardGuard();
                InstallMouseGuard();
            }
        }

        private void CloseCurtains()
        {
            _primaryCurtainHandle = IntPtr.Zero;
            _primaryCardScreenRect = Rectangle.Empty;
            _primaryScreenBounds = Rectangle.Empty;
            _unlockAnimInFlight = false;
            UninstallKeyboardGuard();
            UninstallMouseGuard();
            AllowCurtainClose = true;
            foreach (LockCurtainForm f in _curtains) { try { f.Close(); f.Dispose(); } catch { } }
            _curtains.Clear();
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsLocked) _uiContext.Post(_ => ShowCurtains(), null);
        }

        public void ShowMainWindow()
        {
            if (_mainForm == null || _mainForm.IsDisposed) _mainForm = new MainForm(this);
            if (!_mainForm.Visible) _mainForm.Show();
            if (_mainForm.WindowState == FormWindowState.Minimized) _mainForm.WindowState = FormWindowState.Normal;
            _mainForm.Activate();
        }

        public void ShowSetupWizard()
        {
            if (_wizardForm == null || _wizardForm.IsDisposed) _wizardForm = new SetupWizardForm(this);
            if (!_wizardForm.Visible) _wizardForm.Show();
            _wizardForm.Activate();
        }

        public void ShowCalibrationDialog(Action onFinished)
        {
            if (_calibForm == null || _calibForm.IsDisposed)
            {
                _calibForm = new CalibrationForm(this, onFinished);
            }
            if (!_calibForm.Visible) _calibForm.Show();
            if (_calibForm.WindowState == FormWindowState.Minimized) _calibForm.WindowState = FormWindowState.Normal;
            _calibForm.Activate();
        }

        public void Dispose()
        {
            _disposed = true;
            UninstallKeyboardGuard();
            UninstallMouseGuard();
            _cameraVerifier.Dispose();
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            if (_tickTimer != null) { _tickTimer.Stop(); _tickTimer.Dispose(); _tickTimer = null; }
            if (_watcher != null) { try { _watcher.Stop(); } catch { } _watcher = null; }
            ClosePreDims();
            CloseCurtains();
            if (_hotkeyWindow != null) { _hotkeyWindow.Dispose(); _hotkeyWindow = null; }
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
            NativeMethods.SetThreadExecutionState(NativeMethods.ES_CONTINUOUS);
        }
    }

    public class SetupWizardForm : Form
    {
        private readonly GuardController _controller;
        private int _step = 0;
        private Label _lblStepBadge;
        private Label _lblHeading;
        private Label _lblSub;
        private System.Windows.Forms.Panel _body;
        private Button _btnBack;
        private Button _btnNext;

        private Label _lblBtStatus;
        private ComboBox _cmbPhone;
        private DeviceCandidate _chosenDevice;
        private ulong _chosenBleAddr;
        private int _calibratedPeakRssi = 0;

        private Label _lblTestResult;
        private Button _btnCalibrate;
        private ComboBox _cmbPreset;

        private TextBox _txtPin;
        private CheckBox _chkDisableDynLock;
        private CheckBox _chkAutoStart;

        public SetupWizardForm(GuardController controller)
        {
            _controller = controller;
            Text = I18n.T("NearVeil · AI 持续工作与远程控 AI 向导", "NearVeil · Setup Wizard (Keep AI Running)");
            Icon = UiTheme.GetEmbeddedExeIcon();
            Size = new Size(508, 412);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.BgPage;
            Font = UiTheme.FontUi(9.5f, FontStyle.Regular);

            BuildFrame();
            RenderStep(0);
        }

        private void BuildFrame()
        {
            _lblStepBadge = new Label();
            _lblStepBadge.Location = new Point(24, 18);
            _lblStepBadge.Size = new Size(448, 20);
            _lblStepBadge.Font = UiTheme.FontUi(8.5f, FontStyle.Bold);
            _lblStepBadge.ForeColor = UiTheme.AccentBlue;
            Controls.Add(_lblStepBadge);

            _lblHeading = new Label();
            _lblHeading.Location = new Point(24, 40);
            _lblHeading.Size = new Size(448, 28);
            _lblHeading.Font = UiTheme.FontUi(13f, FontStyle.Bold);
            _lblHeading.ForeColor = UiTheme.TextPrimary;
            Controls.Add(_lblHeading);

            _lblSub = new Label();
            _lblSub.Location = new Point(24, 70);
            _lblSub.Size = new Size(448, 22);
            _lblSub.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblSub.ForeColor = UiTheme.TextSecondary;
            Controls.Add(_lblSub);

            _body = UiTheme.CreateCard(24, 102, 444, 202);
            Controls.Add(_body);

            _btnBack = new Button();
            _btnBack.Text = I18n.T("上一步", "Back");
            UiTheme.StyleSecondaryButton(_btnBack);
            _btnBack.Location = new Point(24, 320);
            _btnBack.Size = new Size(92, 34);
            _btnBack.Click += (s, e) => { if (_step > 0) RenderStep(_step - 1); };
            Controls.Add(_btnBack);

            _btnNext = new Button();
            UiTheme.StylePrimaryButton(_btnNext);
            _btnNext.Location = new Point(328, 320);
            _btnNext.Size = new Size(140, 34);
            _btnNext.Click += OnNextClick;
            Controls.Add(_btnNext);
        }

        private void RenderStep(int step)
        {
            _step = step;
            _body.Controls.Clear();
            _btnBack.Visible = (step > 0);

            if (step == 0)
            {
                _lblStepBadge.Text = I18n.T("步骤 1 / 3", "STEP 1 OF 3");
                _lblHeading.Text = I18n.T("配对并选择你的手机", "Select Your Phone");
                _lblSub.Text = I18n.T("离座按 Win+Alt+L 秒锁不断 AI，下班支持远程控 AI 防窥，回来手机靠近自动解锁。", "Press Win+Alt+L to veil (AI keeps running, remote-ready); auto-unlocks on return.");
                _btnNext.Text = I18n.T("下一步", "Next");

                _lblBtStatus = new Label();
                _lblBtStatus.Location = new Point(18, 20);
                _lblBtStatus.Size = new Size(240, 22);
                _lblBtStatus.ForeColor = UiTheme.TextSecondary;
                _lblBtStatus.Text = I18n.T("正在检测蓝牙...", "Checking Bluetooth...");
                _body.Controls.Add(_lblBtStatus);

                Button btnPair = new Button();
                btnPair.Text = I18n.T("打开系统蓝牙配对", "Pair in Windows");
                UiTheme.StyleSecondaryButton(btnPair);
                btnPair.Location = new Point(276, 14);
                btnPair.Size = new Size(150, 30);
                btnPair.Click += (s, e) => { try { Process.Start("ms-settings:bluetooth"); } catch { } };
                _body.Controls.Add(btnPair);

                Label lblPick = new Label();
                lblPick.Text = I18n.T("已配对手机：", "Paired Phone:");
                lblPick.Location = new Point(18, 66);
                lblPick.AutoSize = true;
                _body.Controls.Add(lblPick);

                _cmbPhone = new ComboBox();
                _cmbPhone.DropDownStyle = ComboBoxStyle.DropDownList;
                _cmbPhone.Location = new Point(18, 92);
                _cmbPhone.Size = new Size(408, 28);
                _body.Controls.Add(_cmbPhone);

                Button btnRefresh = new Button();
                btnRefresh.Text = I18n.T("刷新设备列表", "Refresh List");
                UiTheme.StyleSecondaryButton(btnRefresh);
                btnRefresh.Location = new Point(18, 138);
                btnRefresh.Size = new Size(124, 30);
                btnRefresh.Click += (s, e) => LoadDevicesForWizardAsync();
                _body.Controls.Add(btnRefresh);

                LoadDevicesForWizardAsync();
            }
            else if (step == 1)
            {
                _lblStepBadge.Text = I18n.T("步骤 2 / 3", "STEP 2 OF 3");
                _lblHeading.Text = I18n.T("校准解锁距离", "Calibrate Unlock Distance");
                _lblSub.Text = I18n.T("把手机放在平时工位位置（保持不动），校准解锁/锁屏距离。", "Place phone at your desk (keep still) to calibrate thresholds.");
                _btnNext.Text = I18n.T("下一步", "Next");

                Label lblPre = new Label();
                lblPre.Text = I18n.T("触发距离档位：", "Distance Preset:");
                lblPre.Location = new Point(18, 18);
                lblPre.AutoSize = true;
                _body.Controls.Add(lblPre);

                _cmbPreset = new ComboBox();
                _cmbPreset.DropDownStyle = ComboBoxStyle.DropDownList;
                _cmbPreset.Location = new Point(132, 14);
                _cmbPreset.Size = new Size(292, 26);
                _cmbPreset.Items.Add(I18n.PresetDisplay("Desk"));
                _cmbPreset.Items.Add(I18n.PresetDisplay("Room"));
                _cmbPreset.Items.Add(I18n.PresetDisplay("Far"));
                _cmbPreset.SelectedIndex = 0;
                _body.Controls.Add(_cmbPreset);

                _lblTestResult = new Label();
                _lblTestResult.Location = new Point(18, 56);
                _lblTestResult.Size = new Size(408, 56);
                _lblTestResult.Font = UiTheme.FontUi(9.5f, FontStyle.Bold);
                _lblTestResult.ForeColor = UiTheme.TextSecondary;
                _lblTestResult.Text = I18n.T("正在采样工位蓝牙信号（约 4 秒）...", "Sampling desk BLE signal (~4s)...");
                _body.Controls.Add(_lblTestResult);

                _btnCalibrate = new Button();
                _btnCalibrate.Text = I18n.T("校准解锁距离", "Calibrate Distance");
                UiTheme.StyleSecondaryButton(_btnCalibrate);
                _btnCalibrate.Location = new Point(18, 128);
                _btnCalibrate.Size = new Size(182, 34);
                _btnCalibrate.Click += (s, e) => RunWizardCalibrationAsync();
                _body.Controls.Add(_btnCalibrate);

                Button btnPreview = new Button();
                btnPreview.Text = I18n.T("预览防窥幕", "Preview Veil");
                UiTheme.StyleSecondaryButton(btnPreview);
                btnPreview.Location = new Point(212, 128);
                btnPreview.Size = new Size(120, 34);
                btnPreview.Click += (s, e) => _controller.LockAutoUnlockReady();
                _body.Controls.Add(btnPreview);

                RunWizardCalibrationAsync();
            }
            else
            {
                _lblStepBadge.Text = I18n.T("步骤 3 / 3", "STEP 3 OF 3");
                _lblHeading.Text = I18n.T("应急解锁与启动项", "Fallback PIN & Startup");
                _lblSub.Text = I18n.T("强烈建议设置 4 位应急 PIN：手机息屏未感应或没电时，可直接在锁屏同窗口秒解。", "Recommended 4+ char PIN for instant same-window unlock if BLE sleeps or dies.");
                _btnNext.Text = I18n.T("完成并开启守护", "Start Guarding");

                Label lblPin = new Label();
                lblPin.Text = I18n.T("应急解锁 PIN（可选，至少 4 位）：", "Emergency PIN (optional, 4+ chars):");
                lblPin.Location = new Point(18, 22);
                lblPin.AutoSize = true;
                _body.Controls.Add(lblPin);

                _txtPin = new TextBox();
                _txtPin.PasswordChar = '●';
                _txtPin.Location = new Point(18, 48);
                _txtPin.Size = new Size(190, 26);
                _body.Controls.Add(_txtPin);

                Label lblPinNote = new Label();
                lblPinNote.Text = string.IsNullOrEmpty(_controller.Config.PinHash)
                    ? I18n.T("留空则用快捷键解锁", "Leave blank for hotkey unlock")
                    : I18n.T("留空则保留现有 PIN", "Leave blank to keep existing PIN");
                lblPinNote.ForeColor = UiTheme.TextMuted;
                lblPinNote.Location = new Point(220, 52);
                lblPinNote.AutoSize = true;
                _body.Controls.Add(lblPinNote);

                _chkAutoStart = new CheckBox();
                _chkAutoStart.Text = I18n.T("开机自动启动到系统托盘", "Start silently in tray on Windows login");
                _chkAutoStart.Checked = true;
                _chkAutoStart.Location = new Point(18, 102);
                _chkAutoStart.AutoSize = true;
                _body.Controls.Add(_chkAutoStart);

                _chkDisableDynLock = new CheckBox();
                _chkDisableDynLock.Text = I18n.T("关闭系统自带“动态锁”（防止真锁屏中断自动化）", "Disable Windows Dynamic Lock (prevents breaking GUI tasks)");
                _chkDisableDynLock.Checked = true;
                _chkDisableDynLock.Location = new Point(18, 136);
                _chkDisableDynLock.AutoSize = true;
                _body.Controls.Add(_chkDisableDynLock);
            }
        }

        private async void LoadDevicesForWizardAsync()
        {
            string radio = await BluetoothHelper.GetBluetoothRadioStatusAsync();
            if (IsDisposed || _lblBtStatus == null) return;
            _lblBtStatus.Text = radio;

            var paired = await BluetoothHelper.GetPairedDevicesAsync();
            var bleAdv = _controller.GetDiscoveredBleSnapshot();
            if (IsDisposed || _cmbPhone == null) return;

            List<DeviceCandidate> all = new List<DeviceCandidate>();
            all.AddRange(paired);
            foreach (var b in bleAdv) if (!all.Any(x => x.Address == b.Address)) all.Add(b);

            _cmbPhone.Items.Clear();
            int sel = -1;
            for (int i = 0; i < all.Count; i++)
            {
                _cmbPhone.Items.Add(all[i]);
                if (_controller.Config.TargetAddress != 0 && all[i].Address == _controller.Config.TargetAddress) sel = i;
            }
            if (sel >= 0) _cmbPhone.SelectedIndex = sel;
            else if (all.Count > 0) _cmbPhone.SelectedIndex = 0;
            else
            {
                _cmbPhone.Items.Add(I18n.T("未发现已配对手机，请先点击右上角配对", "No paired phone found — click 'Pair in Windows'"));
                _cmbPhone.SelectedIndex = 0;
            }
        }

        private async void RunWizardCalibrationAsync()
        {
            if (_chosenDevice == null) return;
            _btnCalibrate.Enabled = false;
            _lblTestResult.ForeColor = UiTheme.TextSecondary;
            _lblTestResult.Text = I18n.T("正在采样工位 BLE 信号（请保持手机在桌边 4 秒）...", "Sampling desk BLE signal (keep phone near desk for 4s)...");

            _chosenBleAddr = await BluetoothHelper.FindMatchingBleAddressAsync(_chosenDevice.Name, _chosenDevice.Address);
            int peak = await _controller.CalibrateDeskRssiAsync(_chosenDevice.Address, _chosenBleAddr, _chosenDevice.Name);
            if (IsDisposed) return;

            if (peak < 0)
            {
                _calibratedPeakRssi = peak;
                int u = Math.Min(-45, peak - 2);
                int l = peak - 10;
                _lblTestResult.ForeColor = UiTheme.StatusGreen;
                _lblTestResult.Text = string.Format(
                    I18n.T("✓ 工位实测信号：{0} dBm\n已自动校准：回到工位 ≥ {1} dBm 解锁 · 离开 < {2} dBm 锁屏",
                           "✓ Desk baseline: {0} dBm\nCalibrated: Unlock >= {1} dBm · Veil < {2} dBm"),
                    peak, u, l);
            }
            else
            {
                _calibratedPeakRssi = 0;
                _lblTestResult.ForeColor = UiTheme.StatusAmber;
                _lblTestResult.Text = I18n.T(
                    "⚠ 4 秒内未捕获 BLE 广播（部分机型熄屏后停止广播）。\n可重试校准，或切到“远距兼容”档位。",
                    "⚠ No BLE packets seen in 4s. Retry or select 'Far Range' preset.");
            }
            _btnCalibrate.Enabled = true;
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_step == 0)
            {
                if (!(_cmbPhone.SelectedItem is DeviceCandidate))
                {
                    MessageBox.Show(I18n.T("请先配对并选择一台手机设备。", "Please pair and select a phone first."), "NearVeil");
                    return;
                }
                _chosenDevice = (DeviceCandidate)_cmbPhone.SelectedItem;
                RenderStep(1);
            }
            else if (_step == 1)
            {
                RenderStep(2);
            }
            else
            {
                string pin = _txtPin.Text.Trim();
                if (pin.Length > 0 && pin.Length < 4)
                {
                    MessageBox.Show(I18n.T("PIN 至少需要 4 位字符。", "PIN must be at least 4 characters."), "NearVeil");
                    return;
                }

                AppConfig c = _controller.Config;
                c.Mode = (_chosenDevice.Kind == "BLEAdv") ? "BLE" : "Hybrid";
                c.TargetAddress = _chosenDevice.Address;
                c.TargetAddressText = _chosenDevice.AddressText;
                c.TargetName = _chosenDevice.Name;
                c.TargetBleAddress = _chosenBleAddr;

                int pIdx = _cmbPreset != null ? _cmbPreset.SelectedIndex : 0;
                if (pIdx == 1) _controller.ApplyPreset("Room");
                else if (pIdx == 2) _controller.ApplyPreset("Far");
                else
                {
                    _controller.ApplyPreset("Desk");
                    if (_calibratedPeakRssi < 0)
                    {
                        c.UnlockRssi = Math.Min(-45, _calibratedPeakRssi - 2);
                        c.LockRssi = _calibratedPeakRssi - 10;
                    }
                }

                c.AutoLockOnLeave = false;
                c.MonitoringEnabled = true;
                c.SetupCompleted = true;
                c.ConfigVersion = 5;

                if (pin.Length >= 4)
                {
                    c.PinSalt = SecurityHelper.CreateSalt();
                    c.PinHash = SecurityHelper.HashPin(pin, c.PinSalt);
                }

                if (_chkDisableDynLock.Checked) { try { BluetoothHelper.SetDynamicLockEnabled(false); } catch { } }
                try { BluetoothHelper.SetAutoStartEnabled(_chkAutoStart.Checked, _controller.ExePath); } catch { }

                _controller.ResetProbeState();
                _controller.SaveConfig();
                _controller.Log(string.Format(I18n.T("✓ 向导配置完成 · {0} · {1} (解锁≥{2}/锁屏<{3} dBm)",
                    "✓ Setup complete · {0} · {1} (unlock>={2}/lock<{3} dBm)"),
                    c.TargetName, I18n.PresetDisplay(c.DistancePreset), c.UnlockRssi, c.LockRssi));
                Close();
                _controller.ShowMainWindow();
            }
        }
    }

    public class CalibrationForm : Form
    {
        private readonly GuardController _controller;
        private readonly Action _onCompleted;
        private readonly List<RssiSample> _nearSamples = new List<RssiSample>();
        private readonly List<RssiSample> _awaySamples = new List<RssiSample>();
        private readonly object _sampleLock = new object();

        private Label _lblStepBadge;
        private Label _lblTitle;
        private Label _lblGuide;
        private Label _lblDurCap;
        private ComboBox _cmbDuration;
        private Button _btnAction;
        private Button _btnSkipAway;
        private Button _btnClose;
        private ProgressBar _progress;
        private Label _lblLive;
        private System.Windows.Forms.Timer _timer;

        private int _phase = 1; // 1 = Near (Desk), 2 = Away (Leave boundary)
        private DateTime _startedAt;
        private DateTime _lastPacketAt;
        private double _nearMaxGapSec = 0;
        private int _durationSec = 20;
        private bool _running = false;

        public CalibrationForm(GuardController controller, Action onCompleted)
        {
            _controller = controller;
            _onCompleted = onCompleted;
            Text = I18n.T("NearVeil · 双点校准解锁与快锁距离", "NearVeil · Dual-Point Distance Calibration");
            Icon = UiTheme.GetEmbeddedExeIcon();
            Size = new Size(510, 466);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.BgPage;
            Font = UiTheme.FontUi(9.5f, FontStyle.Regular);

            BuildUi();
            RenderPhase(1);
            FormClosing += OnCalibClosing;
        }

        private void BuildUi()
        {
            _lblStepBadge = new Label();
            _lblStepBadge.Font = UiTheme.FontUi(8.5f, FontStyle.Bold);
            _lblStepBadge.ForeColor = UiTheme.AccentBlue;
            _lblStepBadge.Location = new Point(22, 14);
            _lblStepBadge.Size = new Size(450, 18);
            Controls.Add(_lblStepBadge);

            _lblTitle = new Label();
            _lblTitle.Font = UiTheme.FontUi(13f, FontStyle.Bold);
            _lblTitle.ForeColor = UiTheme.TextPrimary;
            _lblTitle.Location = new Point(22, 34);
            _lblTitle.Size = new Size(454, 28);
            Controls.Add(_lblTitle);

            System.Windows.Forms.Panel card = UiTheme.CreateCard(20, 70, 454, 212);
            Controls.Add(card);

            _lblGuide = new Label();
            _lblGuide.Location = new Point(16, 14);
            _lblGuide.Size = new Size(422, 144);
            _lblGuide.ForeColor = UiTheme.TextSecondary;
            _lblGuide.Font = UiTheme.FontUi(9.2f, FontStyle.Regular);
            card.Controls.Add(_lblGuide);

            _lblDurCap = new Label();
            _lblDurCap.Text = I18n.T("采样时长：", "Duration:");
            _lblDurCap.Location = new Point(16, 170);
            _lblDurCap.AutoSize = true;
            card.Controls.Add(_lblDurCap);

            _cmbDuration = new ComboBox();
            _cmbDuration.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbDuration.Location = new Point(92, 166);
            _cmbDuration.Size = new Size(236, 26);
            _cmbDuration.Items.Add(I18n.T("20 秒（推荐，兼顾息屏静默）", "20s (Recommended)"));
            _cmbDuration.Items.Add(I18n.T("30 秒（深度防近距误锁）", "30s (Deep Anti-False-Lock)"));
            _cmbDuration.Items.Add(I18n.T("45 秒（超长稳态采样）", "45s (Extended Sampling)"));
            _cmbDuration.SelectedIndex = 0;
            card.Controls.Add(_cmbDuration);

            _progress = new ProgressBar();
            _progress.Location = new Point(20, 296);
            _progress.Size = new Size(454, 18);
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            Controls.Add(_progress);

            _lblLive = new Label();
            _lblLive.Location = new Point(20, 322);
            _lblLive.Size = new Size(454, 40);
            _lblLive.ForeColor = UiTheme.TextSecondary;
            Controls.Add(_lblLive);

            _btnAction = new Button();
            UiTheme.StylePrimaryButton(_btnAction);
            _btnAction.Location = new Point(20, 372);
            _btnAction.Size = new Size(206, 36);
            _btnAction.Click += (s, e) => StartCurrentPhase();
            Controls.Add(_btnAction);

            _btnSkipAway = new Button();
            _btnSkipAway.Text = I18n.T("跳过，仅用单点", "Skip (Single-Point)");
            UiTheme.StyleSecondaryButton(_btnSkipAway);
            _btnSkipAway.Location = new Point(236, 372);
            _btnSkipAway.Size = new Size(134, 36);
            _btnSkipAway.Visible = false;
            _btnSkipAway.Click += (s, e) => FinalizeCalibration(false);
            Controls.Add(_btnSkipAway);

            _btnClose = new Button();
            _btnClose.Text = I18n.T("关闭", "Close");
            UiTheme.StyleSecondaryButton(_btnClose);
            _btnClose.Location = new Point(380, 372);
            _btnClose.Size = new Size(94, 36);
            _btnClose.Click += (s, e) => Close();
            Controls.Add(_btnClose);
        }

        private void RenderPhase(int phase)
        {
            _phase = phase;
            _progress.Value = 0;
            _btnAction.Enabled = true;

            if (phase == 1)
            {
                _lblStepBadge.Text = I18n.T("步骤 1 / 2 · 测量「在位解锁位置」", "STEP 1 OF 2 · MEASURE DESK (UNLOCK) ZONE");
                _lblTitle.Text = I18n.T("第一步：把手机放在平时工位位置", "Step 1: Place Phone at Your Desk");
                _lblGuide.Text = I18n.T(
                    "1. 手机摆放：请将手机放在平时坐工位时希望「保持解锁 / 靠近解锁」的真实位置（如键盘旁或桌边，建议息屏贴近真实状态）。\n\n" +
                    "2. 保持静止：采样期间请勿移动手机，系统会测量桌面信号分布与手机息屏静默间隔。\n\n" +
                    "3. 无需干等：点开始后，你可以自由切换电脑窗口去干别的事情，第一步结束会自动切到第二步。",
                    "1. Placement: Put your phone where you normally keep it at your desk (next to keyboard/monitor; screen-off is fine).\n\n" +
                    "2. Keep phone still: Do not move the phone while NearVeil measures your desk signal and idle BLE sleep gaps.\n\n" +
                    "3. Multitask freely: Feel free to switch windows and keep working while Step 1 runs in the background.");
                _lblDurCap.Visible = true;
                _cmbDuration.Visible = true;
                _cmbDuration.Enabled = true;
                _btnSkipAway.Visible = false;
                _btnAction.Text = I18n.T("开始第 1 步（在位采样）", "Start Step 1 (Desk)");
                _lblLive.ForeColor = UiTheme.TextSecondary;
                _lblLive.Text = I18n.T("放好手机后点击开始；校准期间不会自动锁屏。", "Place phone and click Start; auto-veil pauses during calibration.");
            }
            else
            {
                _lblStepBadge.Text = I18n.T("步骤 2 / 2 · 测量「离开即锁位置」（实现 2~3 秒快锁）", "STEP 2 OF 2 · MEASURE LEAVE (FAST-LOCK) BOUNDARY");
                _lblTitle.Text = I18n.T("第二步：把手机移到希望立即关屏的位置", "Step 2: Move Phone to Your Leave Boundary");
                _lblGuide.Text = I18n.T(
                    "1. 移开手机：请将手机拿到你希望「立刻自动关屏」的边界位置（例如离开桌边 60~100cm，或起身退后一步）。\n\n" +
                    "2. 保持 10 秒：点击下方开始后，在该离开位置保持静止 10 秒（无需切换任何手机设置）。\n\n" +
                    "3. 自动算最优分界线：完成后将用 CUSUM 变点算法实现约 1.5 秒渐暗预告 + 2~3 秒快速全黑锁屏！",
                    "1. Move phone away: Hold or place your phone at the exact distance where you want the screen to veil immediately (e.g., 60-100cm away or one step back).\n\n" +
                    "2. Hold still for 10s: Click Start below and hold steady for 10 seconds.\n\n" +
                    "3. Fast 2-3s lock: NearVeil computes the exact boundary between Desk & Away for ~1.5s pre-dim + ~3s lock!");
                _lblDurCap.Visible = false;
                _cmbDuration.Visible = false;
                _btnSkipAway.Visible = true;
                _btnAction.Text = I18n.T("开始第 2 步（离开采样 10s）", "Start Step 2 (Away 10s)");
                _lblLive.ForeColor = UiTheme.AccentBlue;
                _lblLive.Text = I18n.T("✓ 第 1 步已完成！移开手机到离开边界后，点击「开始第 2 步」。", "✓ Step 1 done! Move phone to your leave boundary and click Start Step 2.");
            }
        }

        private void StartCurrentPhase()
        {
            if (_running) return;
            if (_controller.Config.TargetAddress == 0)
            {
                MessageBox.Show(this, I18n.T("请先通过向导绑定一台手机。", "Please pair a phone first."), "NearVeil");
                return;
            }

            if (_phase == 1)
            {
                int idx = _cmbDuration.SelectedIndex;
                if (idx == 1) _durationSec = 30;
                else if (idx == 2) _durationSec = 45;
                else _durationSec = 20;

                lock (_sampleLock)
                {
                    _nearSamples.Clear();
                    _awaySamples.Clear();
                }
                _nearMaxGapSec = 0;
            }
            else
            {
                _durationSec = 10;
                lock (_sampleLock) { _awaySamples.Clear(); }
            }

            _startedAt = DateTime.Now;
            _lastPacketAt = _startedAt;
            _running = true;
            _controller.IsCalibrating = true;
            _controller.LiveTargetRssiReceived += OnLiveRssi;

            _btnAction.Enabled = false;
            _btnSkipAway.Enabled = false;
            _cmbDuration.Enabled = false;
            _progress.Value = 0;

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 300;
            _timer.Tick += OnCalibTick;
            _timer.Start();
            _controller.Log(string.Format(I18n.T("▶ 开始校准步骤 {0}/2（{1}秒）", "▶ Calibration step {0}/2 started ({1}s)"), _phase, _durationSec));
        }

        private void OnLiveRssi(int rssi)
        {
            DateTime now = DateTime.Now;
            lock (_sampleLock)
            {
                if (_phase == 1)
                {
                    double gap = (now - _lastPacketAt).TotalSeconds;
                    if (gap > _nearMaxGapSec) _nearMaxGapSec = gap;
                    _nearSamples.Add(new RssiSample { Time = now, Rssi = rssi });
                }
                else
                {
                    _awaySamples.Add(new RssiSample { Time = now, Rssi = rssi });
                }
                _lastPacketAt = now;
            }
        }

        private void OnCalibTick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            double elapsed = (now - _startedAt).TotalSeconds;
            int pct = Math.Min(100, Math.Max(0, (int)Math.Round(elapsed * 100.0 / _durationSec)));
            _progress.Value = pct;

            int count, minR = 0, maxR = 0, avgR = 0;
            lock (_sampleLock)
            {
                var list = _phase == 1 ? _nearSamples : _awaySamples;
                count = list.Count;
                if (count > 0)
                {
                    minR = list.Min(s => s.Rssi);
                    maxR = list.Max(s => s.Rssi);
                    avgR = (int)Math.Round(list.Average(s => s.Rssi));
                }
            }

            int remain = Math.Max(0, _durationSec - (int)elapsed);
            if (count > 0)
            {
                _lblLive.ForeColor = UiTheme.TextSecondary;
                _lblLive.Text = string.Format(
                    I18n.T("采样中（剩余 {0}s{1}）\n已采 {2} 包 · 均值 {3} dBm（区间 {4} ~ {5} dBm）",
                           "Sampling ({0}s left{1})\n{2} packets · Mean {3} dBm ({4} to {5} dBm)"),
                    remain,
                    _phase == 1 ? I18n.T("，可切窗办公", ", multitask freely") : "",
                    count, avgR, maxR, minR);
            }
            else
            {
                _lblLive.Text = string.Format(
                    I18n.T("采样中（剩余 {0}s）· 等待手机 BLE 广播包...", "Sampling ({0}s left) · Waiting for phone BLE packets..."),
                    remain);
            }

            if (elapsed >= _durationSec)
            {
                StopSamplingOnly();
                if (_phase == 1)
                {
                    int nearCount;
                    lock (_sampleLock) { nearCount = _nearSamples.Count; }
                    if (nearCount == 0)
                    {
                        _controller.IsCalibrating = false;
                        _lblLive.ForeColor = UiTheme.StatusAmber;
                        _lblLive.Text = I18n.T("⚠ 未收到 BLE 广播包，请确认手机蓝牙已开启并重试。", "⚠ No BLE packets received. Check phone Bluetooth and retry.");
                        _btnAction.Enabled = true;
                        _cmbDuration.Enabled = true;
                        return;
                    }
                    RenderPhase(2);
                    _btnSkipAway.Enabled = true;
                    Activate();
                }
                else
                {
                    FinalizeCalibration(true);
                }
            }
        }

        private void FinalizeCalibration(bool useAwaySamples)
        {
            StopInternal();

            List<int> nearVals, awayVals;
            double maxGap;
            lock (_sampleLock)
            {
                nearVals = _nearSamples.Select(s => s.Rssi).OrderByDescending(x => x).ToList();
                awayVals = _awaySamples.Select(s => s.Rssi).OrderByDescending(x => x).ToList();
                maxGap = _nearMaxGapSec;
            }

            if (nearVals.Count == 0)
            {
                _lblLive.ForeColor = UiTheme.StatusAmber;
                _lblLive.Text = I18n.T("⚠ 缺少在位采样数据，请重新开始。", "⚠ Missing desk samples; please restart.");
                RenderPhase(1);
                return;
            }

            int nearMean = (int)Math.Round(nearVals.Average());
            int nearTopCount = Math.Max(1, (int)Math.Ceiling(nearVals.Count * 0.25));
            int nearPeak = (int)Math.Round(nearVals.Take(nearTopCount).Average());
            int nearP10 = nearVals[Math.Min(nearVals.Count - 1, (int)Math.Floor(nearVals.Count * 0.90))];
            int silentTimeout = Math.Max(45, Math.Min(90, (int)Math.Ceiling(maxGap) + 20));

            int unlockRssi, lockRssi, awayMean;
            string sepVerdict;

            if (useAwaySamples && awayVals.Count >= 2)
            {
                awayMean = (int)Math.Round(awayVals.Average());
                int gapDb = nearMean - awayMean;

                if (gapDb >= 6)
                {
                    int rawUnlock = (int)Math.Round(0.70 * nearMean + 0.30 * awayMean);
                    int rawLock = (int)Math.Round(0.38 * nearMean + 0.62 * awayMean);
                    // Physics-safe guardrails: 2.4GHz stationary desk spread is ~10 dB; never set unreachable unlock or fragile lock
                    unlockRssi = Math.Min(-56, Math.Min(nearMean - 5, rawUnlock));
                    lockRssi = Math.Max(-92, Math.Min(-72, Math.Min(nearP10 - 6, Math.Min(unlockRssi - 10, rawLock))));
                }
                else
                {
                    unlockRssi = Math.Min(-58, nearPeak - 6);
                    lockRssi = Math.Max(-92, Math.Min(-72, Math.Min(unlockRssi - 12, nearP10 - 6)));
                }

                if (gapDb >= 10)
                    sepVerdict = string.Format(I18n.T("✓ 两点信号区分度优秀（差值 {0} dB），支持稳定防误锁 + 3~4s 快锁！", "✓ Great separation ({0} dB) — anti-false-lock + 3-4s fast lock ready!"), gapDb);
                else if (gapDb >= 6)
                    sepVerdict = string.Format(I18n.T("✓ 区分度良好（差值 {0} dB），已启用多包防误锁 + CUSUM 快锁。", "✓ Good separation ({0} dB) — multi-burst CUSUM fast lock enabled."), gapDb);
                else
                    sepVerdict = string.Format(I18n.T("⚠ 两点信号较近（仅差 {0} dB），已启用安全抗抖阈值；建议离开点再退远 40~60cm 重测。", "⚠ Close overlap ({0} dB). Safe anti-jitter margins applied; try stepping 40-60cm farther for Step 2."), gapDb);
            }
            else
            {
                awayMean = nearMean - 16;
                unlockRssi = Math.Min(-58, nearPeak - 6);
                lockRssi = Math.Max(-92, Math.Min(-72, Math.Min(unlockRssi - 12, nearP10 - 6)));
                sepVerdict = I18n.T("已按单点抗抖安全阈值校准（完成第 2 步离开点采样可进一步提速）。", "Single-point anti-jitter calibrated (complete Step 2 for tuned fast lock).");
            }

            AppConfig c = _controller.Config;
            c.DistancePreset = "Desk";
            c.NearBaselineRssi = nearMean;
            c.AwayBaselineRssi = awayMean;
            c.UnlockRssi = unlockRssi;
            c.LockRssi = lockRssi;
            c.BleSilentTimeoutSeconds = silentTimeout;
            c.FastLockEnabled = true;
            c.PreDimEnabled = true;
            _controller.ResetProbeState();
            _controller.SaveConfig();

            string summary = string.Format(
                I18n.T("校准完成并已生效！\n\n" +
                       "• 在位点均值：{0} dBm（{1} 包）\n" +
                       "• 离开点均值：{2} dBm（{3} 包）\n" +
                       "• 自动解锁阈值：≥ {4} dBm\n" +
                       "• 快速锁屏阈值：< {5} dBm（约 1.5s 渐暗预告 → 2~3s 全黑）\n" +
                       "• 息屏静默容忍：{6} 秒\n\n{7}",
                       "Dual-Point Calibration Applied!\n\n" +
                       "• Desk mean: {0} dBm ({1} pkts)\n" +
                       "• Away mean: {2} dBm ({3} pkts)\n" +
                       "• Auto-unlock: >= {4} dBm\n" +
                       "• Fast-lock: < {5} dBm (~1.5s pre-dim → 2-3s full veil)\n" +
                       "• Idle silence tolerance: {6}s\n\n{7}"),
                nearMean, nearVals.Count, awayMean, awayVals.Count, unlockRssi, lockRssi, silentTimeout, sepVerdict);

            _controller.Log(string.Format(I18n.T("✓ 双点校准完成 · 在位={0} / 离开={1} → 解锁≥{2} / 快锁<{3} dBm",
                "✓ Dual calibrated · desk={0} / away={1} → unlock>={2} / fast-lock<{3} dBm"),
                nearMean, awayMean, unlockRssi, lockRssi));

            _lblLive.ForeColor = UiTheme.StatusGreen;
            _lblLive.Text = I18n.T("✓ 双点校准完成并已自动应用！", "✓ Dual-point calibration saved and applied!");
            if (_onCompleted != null) { try { _onCompleted(); } catch { } }
            MessageBox.Show(this, summary, "NearVeil", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private void StopSamplingOnly()
        {
            if (!_running) return;
            _running = false;
            _controller.LiveTargetRssiReceived -= OnLiveRssi;
            if (_timer != null) { _timer.Stop(); _timer.Dispose(); _timer = null; }
        }

        private void StopInternal()
        {
            StopSamplingOnly();
            _controller.IsCalibrating = false;
        }

        private void OnCalibClosing(object sender, FormClosingEventArgs e)
        {
            StopInternal();
        }
    }

    public class MainForm : Form
    {
        private readonly GuardController _controller;
        private bool _advancedExpanded = false;

        private Label _lblStatusPill;
        private Label _lblPhoneName;
        private Label _lblSignalDetail;
        private Label _lblLastLock;
        private Button _btnLockSmart;
        private Button _btnVeilNow;
        private Button _btnPinQuick;
        private Button _btnCalibrate;
        private Button _btnAdvToggle;
        private ComboBox _cmbVeilTheme;
        private ComboBox _cmbAccentPalette;

        private System.Windows.Forms.Panel _advPanel;
        private ComboBox _cmbPreset;
        private ComboBox _cmbMode;
        private ComboBox _cmbCamAssist;
        private TextBox _txtPingHost;
        private TextBox _txtCustomGreeting;
        private NumericUpDown _numLeaveGrace;
        private NumericUpDown _numSilentTol;
        private NumericUpDown _numProbeInterval;
        private NumericUpDown _numOpacity;
        private NumericUpDown _numLockRssi;
        private NumericUpDown _numUnlockRssi;
        private CheckBox _chkClickToVerify;
        private CheckBox _chkAutoLockOnLeave;
        private CheckBox _chkAntiBumpShield;
        private CheckBox _chkKeepSysAwake;
        private CheckBox _chkKeepDispAwake;
        private CheckBox _chkRemotePass;
        private CheckBox _chkAutoStart;
        private ComboBox _cmbLang;
        private Label _lblDynLock;
        private Button _btnFixDynLock;
        private TextBox _txtLog;
        private System.Windows.Forms.Timer _refreshTimer;

        private const int COMPACT_HEIGHT = 446;
        private const int EXPANDED_HEIGHT = 966;

        public MainForm(GuardController controller)
        {
            _controller = controller;
            Text = I18n.T("NearVeil — 让 AI 持续工作 · 远程控 AI 防窥锁屏", "NearVeil — Keep AI Agents Running & Remote-Control Privately");
            Icon = UiTheme.GetEmbeddedExeIcon();
            Size = new Size(496, COMPACT_HEIGHT);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UiTheme.BgPage;
            Font = UiTheme.FontUi(9.5f, FontStyle.Regular);

            BuildUi();
            LoadConfigToUi();
            UpdateLiveView();

            _refreshTimer = new System.Windows.Forms.Timer();
            _refreshTimer.Interval = 1000;
            _refreshTimer.Tick += (s, e) => UpdateLiveView();
            _refreshTimer.Start();

            FormClosed += (s, e) =>
            {
                if (_refreshTimer != null) { _refreshTimer.Stop(); _refreshTimer.Dispose(); _refreshTimer = null; }
            };
        }

        private void BuildUi()
        {
            Label lblBrand = new Label();
            lblBrand.Text = "NearVeil";
            lblBrand.Font = UiTheme.FontUi(15f, FontStyle.Bold);
            lblBrand.ForeColor = UiTheme.TextPrimary;
            lblBrand.Location = new Point(22, 14);
            lblBrand.AutoSize = true;
            Controls.Add(lblBrand);

            Label lblTagline = new Label();
            lblTagline.Text = I18n.T("离座秒锁不断 AI · 下班远程控 AI 防窥幕", "Keep AI Agents Alive · Remote-Control AI Privately");
            lblTagline.Font = UiTheme.FontUi(8.4f, FontStyle.Regular);
            lblTagline.ForeColor = UiTheme.TextMuted;
            lblTagline.Location = new Point(23, 43);
            lblTagline.AutoSize = true;
            Controls.Add(lblTagline);

            _lblStatusPill = new Label();
            _lblStatusPill.Font = UiTheme.FontUi(9f, FontStyle.Bold);
            _lblStatusPill.TextAlign = ContentAlignment.MiddleRight;
            _lblStatusPill.Location = new Point(200, 20);
            _lblStatusPill.Size = new Size(258, 22);
            Controls.Add(_lblStatusPill);

            // Primary Calm Card
            System.Windows.Forms.Panel card = UiTheme.CreateCard(20, 68, 440, 274);
            Controls.Add(card);

            Label lblCapPhone = new Label();
            lblCapPhone.Text = I18n.T("监测手机", "MONITORED PHONE");
            lblCapPhone.Font = UiTheme.FontUi(8f, FontStyle.Bold);
            lblCapPhone.ForeColor = UiTheme.TextMuted;
            lblCapPhone.Location = new Point(18, 14);
            lblCapPhone.AutoSize = true;
            card.Controls.Add(lblCapPhone);

            _lblPhoneName = new Label();
            _lblPhoneName.Font = UiTheme.FontUi(12.5f, FontStyle.Bold);
            _lblPhoneName.ForeColor = UiTheme.TextPrimary;
            _lblPhoneName.Location = new Point(18, 34);
            _lblPhoneName.Size = new Size(280, 26);
            card.Controls.Add(_lblPhoneName);

            _lblSignalDetail = new Label();
            _lblSignalDetail.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblSignalDetail.ForeColor = UiTheme.TextSecondary;
            _lblSignalDetail.Location = new Point(18, 62);
            _lblSignalDetail.Size = new Size(286, 22);
            card.Controls.Add(_lblSignalDetail);

            _lblLastLock = new Label();
            _lblLastLock.Font = UiTheme.FontUi(8.5f, FontStyle.Regular);
            _lblLastLock.ForeColor = UiTheme.TextMuted;
            _lblLastLock.Location = new Point(18, 86);
            _lblLastLock.Size = new Size(404, 20);
            card.Controls.Add(_lblLastLock);

            Button btnWizard = new Button();
            btnWizard.Text = I18n.T("更换 / 向导", "Setup Wizard");
            UiTheme.StyleSecondaryButton(btnWizard);
            btnWizard.Location = new Point(304, 16);
            btnWizard.Size = new Size(118, 30);
            btnWizard.Click += (s, e) => _controller.ShowSetupWizard();
            card.Controls.Add(btnWizard);

            _btnCalibrate = new Button();
            _btnCalibrate.Text = I18n.T("校准解锁距离", "Calibrate Distance");
            UiTheme.StyleSecondaryButton(_btnCalibrate);
            _btnCalibrate.Location = new Point(304, 52);
            _btnCalibrate.Size = new Size(118, 30);
            _btnCalibrate.Click += (s, e) => _controller.ShowCalibrationDialog(() => LoadConfigToUi());
            card.Controls.Add(_btnCalibrate);

            System.Windows.Forms.Panel sep = new System.Windows.Forms.Panel();
            sep.BackColor = UiTheme.BorderHairline;
            sep.Bounds = new Rectangle(18, 118, 404, 1);
            card.Controls.Add(sep);

            _btnLockSmart = new Button();
            _btnLockSmart.Location = new Point(18, 134);
            _btnLockSmart.Size = new Size(184, 38);
            UiTheme.StylePrimaryButton(_btnLockSmart);
            _btnLockSmart.Click += (s, e) =>
            {
                if (_controller.IsLocked) _controller.RequestInteractiveUnlock();
                else _controller.LockAutoUnlockReady();
                UpdateLiveView();
            };
            card.Controls.Add(_btnLockSmart);

            _btnVeilNow = new Button();
            _btnVeilNow.Text = I18n.T("下班持久锁(UU)", "Remote Lock");
            UiTheme.StyleSecondaryButton(_btnVeilNow);
            _btnVeilNow.Location = new Point(212, 134);
            _btnVeilNow.Size = new Size(122, 38);
            _btnVeilNow.Click += (s, e) =>
            {
                if (_controller.IsLocked) _controller.RequestInteractiveUnlock();
                else _controller.LockPersistentManual(true);
                UpdateLiveView();
            };
            card.Controls.Add(_btnVeilNow);

            _btnPinQuick = new Button();
            _btnPinQuick.Text = I18n.T("解锁 PIN", "PIN");
            UiTheme.StyleSecondaryButton(_btnPinQuick);
            _btnPinQuick.Location = new Point(342, 134);
            _btnPinQuick.Size = new Size(80, 38);
            _btnPinQuick.Click += (s, e) => PromptQuickPin();
            card.Controls.Add(_btnPinQuick);

            Label lblTheme = new Label();
            lblTheme.Text = I18n.T("锁屏特效：", "Theme:");
            lblTheme.Font = UiTheme.FontUi(8.6f, FontStyle.Bold);
            lblTheme.ForeColor = UiTheme.TextSecondary;
            lblTheme.Location = new Point(18, 189);
            lblTheme.AutoSize = true;
            card.Controls.Add(lblTheme);

            _cmbVeilTheme = new ComboBox();
            _cmbVeilTheme.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbVeilTheme.Location = new Point(82, 185);
            _cmbVeilTheme.Size = new Size(146, 25);
            _cmbVeilTheme.Items.Add(I18n.T("极光波纹 (默认)", "Aurora Wave"));
            _cmbVeilTheme.Items.Add(I18n.T("星际声呐雷达", "Radar Pulse"));
            _cmbVeilTheme.Items.Add(I18n.T("赛博霓虹幕布", "Neon Curtain"));
            _cmbVeilTheme.Items.Add(I18n.T("星空跃迁星轨", "Starfield Warp"));
            _cmbVeilTheme.Items.Add(I18n.T("极简呼吸微光", "Minimal Fade"));
            _cmbVeilTheme.SelectedIndexChanged += (s, e) => OnThemeQuickChanged();
            card.Controls.Add(_cmbVeilTheme);

            Label lblPal = new Label();
            lblPal.Text = I18n.T("配色：", "Color:");
            lblPal.Font = UiTheme.FontUi(8.6f, FontStyle.Bold);
            lblPal.ForeColor = UiTheme.TextSecondary;
            lblPal.Location = new Point(240, 189);
            lblPal.AutoSize = true;
            card.Controls.Add(lblPal);

            _cmbAccentPalette = new ComboBox();
            _cmbAccentPalette.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbAccentPalette.Location = new Point(286, 185);
            _cmbAccentPalette.Size = new Size(136, 25);
            _cmbAccentPalette.Items.Add(I18n.T("极光蓝", "Aurora Blue"));
            _cmbAccentPalette.Items.Add(I18n.T("翡翠绿", "Emerald Mint"));
            _cmbAccentPalette.Items.Add(I18n.T("赛博紫", "Cyber Violet"));
            _cmbAccentPalette.Items.Add(I18n.T("日落橙", "Sunset Amber"));
            _cmbAccentPalette.Items.Add(I18n.T("玫瑰粉", "Rose Neon"));
            _cmbAccentPalette.SelectedIndexChanged += (s, e) => OnThemeQuickChanged();
            card.Controls.Add(_cmbAccentPalette);

            Label lblFootHint = new Label();
            lblFootHint.Text = I18n.T("离开按 Win+Alt+L 秒锁不断 AI · 回来轻点画面验证手机或 PIN 解锁", "Win+Alt+L: veil (AI keeps running) · Tap veil to verify phone or PIN");
            lblFootHint.Font = UiTheme.FontUi(8.2f, FontStyle.Regular);
            lblFootHint.ForeColor = UiTheme.TextMuted;
            lblFootHint.Location = new Point(18, 224);
            lblFootHint.AutoSize = true;
            card.Controls.Add(lblFootHint);

            // Progressive Disclosure Toggle
            _btnAdvToggle = new Button();
            _btnAdvToggle.UseMnemonic = false;
            _btnAdvToggle.Text = I18n.T("▸ 高级设置与锁屏日志（寄语、验证模式、阈值、保活）", "▸ Advanced Settings & Logs (Greeting, Verify Mode, Thresholds)");
            _btnAdvToggle.FlatStyle = FlatStyle.Flat;
            _btnAdvToggle.FlatAppearance.BorderSize = 0;
            _btnAdvToggle.BackColor = UiTheme.BgPage;
            _btnAdvToggle.ForeColor = UiTheme.TextSecondary;
            _btnAdvToggle.Font = UiTheme.FontUi(9f, FontStyle.Bold);
            _btnAdvToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnAdvToggle.Cursor = Cursors.Hand;
            _btnAdvToggle.Location = new Point(18, 354);
            _btnAdvToggle.Size = new Size(442, 30);
            _btnAdvToggle.Click += (s, e) => ToggleAdvanced();
            Controls.Add(_btnAdvToggle);

            _advPanel = UiTheme.CreateCard(20, 390, 440, 524);
            _advPanel.Visible = false;
            Controls.Add(_advPanel);
            BuildAdvancedContent(_advPanel);
        }

        private void BuildAdvancedContent(System.Windows.Forms.Panel p)
        {
            int y = 14;

            Label lblPre = new Label();
            lblPre.Text = I18n.T("距离档位：", "Range:");
            lblPre.Location = new Point(14, y + 3);
            lblPre.AutoSize = true;
            p.Controls.Add(lblPre);

            _cmbPreset = new ComboBox();
            _cmbPreset.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPreset.Location = new Point(92, y);
            _cmbPreset.Size = new Size(216, 25);
            _cmbPreset.Items.Add(I18n.PresetDisplay("Desk"));
            _cmbPreset.Items.Add(I18n.PresetDisplay("Room"));
            _cmbPreset.Items.Add(I18n.PresetDisplay("Far"));
            _cmbPreset.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbPreset.SelectedIndex == 0) { _numUnlockRssi.Value = -60; _numLockRssi.Value = -74; }
                else if (_cmbPreset.SelectedIndex == 1) { _numUnlockRssi.Value = -68; _numLockRssi.Value = -82; }
                UpdateAdvFieldStates();
            };
            p.Controls.Add(_cmbPreset);

            _cmbLang = new ComboBox();
            _cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLang.Location = new Point(320, y);
            _cmbLang.Size = new Size(104, 25);
            _cmbLang.Items.Add("Auto");
            _cmbLang.Items.Add("中文");
            _cmbLang.Items.Add("English");
            p.Controls.Add(_cmbLang);

            y += 32;

            Label lblMode = new Label();
            lblMode.Text = I18n.T("探测通道：", "Mode:");
            lblMode.Location = new Point(14, y + 3);
            lblMode.AutoSize = true;
            p.Controls.Add(lblMode);

            _cmbMode = new ComboBox();
            _cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbMode.Location = new Point(92, y);
            _cmbMode.Size = new Size(158, 25);
            _cmbMode.Items.Add(I18n.T("智能蓝牙（推荐）", "Smart Bluetooth"));
            _cmbMode.Items.Add(I18n.T("纯 BLE 广播", "BLE Only"));
            _cmbMode.Items.Add(I18n.T("局域网 Ping", "LAN Ping"));
            _cmbMode.SelectedIndexChanged += (s, e) => UpdateAdvFieldStates();
            p.Controls.Add(_cmbMode);

            _txtPingHost = new TextBox();
            _txtPingHost.Location = new Point(260, y);
            _txtPingHost.Size = new Size(164, 24);
            p.Controls.Add(_txtPingHost);

            y += 32;

            Label lblCam = new Label();
            lblCam.Text = I18n.T("摄像头融合：", "Camera:");
            lblCam.Location = new Point(14, y + 3);
            lblCam.AutoSize = true;
            p.Controls.Add(lblCam);

            _cmbCamAssist = new ComboBox();
            _cmbCamAssist.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbCamAssist.Location = new Point(92, y);
            _cmbCamAssist.Size = new Size(332, 25);
            _cmbCamAssist.Items.Add(I18n.T("关闭（仅蓝牙 + 键鼠）", "Off (BLE + Input only)"));
            _cmbCamAssist.Items.Add(I18n.T("按需本地人脸验证（推荐 · 平时不亮灯）", "On-Demand Local Face Check (LED off at desk)"));
            _cmbCamAssist.Items.Add(I18n.T("低频常驻本地检测（每 2.5s · 离开最快）", "Continuous Local Check (2.5s · Fastest lock)"));
            p.Controls.Add(_cmbCamAssist);

            y += 32;

            AddCompactNum(p, I18n.T("离开缓冲(s):", "Leave(s):"), 14, y, 5, 180, out _numLeaveGrace);
            AddCompactNum(p, I18n.T("不透明度%:", "Opacity%:"), 226, y, 60, 100, out _numOpacity);

            y += 32;

            AddCompactNum(p, I18n.T("锁屏 < dBm:", "Lock dBm:"), 14, y, -100, -40, out _numLockRssi);
            AddCompactNum(p, I18n.T("解锁 ≥ dBm:", "Unlock dBm:"), 226, y, -95, -30, out _numUnlockRssi);

            y += 32;

            AddCompactNum(p, I18n.T("息屏容忍(s):", "Idle Tol(s):"), 14, y, 15, 120, out _numSilentTol);
            AddCompactNum(p, I18n.T("探测间隔(s):", "Probe(s):"), 226, y, 3, 30, out _numProbeInterval);

            y += 30;

            _chkClickToVerify = new CheckBox();
            _chkClickToVerify.Text = I18n.T("点击锁屏后再验证手机或密码（推荐 · 零误解）", "Click veil first to verify phone or PIN (recommended)");
            _chkClickToVerify.Location = new Point(14, y);
            _chkClickToVerify.AutoSize = true;
            p.Controls.Add(_chkClickToVerify);

            y += 24;

            _chkAutoLockOnLeave = new CheckBox();
            _chkAutoLockOnLeave.Text = I18n.T("启用自动离开锁屏（可选，2.4GHz 蓝牙易抖动）", "Enable auto-lock on leave (optional, BLE may jitter)");
            _chkAutoLockOnLeave.Location = new Point(14, y);
            _chkAutoLockOnLeave.AutoSize = true;
            p.Controls.Add(_chkAutoLockOnLeave);

            y += 24;

            _chkAntiBumpShield = new CheckBox();
            _chkAntiBumpShield.Text = I18n.T("物理防误触护盾（拦旁人键鼠误碰，放行 AI 注入输入）", "Physical Anti-Bump Shield (block bystander input, pass AI injected)");
            _chkAntiBumpShield.Location = new Point(14, y);
            _chkAntiBumpShield.AutoSize = true;
            p.Controls.Add(_chkAntiBumpShield);

            y += 26;

            Label lblGreet = new Label();
            lblGreet.Text = I18n.T("锁屏寄语：", "Greeting:");
            lblGreet.Location = new Point(14, y + 3);
            lblGreet.AutoSize = true;
            p.Controls.Add(lblGreet);

            _txtCustomGreeting = new TextBox();
            _txtCustomGreeting.Location = new Point(92, y);
            _txtCustomGreeting.Size = new Size(332, 24);
            p.Controls.Add(_txtCustomGreeting);

            y += 30;

            _chkKeepSysAwake = new CheckBox();
            _chkKeepSysAwake.Text = I18n.T("防止睡眠", "Keep Awake");
            _chkKeepSysAwake.Location = new Point(14, y);
            _chkKeepSysAwake.AutoSize = true;
            p.Controls.Add(_chkKeepSysAwake);

            _chkKeepDispAwake = new CheckBox();
            _chkKeepDispAwake.Text = I18n.T("保持亮屏", "Keep Display");
            _chkKeepDispAwake.Location = new Point(110, y);
            _chkKeepDispAwake.AutoSize = true;
            p.Controls.Add(_chkKeepDispAwake);

            _chkRemotePass = new CheckBox();
            _chkRemotePass.Text = I18n.T("远程穿透(UU)", "Remote Pass");
            _chkRemotePass.Location = new Point(214, y);
            _chkRemotePass.AutoSize = true;
            p.Controls.Add(_chkRemotePass);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = I18n.T("开机自启", "Auto-Start");
            _chkAutoStart.Location = new Point(332, y);
            _chkAutoStart.AutoSize = true;
            p.Controls.Add(_chkAutoStart);

            y += 28;

            _lblDynLock = new Label();
            _lblDynLock.Location = new Point(14, y + 4);
            _lblDynLock.Size = new Size(300, 20);
            _lblDynLock.Font = UiTheme.FontUi(8.5f, FontStyle.Regular);
            p.Controls.Add(_lblDynLock);

            _btnFixDynLock = new Button();
            _btnFixDynLock.Text = I18n.T("关闭动态锁", "Disable");
            UiTheme.StyleSecondaryButton(_btnFixDynLock);
            _btnFixDynLock.Location = new Point(324, y);
            _btnFixDynLock.Size = new Size(100, 26);
            _btnFixDynLock.Click += (s, e) => { try { BluetoothHelper.SetDynamicLockEnabled(false); CheckDynLock(); } catch { } };
            p.Controls.Add(_btnFixDynLock);

            y += 32;

            Button btnSaveAdv = new Button();
            btnSaveAdv.Text = I18n.T("保存高级设置", "Save Settings");
            UiTheme.StylePrimaryButton(btnSaveAdv);
            btnSaveAdv.Location = new Point(14, y);
            btnSaveAdv.Size = new Size(156, 30);
            btnSaveAdv.Click += (s, e) => SaveAdvancedFromUi();
            p.Controls.Add(btnSaveAdv);

            Button btnOpenDir = new Button();
            btnOpenDir.Text = I18n.T("打开日志目录", "Open Folder");
            UiTheme.StyleSecondaryButton(btnOpenDir);
            btnOpenDir.Location = new Point(180, y);
            btnOpenDir.Size = new Size(116, 30);
            btnOpenDir.Click += (s, e) => { try { Process.Start("explorer.exe", _controller.BaseDir); } catch { } };
            p.Controls.Add(btnOpenDir);

            y += 38;

            _txtLog = new TextBox();
            _txtLog.Multiline = true;
            _txtLog.ReadOnly = true;
            _txtLog.ScrollBars = ScrollBars.Vertical;
            _txtLog.BackColor = Color.FromArgb(18, 24, 38);
            _txtLog.ForeColor = Color.FromArgb(203, 213, 225);
            _txtLog.Font = new Font("Consolas", 8.5f);
            _txtLog.Location = new Point(14, y);
            _txtLog.Size = new Size(412, 98);
            p.Controls.Add(_txtLog);
        }

        private void AddCompactNum(System.Windows.Forms.Panel parent, string label, int x, int y, int min, int max, out NumericUpDown num)
        {
            Label lbl = new Label();
            lbl.Text = label;
            lbl.Location = new Point(x, y + 3);
            lbl.AutoSize = true;
            parent.Controls.Add(lbl);

            num = new NumericUpDown();
            num.Minimum = min;
            num.Maximum = max;
            num.Location = new Point(x + 98, y);
            num.Size = new Size(76, 24);
            parent.Controls.Add(num);
        }

        private void ToggleAdvanced()
        {
            _advancedExpanded = !_advancedExpanded;
            _advPanel.Visible = _advancedExpanded;
            Height = _advancedExpanded ? EXPANDED_HEIGHT : COMPACT_HEIGHT;
            _btnAdvToggle.Text = _advancedExpanded
                ? I18n.T("▾ 收起高级设置与日志", "▾ Hide Advanced Settings & Logs")
                : I18n.T("▸ 高级设置与锁屏日志（距离档位、阈值、保活）", "▸ Advanced Settings & Logs (Range, Thresholds, Keep-Awake)");
        }

        private void LoadConfigToUi()
        {
            AppConfig c = _controller.Config;
            if (c.DistancePreset == "Room") _cmbPreset.SelectedIndex = 1;
            else if (c.DistancePreset == "Far") _cmbPreset.SelectedIndex = 2;
            else _cmbPreset.SelectedIndex = 0;

            if (c.Mode == "BLE") _cmbMode.SelectedIndex = 1;
            else if (c.Mode == "WiFiPing") _cmbMode.SelectedIndex = 2;
            else _cmbMode.SelectedIndex = 0;

            if (c.Language == "zh") _cmbLang.SelectedIndex = 1;
            else if (c.Language == "en") _cmbLang.SelectedIndex = 2;
            else _cmbLang.SelectedIndex = 0;

            if (c.CameraAssistMode == "OnDemand") _cmbCamAssist.SelectedIndex = 1;
            else if (c.CameraAssistMode == "Continuous") _cmbCamAssist.SelectedIndex = 2;
            else _cmbCamAssist.SelectedIndex = 0;

            _txtPingHost.Text = c.PingHost ?? "";
            _txtCustomGreeting.Text = c.CustomGreeting ?? "";
            _numLeaveGrace.Value = Clamp(c.LeaveGraceSeconds, 5, 180);
            _numSilentTol.Value = Clamp(c.BleSilentTimeoutSeconds, 15, 120);
            _numProbeInterval.Value = Clamp(c.ProbeIntervalSeconds, 3, 30);
            _numOpacity.Value = Clamp(c.OpacityPercent, 60, 100);
            _numLockRssi.Value = Clamp(c.LockRssi, -100, -40);
            _numUnlockRssi.Value = Clamp(c.UnlockRssi, -95, -30);
            _chkClickToVerify.Checked = c.ClickToVerifyUnlock;
            _chkAutoLockOnLeave.Checked = c.AutoLockOnLeave;
            _chkAntiBumpShield.Checked = c.AntiBumpInputShield;
            _chkKeepSysAwake.Checked = c.KeepSystemAwake;
            _chkKeepDispAwake.Checked = c.KeepDisplayAwake;
            _chkRemotePass.Checked = c.RemoteCapturePassthrough;
            _chkAutoStart.Checked = BluetoothHelper.IsAutoStartEnabled();

            string[] themes = { "AuroraWave", "RadarPulse", "NeonCurtain", "StarfieldWarp", "MinimalFade" };
            int tIdx = Array.IndexOf(themes, LockCurtainForm.NormalizeTheme(c.VeilTheme));
            if (_cmbVeilTheme != null) _cmbVeilTheme.SelectedIndex = tIdx >= 0 ? tIdx : 0;

            string[] palettes = { "AuroraBlue", "EmeraldMint", "CyberViolet", "SunsetAmber", "RoseNeon" };
            int pIdx = Array.IndexOf(palettes, LockCurtainForm.NormalizePalette(c.AccentPalette));
            if (_cmbAccentPalette != null) _cmbAccentPalette.SelectedIndex = pIdx >= 0 ? pIdx : 0;

            UpdateAdvFieldStates();
            CheckDynLock();
        }

        private void OnThemeQuickChanged()
        {
            if (_cmbVeilTheme == null || _cmbAccentPalette == null) return;
            if (_cmbVeilTheme.SelectedIndex < 0 || _cmbAccentPalette.SelectedIndex < 0) return;
            string[] themes = { "AuroraWave", "RadarPulse", "NeonCurtain", "StarfieldWarp", "MinimalFade" };
            string[] palettes = { "AuroraBlue", "EmeraldMint", "CyberViolet", "SunsetAmber", "RoseNeon" };
            string nt = themes[Math.Min(themes.Length - 1, _cmbVeilTheme.SelectedIndex)];
            string np = palettes[Math.Min(palettes.Length - 1, _cmbAccentPalette.SelectedIndex)];
            if (_controller.Config.VeilTheme != nt || _controller.Config.AccentPalette != np)
            {
                _controller.Config.VeilTheme = nt;
                _controller.Config.AccentPalette = np;
                _controller.SaveConfig();
            }
        }

        private void UpdateAdvFieldStates()
        {
            bool isPing = _cmbMode.SelectedIndex == 2;
            bool isFar = _cmbPreset.SelectedIndex == 2;
            _txtPingHost.Enabled = isPing;
            _cmbPreset.Enabled = !isPing;
            _numLockRssi.Enabled = !isPing && !isFar;
            _numUnlockRssi.Enabled = !isPing && !isFar;
        }

        private void CheckDynLock()
        {
            bool on = BluetoothHelper.IsDynamicLockEnabled();
            _lblDynLock.Text = on
                ? I18n.T("⚠ 系统动态锁已开启（建议关闭防冲突）", "⚠ Windows Dynamic Lock is ON")
                : I18n.T("✓ 系统动态锁已关闭（无冲突）", "✓ Windows Dynamic Lock is OFF");
            _lblDynLock.ForeColor = on ? UiTheme.StatusAmber : UiTheme.StatusGreen;
            _btnFixDynLock.Visible = on;
        }

        private void SaveAdvancedFromUi()
        {
            AppConfig c = _controller.Config;
            if (_cmbPreset.SelectedIndex == 1) c.DistancePreset = "Room";
            else if (_cmbPreset.SelectedIndex == 2) c.DistancePreset = "Far";
            else c.DistancePreset = "Desk";

            if (_cmbMode.SelectedIndex == 1) c.Mode = "BLE";
            else if (_cmbMode.SelectedIndex == 2) c.Mode = "WiFiPing";
            else c.Mode = "Hybrid";

            string oldLang = c.Language;
            if (_cmbLang.SelectedIndex == 1) c.Language = "zh";
            else if (_cmbLang.SelectedIndex == 2) c.Language = "en";
            else c.Language = "auto";

            if (_cmbCamAssist.SelectedIndex == 1) c.CameraAssistMode = "OnDemand";
            else if (_cmbCamAssist.SelectedIndex == 2) c.CameraAssistMode = "Continuous";
            else c.CameraAssistMode = "Off";

            c.PingHost = _txtPingHost.Text.Trim();
            c.CustomGreeting = _txtCustomGreeting.Text.Trim();
            c.LeaveGraceSeconds = (int)_numLeaveGrace.Value;
            c.BleSilentTimeoutSeconds = (int)_numSilentTol.Value;
            c.ProbeIntervalSeconds = (int)_numProbeInterval.Value;
            c.OpacityPercent = (int)_numOpacity.Value;
            c.LockRssi = (int)_numLockRssi.Value;
            c.UnlockRssi = (int)_numUnlockRssi.Value;
            if (c.UnlockRssi <= c.LockRssi)
            {
                c.UnlockRssi = Math.Min(-30, c.LockRssi + 6);
                _numUnlockRssi.Value = c.UnlockRssi;
            }
            c.ClickToVerifyUnlock = _chkClickToVerify.Checked;
            c.AutoLockOnLeave = _chkAutoLockOnLeave.Checked;
            c.AntiBumpInputShield = _chkAntiBumpShield.Checked;
            c.KeepSystemAwake = _chkKeepSysAwake.Checked;
            c.KeepDisplayAwake = _chkKeepDispAwake.Checked;
            c.RemoteCapturePassthrough = _chkRemotePass.Checked;

            try { BluetoothHelper.SetAutoStartEnabled(_chkAutoStart.Checked, _controller.ExePath); } catch { }

            _controller.ResetProbeState();
            _controller.SaveConfig();
            _controller.Log(string.Format(I18n.T("✓ 高级设置已保存 · {0} (解锁≥{1} / 锁屏<{2} dBm)",
                "✓ Settings saved · {0} (unlock>={1} / lock<{2} dBm)"),
                I18n.PresetDisplay(c.DistancePreset), c.UnlockRssi, c.LockRssi));

            string msg = oldLang != c.Language
                ? I18n.T("已保存。语言切换将在下次启动后完全生效。", "Saved. Language change applies on next launch.")
                : I18n.T("高级设置已保存并生效。", "Settings saved.");
            MessageBox.Show(msg, "NearVeil", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PromptQuickPin()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = I18n.T("设置应急解锁 PIN", "Emergency Unlock PIN");
                dlg.Icon = UiTheme.GetEmbeddedExeIcon();
                dlg.Size = new Size(340, 175);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);

                Label l = new Label();
                l.Text = I18n.T("输入 4 位以上 PIN（留空点保存可清除）：", "Enter 4+ char PIN (leave blank to clear):");
                l.Location = new Point(16, 16);
                l.AutoSize = true;
                dlg.Controls.Add(l);

                TextBox tb = new TextBox();
                tb.PasswordChar = '●';
                tb.ImeMode = ImeMode.Disable;
                tb.Location = new Point(16, 44);
                tb.Size = new Size(290, 26);
                dlg.Controls.Add(tb);

                Button btnOk = new Button();
                btnOk.Text = I18n.T("保存", "Save");
                UiTheme.StylePrimaryButton(btnOk);
                btnOk.Location = new Point(16, 86);
                btnOk.Size = new Size(100, 32);
                btnOk.Click += (s, e) =>
                {
                    string pin = tb.Text.Trim();
                    if (pin.Length > 0 && pin.Length < 4)
                    {
                        MessageBox.Show(I18n.T("至少输入 4 位字符。", "Use at least 4 characters."), "NearVeil");
                        return;
                    }
                    if (pin.Length == 0) { _controller.Config.PinSalt = ""; _controller.Config.PinHash = ""; }
                    else { _controller.Config.PinSalt = SecurityHelper.CreateSalt(); _controller.Config.PinHash = SecurityHelper.HashPin(pin, _controller.Config.PinSalt); }
                    _controller.SaveConfig();
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                dlg.Controls.Add(btnOk);
                dlg.ShowDialog(this);
                UpdateLiveView();
            }
        }

        private void UpdateLiveView()
        {
            if (IsDisposed) return;

            if (_controller.IsLocked)
            {
                _lblStatusPill.Text = I18n.T("● 已锁屏遮罩", "● Veiled");
                _lblStatusPill.ForeColor = UiTheme.AccentBlue;
            }
            else if (_controller.Config.MonitoringEnabled)
            {
                if (_controller.Config.AutoLockOnLeave)
                {
                    _lblStatusPill.Text = I18n.T("● 守护中（自动锁+解）", "● Guarding (Auto)");
                    _lblStatusPill.ForeColor = UiTheme.StatusGreen;
                }
                else if (_controller.Config.ClickToVerifyUnlock)
                {
                    _lblStatusPill.Text = I18n.T("● 就绪（点击验证手机/PIN）", "● Ready (Tap-to-Verify)");
                    _lblStatusPill.ForeColor = UiTheme.StatusGreen;
                }
                else
                {
                    _lblStatusPill.Text = I18n.T("● 就绪（手动锁+靠近解）", "● Ready (Manual Lock)");
                    _lblStatusPill.ForeColor = UiTheme.StatusGreen;
                }
            }
            else
            {
                _lblStatusPill.Text = I18n.T("○ 已暂停", "○ Paused");
                _lblStatusPill.ForeColor = UiTheme.StatusAmber;
            }

            _lblPhoneName.Text = _controller.GetTargetDisplay();
            _lblSignalDetail.Text = _controller.LastStateMessage;
            _lblLastLock.Text = _controller.GetLastLockSummaryText();

            if (_controller.IsLocked)
            {
                _btnLockSmart.Text = I18n.T("🔓 同屏解锁", "🔓 Unlock Inline");
                _btnLockSmart.BackColor = UiTheme.StatusGreen;
                _btnVeilNow.Text = I18n.T("解除锁屏", "Unlock Now");
            }
            else
            {
                _btnLockSmart.Text = I18n.T("🔒 一键锁屏 (Win+Alt+L)", "🔒 Lock (Win+Alt+L)");
                _btnLockSmart.BackColor = UiTheme.AccentBlue;
                _btnVeilNow.Text = I18n.T("下班持久锁(UU)", "Remote Lock");
            }

            _btnPinQuick.Text = string.IsNullOrEmpty(_controller.Config.PinHash)
                ? I18n.T("设 PIN", "Set PIN")
                : I18n.T("PIN ✓", "PIN ✓");

            if (_advancedExpanded)
            {
                string joined = string.Join(Environment.NewLine, _controller.GetLogsSnapshot().ToArray());
                if (_txtLog.Text != joined)
                {
                    _txtLog.Text = joined;
                    _txtLog.SelectionStart = _txtLog.Text.Length;
                    _txtLog.ScrollToCaret();
                }
            }
        }

        private static decimal Clamp(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }

    static class Program
    {
        private static Mutex _mutex;
        private static EventWaitHandle _showEvent;
        private static bool _shuttingDown = false;

        [STAThread]
        static void Main(string[] args)
        {
            const string mutexName = @"Local\NearVeil_SingleInstance";
            const string eventName = @"Local\NearVeil_ShowMainWindow";

            bool createdNew;
            _mutex = new Mutex(true, mutexName, out createdNew);
            if (!createdNew)
            {
                // Wake up the already-running tray instance so clicking Start Menu / Exe always brings NearVeil to front!
                try
                {
                    EventWaitHandle ev = EventWaitHandle.OpenExisting(eventName);
                    ev.Set();
                    ev.Dispose();
                }
                catch { }
                return;
            }

            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, eventName);

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string cliLang = "";
            bool silent = false;
            bool forceWizard = false;

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i].Equals("--silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                    else if (args[i].Equals("--wizard", StringComparison.OrdinalIgnoreCase)) forceWizard = true;
                    else if (args[i].Equals("--lang", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        cliLang = args[i + 1];
                        i++;
                    }
                }
            }

            string baseDir = Path.GetDirectoryName(Application.ExecutablePath);
            GuardController controller = new GuardController(baseDir, cliLang);

            Thread wakeupListener = new Thread(() =>
            {
                while (!_shuttingDown)
                {
                    try
                    {
                        if (_showEvent.WaitOne(500) && !_shuttingDown)
                        {
                            controller.ShowFromExternalSignal();
                        }
                    }
                    catch { break; }
                }
            });
            wakeupListener.IsBackground = true;
            wakeupListener.Start();

            if (!silent)
            {
                bool needWizard = forceWizard || (!controller.Config.SetupCompleted && controller.Config.TargetAddress == 0 && string.IsNullOrEmpty(controller.Config.PingHost));
                if (needWizard) controller.ShowSetupWizard();
                else controller.ShowMainWindow();
            }

            Application.ApplicationExit += (s, e) =>
            {
                _shuttingDown = true;
                try { _showEvent.Set(); } catch { }
                controller.Dispose();
            };
            Application.Run();
            GC.KeepAlive(_mutex);
            GC.KeepAlive(_showEvent);
        }
    }
}
