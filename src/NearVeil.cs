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

namespace NearVeil
{
    public class AppConfig
    {
        public bool SetupCompleted { get; set; }
        public bool MonitoringEnabled { get; set; }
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
        public string PinSalt { get; set; }
        public string PinHash { get; set; }
        public string LastLockAt { get; set; }
        public string LastUnlockAt { get; set; }
        public int LastLockDurationSec { get; set; }

        public AppConfig()
        {
            SetupCompleted = false;
            MonitoringEnabled = false;
            Language = "auto";
            Mode = "Hybrid";
            DistancePreset = "Desk";
            TargetName = "";
            TargetAddress = 0;
            TargetAddressText = "";
            TargetBleAddress = 0;
            PingHost = "";
            LockRssi = -73;
            UnlockRssi = -63;
            NearBaselineRssi = -50;
            AwayBaselineRssi = -66;
            FastLockEnabled = true;
            PreDimEnabled = true;
            LeaveGraceSeconds = 10;
            BleSilentTimeoutSeconds = 30;
            ArriveConfirmSeconds = 1;
            ProbeIntervalSeconds = 8;
            OpacityPercent = 96;
            KeepSystemAwake = true;
            KeepDisplayAwake = true;
            RemoteCapturePassthrough = true;
            PinSalt = "";
            PinHash = "";
            LastLockAt = "";
            LastUnlockAt = "";
            LastLockDurationSec = 0;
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

        static WinRtHelper()
        {
            Type extType = Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
            MethodInfo[] methods = extType.GetMethods(BindingFlags.Public | BindingFlags.Static);
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (m.Name == "AsTask" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1)
                {
                    if (m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1")
                    {
                        _asTaskGeneric = m;
                        break;
                    }
                }
            }
        }

        public static Task<T> AsTask<T>(object asyncOp)
        {
            MethodInfo closed = _asTaskGeneric.MakeGenericMethod(typeof(T));
            return (Task<T>)closed.Invoke(null, new object[] { asyncOp });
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

    public class LockCurtainForm : Form
    {
        private readonly bool _isPrimary;
        private readonly bool _persistentManual;
        private readonly bool _remoteClickThrough;
        private readonly GuardController _controller;
        private Label _lblTime;
        private Label _lblDate;
        private Label _lblTitle;
        private Label _lblStatus;
        private Label _lblSessionNote;
        private Label _lblHint;
        private TextBox _txtPin;
        private Button _btnUnlock;
        private Label _lblError;
        private System.Windows.Forms.Timer _uiTimer;
        private System.Windows.Forms.Panel _card;

        public LockCurtainForm(Screen screen, bool isPrimary, bool persistentManual, bool remoteClickThrough, GuardController controller)
        {
            _isPrimary = isPrimary;
            _persistentManual = persistentManual;
            _remoteClickThrough = remoteClickThrough;
            _controller = controller;

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(11, 15, 23);
            DoubleBuffered = true;
            KeyPreview = true;
            Opacity = Math.Max(0.6, Math.Min(1.0, controller.Config.OpacityPercent / 100.0));

            if (isPrimary) BuildPrimaryUi();
            else BuildSecondaryUi();

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 1000;
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            Resize += (s, e) => CenterCard();
            Load += (s, e) =>
            {
                CenterCard();
                ApplyCaptureAndClickThroughModes();
                UpdateStatus();
            };
        }

        private void ApplyCaptureAndClickThroughModes()
        {
            try
            {
                if (_controller.Config.RemoteCapturePassthrough || _remoteClickThrough)
                {
                    // Visible on physical monitor, excluded from DXGI/WGC screen capture (UU Remote / ToDesk / AI screenshot tools see real desktop)
                    NativeMethods.SetWindowDisplayAffinity(Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE);
                }
            }
            catch { }

            if (_remoteClickThrough)
            {
                try
                {
                    int exStyle = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
                    NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT);
                }
                catch { }
            }
        }

        private void BuildSecondaryUi()
        {
            Label lbl = new Label();
            lbl.Text = I18n.T("NearVeil · 屏幕已遮罩（后台任务持续运行）", "NearVeil · Screen Veiled (Background Tasks Running)");
            lbl.ForeColor = Color.FromArgb(100, 116, 139);
            lbl.Font = UiTheme.FontUi(13f, FontStyle.Regular);
            lbl.AutoSize = true;
            Controls.Add(lbl);
            _lblTitle = lbl;
        }

        private void BuildPrimaryUi()
        {
            _card = new System.Windows.Forms.Panel();
            _card.Size = new Size(520, 410);
            _card.BackColor = Color.FromArgb(18, 24, 38);
            _card.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Color.FromArgb(42, 56, 80), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, _card.Width - 1, _card.Height - 1);
                }
            };
            Controls.Add(_card);

            _lblTime = new Label();
            _lblTime.Font = new Font("Segoe UI Light", 54f, FontStyle.Regular);
            _lblTime.ForeColor = Color.FromArgb(241, 245, 249);
            _lblTime.TextAlign = ContentAlignment.MiddleCenter;
            _lblTime.Bounds = new Rectangle(20, 22, 480, 88);
            _card.Controls.Add(_lblTime);

            _lblDate = new Label();
            _lblDate.Font = UiTheme.FontUi(11f, FontStyle.Regular);
            _lblDate.ForeColor = Color.FromArgb(148, 163, 184);
            _lblDate.TextAlign = ContentAlignment.MiddleCenter;
            _lblDate.Bounds = new Rectangle(20, 110, 480, 26);
            _card.Controls.Add(_lblDate);

            _lblTitle = new Label();
            _lblTitle.Text = _persistentManual
                ? I18n.T("🔒 NearVeil · 手工持久锁（不自动解锁）", "🔒 NearVeil · Manual Persistent Lock")
                : I18n.T("NearVeil · 等待手机回到工位自动解锁", "NearVeil · Waiting for Phone to Return");
            _lblTitle.Font = UiTheme.FontUi(12.5f, FontStyle.Bold);
            _lblTitle.ForeColor = _persistentManual ? Color.FromArgb(251, 191, 36) : Color.FromArgb(96, 165, 250);
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.Bounds = new Rectangle(20, 154, 480, 30);
            _card.Controls.Add(_lblTitle);

            _lblStatus = new Label();
            _lblStatus.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);
            _lblStatus.ForeColor = Color.FromArgb(203, 213, 225);
            _lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            _lblStatus.Bounds = new Rectangle(28, 188, 464, 40);
            _card.Controls.Add(_lblStatus);

            _lblSessionNote = new Label();
            _lblSessionNote.UseMnemonic = false;
            _lblSessionNote.Text = _remoteClickThrough
                ? I18n.T("● 远程穿透已启用（UU远程可正常查看与操作，旁人只见锁屏）", "● Remote passthrough ON (remote desktop sees real screen; onlookers see veil)")
                : I18n.T("● 桌面会话保持活跃 · 后台任务与界面自动化持续运行", "● Desktop session stays active — background & GUI tasks keep running");
            _lblSessionNote.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);
            _lblSessionNote.ForeColor = Color.FromArgb(74, 222, 128);
            _lblSessionNote.TextAlign = ContentAlignment.MiddleCenter;
            _lblSessionNote.Bounds = new Rectangle(20, 236, 480, 26);
            _card.Controls.Add(_lblSessionNote);

            bool hasPin = !string.IsNullOrEmpty(_controller.Config.PinHash);

            _lblHint = new Label();
            if (_remoteClickThrough)
            {
                _lblHint.Text = I18n.T("解锁方式：按 Ctrl+Alt+Shift+U 或右键系统托盘解除手工锁", "To unlock: press Ctrl+Alt+Shift+U or use NearVeil tray menu");
                _lblHint.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);
                _lblHint.ForeColor = Color.FromArgb(148, 163, 184);
                _lblHint.TextAlign = ContentAlignment.MiddleCenter;
                _lblHint.Bounds = new Rectangle(24, 302, 472, 42);
                _card.Controls.Add(_lblHint);
            }
            else
            {
                _lblHint.Text = hasPin
                    ? I18n.T("输入应急 PIN 手动解锁", "Enter emergency PIN to unlock")
                    : I18n.T("未设置 PIN，可点击下方按钮或按 Ctrl+Alt+Shift+U 解锁", "No PIN set — click below or press Ctrl+Alt+Shift+U");
                _lblHint.Font = UiTheme.FontUi(9f, FontStyle.Regular);
                _lblHint.ForeColor = Color.FromArgb(148, 163, 184);
                _lblHint.TextAlign = ContentAlignment.MiddleCenter;
                _lblHint.Bounds = new Rectangle(28, 282, 464, 24);
                _card.Controls.Add(_lblHint);

                if (hasPin)
                {
                    _txtPin = new TextBox();
                    _txtPin.PasswordChar = '●';
                    _txtPin.Font = new Font("Segoe UI", 13.5f, FontStyle.Regular);
                    _txtPin.BackColor = Color.FromArgb(11, 15, 23);
                    _txtPin.ForeColor = Color.White;
                    _txtPin.BorderStyle = BorderStyle.FixedSingle;
                    _txtPin.TextAlign = HorizontalAlignment.Center;
                    _txtPin.Bounds = new Rectangle(116, 314, 186, 36);
                    _txtPin.KeyDown += (s, e) =>
                    {
                        if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryManualUnlock(); }
                    };
                    _card.Controls.Add(_txtPin);

                    _btnUnlock = new Button();
                    _btnUnlock.Text = I18n.T("解锁", "Unlock");
                    UiTheme.StylePrimaryButton(_btnUnlock);
                    _btnUnlock.Bounds = new Rectangle(312, 314, 94, 36);
                    _btnUnlock.Click += (s, e) => TryManualUnlock();
                    _card.Controls.Add(_btnUnlock);
                }
                else
                {
                    _btnUnlock = new Button();
                    _btnUnlock.Text = I18n.T("手动解锁", "Unlock Manually");
                    UiTheme.StylePrimaryButton(_btnUnlock);
                    _btnUnlock.Bounds = new Rectangle(160, 314, 200, 36);
                    _btnUnlock.Click += (s, e) => TryManualUnlock();
                    _card.Controls.Add(_btnUnlock);
                }
            }

            _lblError = new Label();
            _lblError.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblError.ForeColor = Color.FromArgb(248, 113, 113);
            _lblError.TextAlign = ContentAlignment.MiddleCenter;
            _lblError.Bounds = new Rectangle(28, 360, 464, 26);
            _card.Controls.Add(_lblError);
        }

        private void CenterCard()
        {
            if (_isPrimary && _card != null)
            {
                _card.Location = new Point(
                    Math.Max(0, (ClientSize.Width - _card.Width) / 2),
                    Math.Max(0, (ClientSize.Height - _card.Height) / 2));
            }
            else if (!_isPrimary && _lblTitle != null)
            {
                _lblTitle.Location = new Point(
                    Math.Max(0, (ClientSize.Width - _lblTitle.Width) / 2),
                    Math.Max(0, (ClientSize.Height - _lblTitle.Height) / 2));
            }
        }

        public void FocusPinBox()
        {
            if (_isPrimary && _txtPin != null) { Activate(); _txtPin.Focus(); }
        }

        private void TryManualUnlock()
        {
            if (!string.IsNullOrEmpty(_controller.Config.PinHash))
            {
                string pin = _txtPin != null ? _txtPin.Text : "";
                if (!SecurityHelper.VerifyPin(pin, _controller.Config))
                {
                    if (_lblError != null) _lblError.Text = I18n.T("PIN 不正确，请重试", "Incorrect PIN, try again");
                    if (_txtPin != null) { _txtPin.Clear(); _txtPin.Focus(); }
                    return;
                }
            }
            _controller.Unlock(I18n.T("手动解锁", "Manual unlock"), true);
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            UpdateStatus();
            if (!IsDisposed && Visible)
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
            base.OnFormClosing(e);
        }
    }

    public class HotkeyWindow : NativeWindow, IDisposable
    {
        public event Action<int> HotkeyPressed;
        private const int ID_LOCK = 1001;
        private const int ID_UNLOCK = 1002;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams());
            NativeMethods.RegisterHotKey(Handle, ID_LOCK,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT,
                (uint)Keys.L);
            NativeMethods.RegisterHotKey(Handle, ID_UNLOCK,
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
                NativeMethods.UnregisterHotKey(Handle, ID_LOCK);
                NativeMethods.UnregisterHotKey(Handle, ID_UNLOCK);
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
        private DateTime _lastSilentCheckAt = DateTime.MinValue;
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
        private int _lastRawRssi = 0;
        private readonly object _cusumLock = new object();
        private bool _awayLoggedForCurrentEpisode = false;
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

            _tickTimer = new System.Windows.Forms.Timer();
            _tickTimer.Interval = 250;
            _tickTimer.Tick += OnGuardTick;
            _tickTimer.Start();

            Log(I18n.T("▶ NearVeil 已启动", "▶ NearVeil started"));
            if (Config.MonitoringEnabled)
            {
                Log(string.Format(I18n.T("● 自动守护已就绪 · 手机={0} · 距离档位={1} (解锁≥{2} / 锁屏<{3} dBm)",
                    "● Guard active · phone={0} · range={1} (unlock>={2} / lock<{3} dBm)"),
                    GetTargetDisplay(), I18n.PresetDisplay(Config.DistancePreset), Config.UnlockRssi, Config.LockRssi));
            }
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
                return I18n.T("下班 / 长时间离开专用 · 蓝牙靠近不会误解锁", "Persistent manual lock · Proximity auto-unlock disabled");

            if (!Config.MonitoringEnabled)
                return I18n.T("手动防窥锁定 · 自动监测已暂停", "Manual veil · Auto-guard paused");

            string rssiPart = (EffectiveRssi < 0 && (DateTime.Now - LastBlePacketTime).TotalSeconds <= 15)
                ? string.Format(" · {0} dBm", EffectiveRssi)
                : "";
            if (IsDistanceGatedMode())
            {
                return string.Format(I18n.T("{0}{1}（需 ≥ {2} dBm 自动解锁）", "{0}{1} (unlocks at >= {2} dBm)"),
                    GetTargetDisplay(), rssiPart, Config.UnlockRssi);
            }
            return string.Format(I18n.T("等待 {0} 蓝牙靠近...", "Waiting for {0}..."), GetTargetDisplay());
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
                Config.UnlockRssi = -62;
                Config.LockRssi = -71;
            }
            else if (preset == "Room")
            {
                Config.UnlockRssi = -70;
                Config.LockRssi = -80;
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
                        if (string.IsNullOrEmpty(Config.Language)) Config.Language = "auto";
                        if (string.IsNullOrEmpty(Config.Mode)) Config.Mode = "Hybrid";
                        if (string.IsNullOrEmpty(Config.DistancePreset))
                        {
                            Config.DistancePreset = "Desk";
                            if (Config.UnlockRssi <= -68) Config.UnlockRssi = -62;
                            if (Config.LockRssi <= -78) Config.LockRssi = -71;
                        }
                        if (Config.ArriveConfirmSeconds < 1) Config.ArriveConfirmSeconds = 1;
                        if (Config.BleSilentTimeoutSeconds < 15) Config.BleSilentTimeoutSeconds = 30;
                        // Ensure v1.3 fast-lock defaults on upgraded v1.2 configs
                        if (Config.NearBaselineRssi == 0) Config.NearBaselineRssi = Config.UnlockRssi + 4;
                        if (Config.AwayBaselineRssi == 0) Config.AwayBaselineRssi = Config.LockRssi - 4;
                        return;
                    }
                }
            }
            catch { }
            Config = new AppConfig();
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
            }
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

            ToolStripMenuItem mnuOpen = new ToolStripMenuItem(I18n.T("打开 NearVeil 主界面", "Open NearVeil"));
            mnuOpen.Click += (s, e) => ShowMainWindow();
            menu.Items.Add(mnuOpen);

            ToolStripMenuItem mnuManualLock = new ToolStripMenuItem(I18n.T("🔒 手工持久锁（下班 / UU远程兼容）", "🔒 Manual Persistent Lock (Remote-Ready)"));
            mnuManualLock.Click += (s, e) => LockPersistentManual(true);
            menu.Items.Add(mnuManualLock);

            ToolStripMenuItem mnuUnlock = new ToolStripMenuItem(I18n.T("🔓 解除锁屏 (Ctrl+Alt+Shift+U)", "🔓 Unlock Screen (Ctrl+Alt+Shift+U)"));
            mnuUnlock.Click += (s, e) => RequestInteractiveUnlock();
            menu.Items.Add(mnuUnlock);

            _mnuToggle = new ToolStripMenuItem(I18n.T("暂停自动守护", "Pause Guard"));
            _mnuToggle.Click += (s, e) => ToggleMonitoring();
            menu.Items.Add(_mnuToggle);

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

        public void ToggleMonitoring()
        {
            if (!Config.MonitoringEnabled && Config.Mode != "WiFiPing" && Config.TargetAddress == 0)
            {
                ShowSetupWizard();
                return;
            }
            Config.MonitoringEnabled = !Config.MonitoringEnabled;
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
                _mnuToggle.Text = Config.MonitoringEnabled ? I18n.T("暂停自动守护", "Pause Auto-Guard") : I18n.T("开启自动守护", "Resume Auto-Guard");
            if (_mnuStatus != null)
                _mnuStatus.Text = IsLocked ? I18n.T("状态：🔒 已锁屏", "Status: 🔒 Veiled") : (Config.MonitoringEnabled ? I18n.T("状态：● 守护中", "Status: ● Guarding") : I18n.T("状态：⏸ 已暂停", "Status: ⏸ Paused"));
        }

        private void SetupHotkeys()
        {
            try
            {
                _hotkeyWindow = new HotkeyWindow();
                _hotkeyWindow.HotkeyPressed += (id) =>
                {
                    if (id == 1001) LockPersistentManual(true);
                    else if (id == 1002 && IsLocked) RequestInteractiveUnlock();
                };
            }
            catch { }
        }

        private void StartBleWatcher()
        {
            try
            {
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
                int peak;
                lock (_rssiSamples)
                {
                    _rssiSamples.Add(new RssiSample { Time = now, Rssi = rssi });
                    // Shorter 2.5s window eliminates the old 6s sticky peak lag when walking away!
                    DateTime cut = now.AddSeconds(-2.5);
                    _rssiSamples.RemoveAll(s => s.Time < cut);
                    var top = _rssiSamples.OrderByDescending(s => s.Rssi).Take(2).ToList();
                    peak = (int)Math.Round(top.Average(s => s.Rssi));
                }
                EffectiveRssi = peak;
                _lastRawRssi = rssi;
                LastBlePacketTime = now;
                LastSeenTime = now;
                _consecutiveMisses = 0;
                _firstMissAt = DateTime.MinValue;
                _silentCheckConfirmedGone = false;

                // CUSUM sequential change-point update (fast 2-3s departure without single-spike false locks)
                lock (_cusumLock)
                {
                    if (rssi < Config.LockRssi)
                    {
                        if (_cusumWeakCount == 0) _cusumStartedAt = now;
                        _cusumWeakCount++;
                        double delta = Math.Min(12.0, (Config.LockRssi - rssi) + 3.0);
                        _cusumScore += delta;
                    }
                    else if (rssi >= Config.UnlockRssi)
                    {
                        _cusumScore = 0;
                        _cusumWeakCount = 0;
                        _cusumStartedAt = DateTime.MinValue;
                    }
                    else
                    {
                        // Hysteresis dead-zone between LockRssi and UnlockRssi: decay gently
                        _cusumScore = Math.Max(0, _cusumScore - 3.5);
                        if (_cusumScore < 1.0)
                        {
                            _cusumWeakCount = 0;
                            _cusumStartedAt = DateTime.MinValue;
                        }
                    }
                }

                if (LiveTargetRssiReceived != null)
                {
                    try { LiveTargetRssiReceived(rssi); } catch { }
                }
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
            int silentLimit = Math.Max(20, Config.BleSilentTimeoutSeconds);
            bool hasFreshBle = LastBlePacketTime != DateTime.MinValue && sinceBle <= 14;
            int rssi = EffectiveRssi;
            double userIdleSec = NativeMethods.GetUserIdleSeconds();

            bool isNear = hasFreshBle && rssi < 0 && rssi >= Config.UnlockRssi;
            bool isWeakSignal = hasFreshBle && rssi < 0 && rssi < Config.LockRssi;
            bool isSilent = !hasFreshBle;

            if (!IsLocked)
            {
                _arriveStartedAt = DateTime.MinValue;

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

                // Trigger 1 (CUSUM Fast-Lock + 1.5s Pre-Dimming Veil): 2~3s lock when phone moves past calibrated boundary!
                if (Config.FastLockEnabled && now >= _manualUnlockCooldownUntil && (cCount >= 2 || _preDimShownAt != DateTime.MinValue))
                {
                    // If Pre-Dim is showing and user actively moves mouse/key AFTER Pre-Dim appeared, cancel smoothly
                    if (_preDimShownAt != DateTime.MinValue && (now - _preDimShownAt).TotalSeconds >= 0.4 && userIdleSec < 0.35)
                    {
                        ResetCusum();
                        ClosePreDims();
                        _manualUnlockCooldownUntil = now.AddSeconds(6);
                        LastStateMessage = I18n.T("已取消预告锁屏（检测到键鼠操作）", "Pre-veil cancelled (user active)");
                        return;
                    }

                    // If strong signal recovered, cancel Pre-Dim immediately
                    if (isNear)
                    {
                        ResetCusum();
                        ClosePreDims();
                        _awayStartedAt = DateTime.MinValue;
                        _awayLoggedForCurrentEpisode = false;
                        LastStateMessage = string.Format(I18n.T("手机在工位 · {0} dBm · {1}s 前", "Phone at desk · {0} dBm · {1}s ago"), rssi, (int)sinceBle);
                        return;
                    }

                    double cElapsed = cStart == DateTime.MinValue ? 0 : (now - cStart).TotalSeconds;
                    bool hitPreDim = (cScore >= 16.0 && cCount >= 2 && cElapsed >= 0.6);
                    bool hitFullLock = (cScore >= 36.0 && cCount >= 4 && cElapsed >= 2.0) ||
                                       (_preDimShownAt != DateTime.MinValue && (now - _preDimShownAt).TotalSeconds >= 2.2);

                    if (hitFullLock)
                    {
                        double totalSec = cStart == DateTime.MinValue ? 2.5 : Math.Max(1.0, (now - cStart).TotalSeconds);
                        int dispRssi = _lastRawRssi < 0 ? _lastRawRssi : rssi;
                        ResetCusum();
                        ClosePreDims();
                        Lock(string.Format(I18n.T("手机移开快锁（{0} dBm < {1} dBm · {2:F1}s）",
                            "Fast lock ({0} dBm < {1} dBm · {2:F1}s)"), dispRssi, Config.LockRssi, totalSec), false);
                        return;
                    }

                    if (hitPreDim)
                    {
                        int dispRssi = _lastRawRssi < 0 ? _lastRawRssi : rssi;
                        string dimMsg = string.Format(I18n.T("⏳ 检测到手机移开（{0} dBm）· 即将锁屏...", "⏳ Phone moving away ({0} dBm) · Veiling..."), dispRssi);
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
                        Lock(string.Format(I18n.T("离开工位（信号 {0} dBm < {1} dBm）", "Moved away ({0} dBm < {1} dBm)"), rssi, Config.LockRssi), false);
                    }
                    return;
                }

                // Trigger 2: BLE went silent (common when Xiaomi/Android phone screen locks right on your desk!)
                if (isSilent)
                {
                    // Run 1 non-blocking GATT liveness check to tell "Bluetooth turned off / walked far" apart from "Xiaomi screen-off BLE sleep"
                    if (!_silentCheckInFlight && (now - _lastSilentCheckAt).TotalSeconds >= 10)
                    {
                        CheckSilentPhoneLivenessAsync();
                    }

                    // Case 2a: Confirmed truly unreachable (e.g. phone BT turned off or >15m away) -> lock promptly!
                    if (_silentCheckConfirmedGone)
                    {
                        if (_awayStartedAt == DateTime.MinValue)
                        {
                            _awayStartedAt = now;
                            if (!_awayLoggedForCurrentEpisode)
                            {
                                _awayLoggedForCurrentEpisode = true;
                                Log(string.Format(I18n.T("⏳ 手机蓝牙不可达，{0}s 后自动锁屏...", "⏳ Phone unreachable, veiling in {0}s..."), Config.LeaveGraceSeconds));
                            }
                        }
                        double awaySec = (now - _awayStartedAt).TotalSeconds;
                        int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)awaySec);
                        LastStateMessage = string.Format(I18n.T("手机蓝牙离线，{0}s 后锁屏", "Phone offline, veil in {0}s"), remain);
                        if (awaySec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                        {
                            Lock(I18n.T("手机蓝牙离开/已关闭", "Phone out of Bluetooth range"), false);
                        }
                        return;
                    }

                    // Case 2b: Phone is still reachable over radio (just Xiaomi/Android screen-off BLE sleep burst!)
                    // Never false-lock while user is actively typing/mousing at the desk!
                    if (userIdleSec < 20)
                    {
                        _awayStartedAt = DateTime.MinValue;
                        _awayLoggedForCurrentEpisode = false;
                        LastStateMessage = I18n.T("手机息屏省电静默中 · 键鼠活跃保持解锁", "Phone BLE idle · Keyboard/mouse active");
                        return;
                    }

                    // User is also idle: tolerate silent bursts up to BleSilentTimeoutSeconds before locking
                    if (sinceBle < silentLimit)
                    {
                        _awayStartedAt = DateTime.MinValue;
                        LastStateMessage = string.Format(I18n.T("手机息屏静默 ({0}s / 容忍 {1}s)", "Phone BLE quiet ({0}s / {1}s tolerance)"), (int)sinceBle, silentLimit);
                        return;
                    }

                    if (_awayStartedAt == DateTime.MinValue)
                    {
                        _awayStartedAt = now;
                        if (!_awayLoggedForCurrentEpisode)
                        {
                            _awayLoggedForCurrentEpisode = true;
                            Log(string.Format(I18n.T("⏳ 持续 {0}s 无蓝牙信号且键鼠空闲，即将自动锁屏...", "⏳ No BLE signal for {0}s and PC idle, veiling soon..."), (int)sinceBle));
                        }
                    }
                    double silentAway = (now - _awayStartedAt).TotalSeconds;
                    int remS = Math.Max(0, 6 - (int)silentAway);
                    LastStateMessage = string.Format(I18n.T("无信号且键鼠空闲，{0}s 后锁屏", "No BLE & idle, veil in {0}s"), remS);
                    if (silentAway >= 6 && now >= _manualUnlockCooldownUntil)
                    {
                        Lock(string.Format(I18n.T("离开工位（静默 {0}s 且键鼠空闲）", "Away (BLE silent {0}s & idle)"), (int)sinceBle), false);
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
                if (isNear)
                {
                    if (_arriveStartedAt == DateTime.MinValue) _arriveStartedAt = now;
                    // Fast unlock (< 0.6s) when returning right to the calibrated desk zone
                    if ((now - _arriveStartedAt).TotalSeconds >= 0.4)
                    {
                        ResetCusum();
                        Unlock(string.Format(I18n.T("手机回到工位（{0} dBm）", "Phone returned to desk ({0} dBm)"), rssi), false);
                    }
                }
                else
                {
                    _arriveStartedAt = DateTime.MinValue;
                    string rPart = hasFreshBle ? string.Format(" ({0} dBm)", rssi) : "";
                    LastStateMessage = string.Format(I18n.T("已锁屏 · 等待手机靠近 ≥ {0} dBm{1}", "Veiled · Waiting for >= {0} dBm{1}"), Config.UnlockRssi, rPart);
                }
            }
        }

        private async void CheckSilentPhoneLivenessAsync()
        {
            _silentCheckInFlight = true;
            _lastSilentCheckAt = DateTime.Now;
            try
            {
                var res = await BluetoothHelper.ProbePhoneOverTheAirAsync(
                    Config.TargetAddress, Config.TargetBleAddress, Config.TargetName, 5000);
                _silentCheckConfirmedGone = !res.Reachable;
            }
            catch
            {
                _silentCheckConfirmedGone = true;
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

        public void LockPersistentManual(bool enableRemoteClickThrough)
        {
            if (IsLocked) CloseCurtains();
            IsLocked = true;
            IsManualPersistentLock = true;
            IsRemoteClickThrough = enableRemoteClickThrough;
            AllowCurtainClose = false;
            _lockedAt = DateTime.Now;
            _arriveStartedAt = DateTime.MinValue;

            Config.LastLockAt = _lockedAt.ToString("HH:mm:ss");
            SaveConfig();

            Log(enableRemoteClickThrough
                ? I18n.T("🔒 已开启手工持久锁（不自动解锁 · UU远程穿透兼容）", "🔒 Manual persistent lock ON (no auto-unlock · remote-ready)")
                : I18n.T("🔒 已开启手工持久锁（不自动解锁）", "🔒 Manual persistent lock ON (no auto-unlock)"));
            ShowCurtains();
            UpdateTrayUi();
        }

        public void Lock(string reason, bool isManual)
        {
            if (IsLocked) return;
            IsLocked = true;
            IsManualPersistentLock = false;
            IsRemoteClickThrough = false;
            AllowCurtainClose = false;
            _lockedAt = DateTime.Now;
            _arriveStartedAt = DateTime.MinValue;
            if (isManual) _manualLockHoldUntil = DateTime.Now.AddSeconds(10);

            Config.LastLockAt = _lockedAt.ToString("HH:mm:ss");
            SaveConfig();

            Log(string.Format(I18n.T("🔒 已锁屏 · {0}", "🔒 Veiled · {0}"), reason));
            ShowCurtains();
            UpdateTrayUi();
        }

        public void RequestInteractiveUnlock()
        {
            if (!IsLocked) return;
            if (string.IsNullOrEmpty(Config.PinHash))
            {
                Unlock(I18n.T("手动解锁", "Manual unlock"), true);
                return;
            }
            if (!IsRemoteClickThrough)
            {
                foreach (var c in _curtains) c.FocusPinBox();
                return;
            }

            // Click-through persistent lock: show a topmost clickable PIN dialog
            using (Form dlg = new Form())
            {
                dlg.Text = I18n.T("解除手工持久锁", "Unlock NearVeil");
                dlg.Icon = UiTheme.GetEmbeddedExeIcon();
                dlg.Size = new Size(340, 175);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterScreen;
                dlg.TopMost = true;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);

                Label l = new Label();
                l.Text = I18n.T("请输入本地解锁 PIN：", "Enter emergency PIN to unlock:");
                l.Location = new Point(16, 16);
                l.AutoSize = true;
                dlg.Controls.Add(l);

                TextBox tb = new TextBox();
                tb.PasswordChar = '●';
                tb.Location = new Point(16, 44);
                tb.Size = new Size(290, 26);
                dlg.Controls.Add(tb);

                Button btnOk = new Button();
                btnOk.Text = I18n.T("解锁", "Unlock");
                UiTheme.StylePrimaryButton(btnOk);
                btnOk.Location = new Point(16, 84);
                btnOk.Size = new Size(100, 32);
                Action tryPin = () =>
                {
                    if (!SecurityHelper.VerifyPin(tb.Text, Config))
                    {
                        MessageBox.Show(dlg, I18n.T("PIN 不正确", "Incorrect PIN"), "NearVeil", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        tb.Clear(); tb.Focus();
                        return;
                    }
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };
                btnOk.Click += (s, e) => tryPin();
                tb.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; tryPin(); } };
                dlg.Controls.Add(btnOk);

                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    Unlock(I18n.T("PIN 手动解锁", "PIN manual unlock"), true);
                }
            }
        }

        public void Unlock(string reason, bool isManual)
        {
            if (!IsLocked) return;
            IsLocked = false;
            IsManualPersistentLock = false;
            IsRemoteClickThrough = false;
            AllowCurtainClose = true;
            _awayStartedAt = DateTime.MinValue;
            _arriveStartedAt = DateTime.MinValue;
            _awayLoggedForCurrentEpisode = false;
            _manualLockHoldUntil = DateTime.MinValue;
            if (isManual) _manualUnlockCooldownUntil = DateTime.Now.AddSeconds(25);

            int durSec = _lockedAt == DateTime.MinValue ? 0 : Math.Max(0, (int)(DateTime.Now - _lockedAt).TotalSeconds);
            Config.LastUnlockAt = DateTime.Now.ToString("HH:mm:ss");
            Config.LastLockDurationSec = durSec;
            SaveConfig();

            Log(string.Format(I18n.T("🔓 已解锁 · {0}（本次共锁屏 {1}）", "🔓 Unveiled · {0} (veiled for {1})"),
                reason, I18n.FormatDuration(durSec)));
            CloseCurtains();
            UpdateTrayUi();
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

        private void ShowCurtains()
        {
            ClosePreDims();
            CloseCurtains();
            AllowCurtainClose = false;
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                bool isPrimary = screens[i].Primary || (i == 0 && !screens.Any(s => s.Primary));
                LockCurtainForm form = new LockCurtainForm(screens[i], isPrimary, IsManualPersistentLock, IsRemoteClickThrough, this);
                _curtains.Add(form);
                form.Show();
            }
        }

        private void CloseCurtains()
        {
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
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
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
            Text = I18n.T("NearVeil · 初次配置向导", "NearVeil · Setup Wizard");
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
                _lblSub.Text = I18n.T("离开工位自动遮屏，回来自动解锁，不中断后台工作。", "Auto-veils when away, unlocks on return without pausing tasks.");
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
                btnPreview.Click += (s, e) => _controller.Lock(I18n.T("预览测试", "Preview"), true);
                _body.Controls.Add(btnPreview);

                RunWizardCalibrationAsync();
            }
            else
            {
                _lblStepBadge.Text = I18n.T("步骤 3 / 3", "STEP 3 OF 3");
                _lblHeading.Text = I18n.T("应急解锁与启动项", "Fallback PIN & Startup");
                _lblSub.Text = I18n.T("手机没电时可用 PIN 解锁，也可留空跳过。", "Optional PIN if your phone runs out of battery.");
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

                c.MonitoringEnabled = true;
                c.SetupCompleted = true;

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
            int silentTimeout = Math.Max(30, Math.Min(65, (int)Math.Ceiling(maxGap) + 12));

            int unlockRssi, lockRssi, awayMean;
            string sepVerdict;

            if (useAwaySamples && awayVals.Count >= 2)
            {
                awayMean = (int)Math.Round(awayVals.Average());
                int gapDb = nearMean - awayMean;

                if (gapDb >= 4)
                {
                    lockRssi = Math.Min(nearMean - 4, (int)Math.Round(0.42 * nearMean + 0.58 * awayMean));
                    unlockRssi = Math.Max(lockRssi + 4, (int)Math.Round(0.76 * nearMean + 0.24 * awayMean));
                }
                else
                {
                    // Overlap too small: fall back to safe hysteresis below nearMean and warn honestly
                    unlockRssi = Math.Min(-45, nearPeak - 4);
                    lockRssi = Math.Max(-92, Math.Min(unlockRssi - 7, nearP10 - 5));
                }

                if (gapDb >= 8)
                    sepVerdict = string.Format(I18n.T("✓ 两点信号区分度优秀（差值 {0} dB），支持约 1.5s 渐暗 + 2~3s 快锁！", "✓ Great separation ({0} dB) — ~1.5s pre-dim + 2-3s fast lock ready!"), gapDb);
                else if (gapDb >= 5)
                    sepVerdict = string.Format(I18n.T("✓ 区分度良好（差值 {0} dB），已启用 CUSUM 快锁。", "✓ Good separation ({0} dB) — CUSUM fast lock enabled."), gapDb);
                else
                    sepVerdict = string.Format(I18n.T("⚠ 两点信号较近（仅差 {0} dB），建议把离开点再退远 30~50cm 重测以获得更稳快锁。", "⚠ Close overlap ({0} dB). Try stepping 30-50cm farther for Step 2."), gapDb);
            }
            else
            {
                awayMean = nearMean - 14;
                unlockRssi = Math.Min(-45, nearPeak - 4);
                lockRssi = Math.Max(-92, Math.Min(unlockRssi - 8, nearP10 - 6));
                sepVerdict = I18n.T("已按单点稳态校准（提示：完成第 2 步离开点采样可大幅加快锁屏）。", "Single-point calibrated (complete Step 2 for faster 2-3s locking).");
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
        private Button _btnToggleGuard;
        private Button _btnVeilNow;
        private Button _btnPinQuick;
        private Button _btnCalibrate;
        private Button _btnAdvToggle;

        private System.Windows.Forms.Panel _advPanel;
        private ComboBox _cmbPreset;
        private ComboBox _cmbMode;
        private TextBox _txtPingHost;
        private NumericUpDown _numLeaveGrace;
        private NumericUpDown _numSilentTol;
        private NumericUpDown _numProbeInterval;
        private NumericUpDown _numOpacity;
        private NumericUpDown _numLockRssi;
        private NumericUpDown _numUnlockRssi;
        private CheckBox _chkKeepSysAwake;
        private CheckBox _chkKeepDispAwake;
        private CheckBox _chkRemotePass;
        private CheckBox _chkAutoStart;
        private ComboBox _cmbLang;
        private Label _lblDynLock;
        private Button _btnFixDynLock;
        private TextBox _txtLog;
        private System.Windows.Forms.Timer _refreshTimer;

        private const int COMPACT_HEIGHT = 396;
        private const int EXPANDED_HEIGHT = 780;

        public MainForm(GuardController controller)
        {
            _controller = controller;
            Text = "NearVeil";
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
            lblBrand.Location = new Point(22, 16);
            lblBrand.AutoSize = true;
            Controls.Add(lblBrand);

            _lblStatusPill = new Label();
            _lblStatusPill.Font = UiTheme.FontUi(9f, FontStyle.Bold);
            _lblStatusPill.TextAlign = ContentAlignment.MiddleRight;
            _lblStatusPill.Location = new Point(200, 22);
            _lblStatusPill.Size = new Size(258, 22);
            Controls.Add(_lblStatusPill);

            // Primary Calm Card
            System.Windows.Forms.Panel card = UiTheme.CreateCard(20, 56, 440, 238);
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

            _btnToggleGuard = new Button();
            _btnToggleGuard.Location = new Point(18, 134);
            _btnToggleGuard.Size = new Size(184, 38);
            UiTheme.StylePrimaryButton(_btnToggleGuard);
            _btnToggleGuard.Click += (s, e) => { _controller.ToggleMonitoring(); UpdateLiveView(); };
            card.Controls.Add(_btnToggleGuard);

            _btnVeilNow = new Button();
            _btnVeilNow.Text = I18n.T("手工持久锁", "Manual Lock");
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

            Label lblFootHint = new Label();
            lblFootHint.Text = I18n.T("手工持久锁：不自动解锁 · 兼容 UU 远程穿透  |  Ctrl+Alt+Shift+U 解锁", "Manual Lock: No auto-unlock · Remote desktop ready  |  Ctrl+Alt+Shift+U");
            lblFootHint.Font = UiTheme.FontUi(8.3f, FontStyle.Regular);
            lblFootHint.ForeColor = UiTheme.TextMuted;
            lblFootHint.Location = new Point(18, 192);
            lblFootHint.AutoSize = true;
            card.Controls.Add(lblFootHint);

            // Progressive Disclosure Toggle
            _btnAdvToggle = new Button();
            _btnAdvToggle.UseMnemonic = false;
            _btnAdvToggle.Text = I18n.T("▸ 高级设置与锁屏日志（距离档位、阈值、保活）", "▸ Advanced Settings & Logs (Range, Thresholds, Keep-Awake)");
            _btnAdvToggle.FlatStyle = FlatStyle.Flat;
            _btnAdvToggle.FlatAppearance.BorderSize = 0;
            _btnAdvToggle.BackColor = UiTheme.BgPage;
            _btnAdvToggle.ForeColor = UiTheme.TextSecondary;
            _btnAdvToggle.Font = UiTheme.FontUi(9f, FontStyle.Bold);
            _btnAdvToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnAdvToggle.Cursor = Cursors.Hand;
            _btnAdvToggle.Location = new Point(18, 306);
            _btnAdvToggle.Size = new Size(442, 30);
            _btnAdvToggle.Click += (s, e) => ToggleAdvanced();
            Controls.Add(_btnAdvToggle);

            _advPanel = UiTheme.CreateCard(20, 342, 440, 386);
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
                if (_cmbPreset.SelectedIndex == 0) { _numUnlockRssi.Value = -62; _numLockRssi.Value = -71; }
                else if (_cmbPreset.SelectedIndex == 1) { _numUnlockRssi.Value = -70; _numLockRssi.Value = -80; }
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

            AddCompactNum(p, I18n.T("离开缓冲(s):", "Leave(s):"), 14, y, 5, 180, out _numLeaveGrace);
            AddCompactNum(p, I18n.T("不透明度%:", "Opacity%:"), 226, y, 60, 100, out _numOpacity);

            y += 32;

            AddCompactNum(p, I18n.T("锁屏 < dBm:", "Lock dBm:"), 14, y, -100, -40, out _numLockRssi);
            AddCompactNum(p, I18n.T("解锁 ≥ dBm:", "Unlock dBm:"), 226, y, -95, -30, out _numUnlockRssi);

            y += 32;

            AddCompactNum(p, I18n.T("息屏容忍(s):", "Idle Tol(s):"), 14, y, 15, 120, out _numSilentTol);
            AddCompactNum(p, I18n.T("探测间隔(s):", "Probe(s):"), 226, y, 3, 30, out _numProbeInterval);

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

            _txtPingHost.Text = c.PingHost ?? "";
            _numLeaveGrace.Value = Clamp(c.LeaveGraceSeconds, 5, 180);
            _numSilentTol.Value = Clamp(c.BleSilentTimeoutSeconds, 15, 120);
            _numProbeInterval.Value = Clamp(c.ProbeIntervalSeconds, 3, 30);
            _numOpacity.Value = Clamp(c.OpacityPercent, 60, 100);
            _numLockRssi.Value = Clamp(c.LockRssi, -100, -40);
            _numUnlockRssi.Value = Clamp(c.UnlockRssi, -95, -30);
            _chkKeepSysAwake.Checked = c.KeepSystemAwake;
            _chkKeepDispAwake.Checked = c.KeepDisplayAwake;
            _chkRemotePass.Checked = c.RemoteCapturePassthrough;
            _chkAutoStart.Checked = BluetoothHelper.IsAutoStartEnabled();
            UpdateAdvFieldStates();
            CheckDynLock();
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

            c.PingHost = _txtPingHost.Text.Trim();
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
                _lblStatusPill.Text = I18n.T("● 自动守护中", "● Guarding");
                _lblStatusPill.ForeColor = UiTheme.StatusGreen;
            }
            else
            {
                _lblStatusPill.Text = I18n.T("○ 已暂停", "○ Paused");
                _lblStatusPill.ForeColor = UiTheme.StatusAmber;
            }

            _lblPhoneName.Text = _controller.GetTargetDisplay();
            _lblSignalDetail.Text = _controller.LastStateMessage;
            _lblLastLock.Text = _controller.GetLastLockSummaryText();

            if (_controller.Config.MonitoringEnabled)
            {
                _btnToggleGuard.Text = I18n.T("自动守护：已开启", "Auto-Guard: ON");
                _btnToggleGuard.BackColor = UiTheme.StatusGreen;
            }
            else
            {
                _btnToggleGuard.Text = I18n.T("开启自动守护", "Enable Auto-Guard");
                _btnToggleGuard.BackColor = UiTheme.AccentBlue;
            }

            _btnVeilNow.Text = _controller.IsLocked
                ? I18n.T("解除手工锁", "Unlock Now")
                : I18n.T("手工持久锁", "Manual Lock");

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
