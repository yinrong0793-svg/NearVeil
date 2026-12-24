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
        public string TargetName { get; set; }
        public ulong TargetAddress { get; set; }
        public string TargetAddressText { get; set; }
        public ulong TargetBleAddress { get; set; }
        public string PingHost { get; set; }
        public int LockRssi { get; set; }
        public int UnlockRssi { get; set; }
        public int LeaveGraceSeconds { get; set; }
        public int ArriveConfirmSeconds { get; set; }
        public int ProbeIntervalSeconds { get; set; }
        public int OpacityPercent { get; set; }
        public bool KeepSystemAwake { get; set; }
        public bool KeepDisplayAwake { get; set; }
        public string PinSalt { get; set; }
        public string PinHash { get; set; }

        public AppConfig()
        {
            SetupCompleted = false;
            MonitoringEnabled = false;
            Language = "auto";
            Mode = "Hybrid";
            TargetName = "";
            TargetAddress = 0;
            TargetAddressText = "";
            TargetBleAddress = 0;
            PingHost = "";
            LockRssi = -78;
            UnlockRssi = -68;
            LeaveGraceSeconds = 12;
            ArriveConfirmSeconds = 2;
            ProbeIntervalSeconds = 8;
            OpacityPercent = 96;
            KeepSystemAwake = true;
            KeepDisplayAwake = true;
            PinSalt = "";
            PinHash = "";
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
    }

    public class DeviceCandidate
    {
        public string Name { get; set; }
        public ulong Address { get; set; }
        public string AddressText { get; set; }
        public string Kind { get; set; } // "PairedBT", "PairedBLE", "BLEAdv"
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

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    }

    static class SecurityHelper
    {
        public static string CreateSalt()
        {
            byte[] buf = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buf);
            }
            return Convert.ToBase64String(buf);
        }

        public static string HashPin(string pin, string salt)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] input = Encoding.UTF8.GetBytes((salt ?? "") + "::" + (pin ?? ""));
                byte[] hash = sha.ComputeHash(input);
                return Convert.ToBase64String(hash);
            }
        }

        public static bool VerifyPin(string pin, AppConfig cfg)
        {
            if (string.IsNullOrEmpty(cfg.PinHash)) return true;
            string computed = HashPin(pin, cfg.PinSalt);
            return FixedTimeEquals(computed, cfg.PinHash);
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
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
                return I18n.T("蓝牙状态异常: ", "BT Error: ") + ex.Message;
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
            {
                bleAddress = await FindMatchingBleAddressAsync(targetName, classicAddress);
            }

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
                                foreach (var svc in gatt.Services)
                                {
                                    try { svc.Dispose(); } catch { }
                                }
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
                        finally
                        {
                            if (ble != null) ble.Dispose();
                        }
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
            {
                return new ProbeResult { Reachable = false, Source = "BT", Detail = "No address", ElapsedMs = 0 };
            }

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
                        bool nowConnected = dev.ConnectionStatus == BluetoothConnectionStatus.Connected;
                        bool ok = nowConnected && (rfcomm != null && rfcomm.Error == BluetoothError.Success);
                        return new ProbeResult
                        {
                            Reachable = ok,
                            Source = "ClassicBT",
                            Detail = ok ? "Connected" : (rfcomm != null ? (rfcomm.Error + "/" + dev.ConnectionStatus) : "Disconnected"),
                            ElapsedMs = csw.ElapsedMilliseconds
                        };
                    }
                    catch (Exception ex)
                    {
                        csw.Stop();
                        return new ProbeResult { Reachable = false, Source = "ClassicBT", Detail = ex.Message, ElapsedMs = csw.ElapsedMilliseconds };
                    }
                    finally
                    {
                        if (dev != null) dev.Dispose();
                    }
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
    }

    public class LockCurtainForm : Form
    {
        private readonly bool _isPrimary;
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

        public LockCurtainForm(Screen screen, bool isPrimary, GuardController controller)
        {
            _isPrimary = isPrimary;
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
                UpdateStatus();
            };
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
            _lblTitle.Text = I18n.T("NearVeil · 等待手机靠近自动解锁", "NearVeil · Waiting for Phone to Return");
            _lblTitle.Font = UiTheme.FontUi(12.5f, FontStyle.Bold);
            _lblTitle.ForeColor = Color.FromArgb(96, 165, 250);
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
            _lblSessionNote.Text = I18n.T(
                "● 桌面会话保持活跃 · 后台任务与界面自动化持续运行",
                "● Desktop session stays active — background & GUI tasks keep running");
            _lblSessionNote.Font = UiTheme.FontUi(9.5f, FontStyle.Regular);
            _lblSessionNote.ForeColor = Color.FromArgb(74, 222, 128);
            _lblSessionNote.TextAlign = ContentAlignment.MiddleCenter;
            _lblSessionNote.Bounds = new Rectangle(24, 236, 472, 26);
            _card.Controls.Add(_lblSessionNote);

            bool hasPin = !string.IsNullOrEmpty(_controller.Config.PinHash);

            _lblHint = new Label();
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
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.SuppressKeyPress = true;
                        TryManualUnlock();
                    }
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
            if (_isPrimary && _txtPin != null)
            {
                Activate();
                _txtPin.Focus();
            }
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
            _controller.Unlock(I18n.T("手动解除", "Manual unlock"));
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
            if (_uiTimer != null)
            {
                _uiTimer.Stop();
                _uiTimer.Dispose();
                _uiTimer = null;
            }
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
            if (m.Msg == NativeMethods.WM_HOTKEY && HotkeyPressed != null)
            {
                HotkeyPressed(m.WParam.ToInt32());
            }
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
        public bool AllowCurtainClose { get; private set; }

        public int LatestRssi { get; private set; }
        public DateTime LastSeenTime { get; private set; }
        public string LastStateMessage { get; private set; }
        public bool LastProbeReachable { get; private set; }
        public DateTime LastProbeTime { get; private set; }
        public string CliLangOverride { get; private set; }

        private readonly object _logLock = new object();
        private readonly List<string> _logs = new List<string>();
        private readonly object _bleLock = new object();
        private readonly Dictionary<ulong, DeviceCandidate> _discoveredBle = new Dictionary<ulong, DeviceCandidate>();
        private readonly Queue<int> _rssiWindow = new Queue<int>();

        private BluetoothLEAdvertisementWatcher _watcher;
        private NotifyIcon _trayIcon;
        private ToolStripMenuItem _mnuToggle;
        private ToolStripMenuItem _mnuStatus;
        private HotkeyWindow _hotkeyWindow;
        private System.Windows.Forms.Timer _tickTimer;
        private List<LockCurtainForm> _curtains = new List<LockCurtainForm>();
        private MainForm _mainForm;
        private SetupWizardForm _wizardForm;
        private SynchronizationContext _uiContext;

        private bool _probeRunning = false;
        private DateTime _nextProbeTime = DateTime.MinValue;
        private DateTime _manualUnlockCooldownUntil = DateTime.MinValue;
        private DateTime _arriveStartedAt = DateTime.MinValue;
        private DateTime _awayStartedAt = DateTime.MinValue;
        private int _consecutiveMisses = 0;
        private DateTime _firstMissAt = DateTime.MinValue;
        private string _lastProbeSource = "";
        private string _lastProbeDetail = "";
        private long _lastProbeMs = 0;
        private bool _disposed = false;

        public GuardController(string baseDir, string cliLangOverride)
        {
            BaseDir = baseDir;
            CliLangOverride = cliLangOverride;
            ConfigPath = Path.Combine(baseDir, "config.json");
            ExePath = Application.ExecutablePath;
            _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            LatestRssi = 0;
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
            _tickTimer.Interval = 1000;
            _tickTimer.Tick += OnGuardTick;
            _tickTimer.Start();

            Log("NearVeil started");
            if (Config.MonitoringEnabled)
            {
                Log(string.Format("Monitoring active · mode={0} · target={1}", Config.Mode, GetTargetDisplay()));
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

        public string GetLockScreenStatusText()
        {
            if (!Config.MonitoringEnabled)
                return I18n.T("手动遮罩模式 · 自动检测已暂停", "Manual veil · Auto detection paused");

            string seenStr = LastSeenTime == DateTime.MinValue
                ? I18n.T("等待信号...", "Waiting for signal...")
                : string.Format(I18n.T("{0} 秒前在线", "Last seen {0}s ago"), Math.Max(0, (int)(DateTime.Now - LastSeenTime).TotalSeconds));
            string rssiStr = LatestRssi < 0 ? (" · " + LatestRssi + " dBm") : "";
            return string.Format("{0} · {1}{2}", GetTargetDisplay(), seenStr, rssiStr);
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
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Log("LoadConfig error: " + ex.Message);
            }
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
            catch (Exception ex)
            {
                Log("SaveConfig error: " + ex.Message);
            }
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
                if (_logs.Count > 150) _logs.RemoveAt(0);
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
                    File.WriteAllLines(logPath, lines.Skip(Math.Max(0, lines.Length - 500)).ToArray(), Encoding.UTF8);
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
                DateTime cutoff = DateTime.Now.AddSeconds(-15);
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
            _nextProbeTime = DateTime.MinValue;
        }

        public Icon CreateAppIcon(Color dotColor)
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                Point[] pts = new Point[]
                {
                    new Point(16, 2), new Point(28, 7), new Point(27, 18),
                    new Point(16, 30), new Point(5, 18), new Point(4, 7)
                };
                using (SolidBrush fill = new SolidBrush(Color.FromArgb(18, 24, 38)))
                using (Pen border = new Pen(dotColor, 2.5f))
                {
                    g.FillPolygon(fill, pts);
                    g.DrawPolygon(border, pts);
                }
                using (SolidBrush dot = new SolidBrush(dotColor))
                {
                    g.FillEllipse(dot, 11, 11, 10, 10);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        private void SetupTray()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _mnuStatus = new ToolStripMenuItem("NearVeil");
            _mnuStatus.Enabled = false;
            menu.Items.Add(_mnuStatus);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuOpen = new ToolStripMenuItem(I18n.T("打开 NearVeil", "Open NearVeil"));
            mnuOpen.Click += (s, e) => ShowMainWindow();
            menu.Items.Add(mnuOpen);

            ToolStripMenuItem mnuLock = new ToolStripMenuItem(I18n.T("立即防窥锁定 (Ctrl+Alt+Shift+L)", "Veil Screen Now (Ctrl+Alt+Shift+L)"));
            mnuLock.Click += (s, e) => Lock(I18n.T("手动触发", "Manual"));
            menu.Items.Add(mnuLock);

            _mnuToggle = new ToolStripMenuItem(I18n.T("暂停守护", "Pause Guard"));
            _mnuToggle.Click += (s, e) => ToggleMonitoring();
            menu.Items.Add(_mnuToggle);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem mnuWizard = new ToolStripMenuItem(I18n.T("运行初次配置向导...", "Run Setup Wizard..."));
            mnuWizard.Click += (s, e) => ShowSetupWizard();
            menu.Items.Add(mnuWizard);

            ToolStripMenuItem mnuExit = new ToolStripMenuItem(I18n.T("退出 NearVeil", "Quit NearVeil"));
            mnuExit.Click += (s, e) =>
            {
                Unlock("Exit");
                Application.Exit();
            };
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
            Log(Config.MonitoringEnabled ? "Auto-guard resumed" : "Auto-guard paused");
        }

        public void UpdateTrayUi()
        {
            if (_trayIcon == null) return;
            Color c;
            string tip;
            if (IsLocked)
            {
                c = Color.FromArgb(59, 130, 246);
                tip = I18n.T("NearVeil · 已遮罩锁定", "NearVeil · Veiled");
            }
            else if (Config.MonitoringEnabled)
            {
                c = Color.FromArgb(34, 197, 94);
                tip = "NearVeil · " + GetTargetDisplay();
            }
            else
            {
                c = Color.FromArgb(245, 158, 11);
                tip = I18n.T("NearVeil · 已暂停", "NearVeil · Paused");
            }

            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _trayIcon.Text = tip;

            Icon old = _trayIcon.Icon;
            _trayIcon.Icon = CreateAppIcon(c);
            if (old != null) old.Dispose();

            if (_mnuToggle != null)
                _mnuToggle.Text = Config.MonitoringEnabled ? I18n.T("暂停自动守护", "Pause Auto-Guard") : I18n.T("开启自动守护", "Resume Auto-Guard");
            if (_mnuStatus != null)
                _mnuStatus.Text = IsLocked ? I18n.T("状态：已遮罩", "Status: Veiled") : (Config.MonitoringEnabled ? I18n.T("状态：守护中", "Status: Guarding") : I18n.T("状态：已暂停", "Status: Paused"));
        }

        private void SetupHotkeys()
        {
            try
            {
                _hotkeyWindow = new HotkeyWindow();
                _hotkeyWindow.HotkeyPressed += (id) =>
                {
                    if (id == 1001) Lock("Hotkey Ctrl+Alt+Shift+L");
                    else if (id == 1002 && IsLocked)
                    {
                        if (string.IsNullOrEmpty(Config.PinHash)) Unlock("Hotkey Ctrl+Alt+Shift+U");
                        else foreach (var c in _curtains) c.FocusPinBox();
                    }
                };
            }
            catch (Exception ex) { Log("RegisterHotKey failed: " + ex.Message); }
        }

        private void StartBleWatcher()
        {
            try
            {
                _watcher = new BluetoothLEAdvertisementWatcher();
                _watcher.ScanningMode = BluetoothLEScanningMode.Passive;
                EventInfo ev = _watcher.GetType().GetEvent("Received");
                Delegate handler = Delegate.CreateDelegate(ev.EventHandlerType, this, "OnBleAdvertisementReceived");
                WindowsRuntimeMarshal.AddEventHandler(
                    d => (EventRegistrationToken)ev.AddMethod.Invoke(_watcher, new object[] { d }),
                    t => ev.RemoveMethod.Invoke(_watcher, new object[] { t }),
                    handler);
                _watcher.Start();
            }
            catch (Exception ex) { Log("BLE watcher failed: " + ex.Message); }
        }

        private void OnBleAdvertisementReceived(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            ulong addr = args.BluetoothAddress;
            short rssi = args.RawSignalStrengthInDBm;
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
            if (matchTarget && (Config.Mode == "BLE" || Config.Mode == "Hybrid"))
            {
                int smoothed;
                lock (_rssiWindow)
                {
                    _rssiWindow.Enqueue(rssi);
                    while (_rssiWindow.Count > 5) _rssiWindow.Dequeue();
                    smoothed = (int)Math.Round(_rssiWindow.Average());
                }
                LastSeenTime = now;
                LatestRssi = smoothed;
                if (Config.Mode == "Hybrid")
                {
                    if (_consecutiveMisses > 0) Log(string.Format("Signal recovered (BLE {0} dBm)", smoothed));
                    _consecutiveMisses = 0;
                    _firstMissAt = DateTime.MinValue;
                    _lastProbeSource = "BLE";
                    _lastProbeDetail = smoothed + " dBm";
                    _lastProbeMs = 0;
                }
            }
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

            if (Config.Mode == "BLE")
            {
                if (Config.TargetAddress == 0) { LastStateMessage = I18n.T("未选择设备", "No device selected"); return; }
                EvaluateBleMode(now);
            }
            else if (Config.Mode == "Hybrid")
            {
                if (Config.TargetAddress == 0) { LastStateMessage = I18n.T("未绑定手机", "No phone paired"); return; }
                // Only invoke active GATT fallback when passive BLE ads have been silent longer than ProbeIntervalSeconds
                int silentThreshold = Math.Max(8, Config.ProbeIntervalSeconds);
                if (!_probeRunning && now >= _nextProbeTime)
                {
                    double silentSec = LastSeenTime == DateTime.MinValue ? 9999 : (now - LastSeenTime).TotalSeconds;
                    if (silentSec >= silentThreshold || IsLocked)
                    {
                        StartOverTheAirProbeAsync();
                    }
                    int effInterval = _consecutiveMisses > 0
                        ? Math.Min(4, Math.Max(3, Config.ProbeIntervalSeconds))
                        : Math.Max(3, Config.ProbeIntervalSeconds);
                    _nextProbeTime = now.AddSeconds(effInterval);
                }
                EvaluatePresenceMode(now, "BT");
            }
            else if (Config.Mode == "WiFiPing")
            {
                if (string.IsNullOrEmpty(Config.PingHost)) { LastStateMessage = I18n.T("未填写手机 IP", "No IP configured"); return; }
                if (!_probeRunning && now >= _nextProbeTime)
                {
                    StartPingProbeAsync(Config.PingHost);
                    _nextProbeTime = now.AddSeconds(Math.Max(3, Config.ProbeIntervalSeconds));
                }
                EvaluatePresenceMode(now, "LAN");
            }
        }

        private void EvaluateBleMode(DateTime now)
        {
            double sinceSeen = LastSeenTime == DateTime.MinValue ? 999999 : (now - LastSeenTime).TotalSeconds;
            bool isNear = (sinceSeen <= Math.Max(8, Config.ProbeIntervalSeconds * 2)) && LatestRssi >= Config.UnlockRssi;
            bool isFar = sinceSeen > Math.Max(8, Config.LeaveGraceSeconds) || (LatestRssi < 0 && LatestRssi < Config.LockRssi);

            if (!IsLocked)
            {
                _arriveStartedAt = DateTime.MinValue;
                if (isFar)
                {
                    if (_awayStartedAt == DateTime.MinValue) _awayStartedAt = now;
                    double awaySec = (now - _awayStartedAt).TotalSeconds;
                    int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)awaySec);
                    LastStateMessage = string.Format(I18n.T("信号弱 ({0} dBm)，{1}s 后锁定", "Weak signal ({0} dBm), veil in {1}s"), LatestRssi, remain);
                    if (awaySec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                        Lock(string.Format("Away (RSSI {0} dBm)", LatestRssi));
                }
                else
                {
                    _awayStartedAt = DateTime.MinValue;
                    LastStateMessage = string.Format(I18n.T("手机在线 · {0} dBm", "Phone nearby · {0} dBm"), LatestRssi);
                }
            }
            else
            {
                _awayStartedAt = DateTime.MinValue;
                if (isNear)
                {
                    if (_arriveStartedAt == DateTime.MinValue) _arriveStartedAt = now;
                    if ((now - _arriveStartedAt).TotalSeconds >= Math.Max(1, Config.ArriveConfirmSeconds))
                        Unlock(string.Format("Phone returned ({0} dBm)", LatestRssi));
                }
                else
                {
                    _arriveStartedAt = DateTime.MinValue;
                    LastStateMessage = I18n.T("已遮罩 · 等待手机靠近", "Veiled · Waiting for phone");
                }
            }
        }

        private void EvaluatePresenceMode(DateTime now, string label)
        {
            double sinceSeen = LastSeenTime == DateTime.MinValue ? 999999 : (now - LastSeenTime).TotalSeconds;

            if (!IsLocked)
            {
                if (_consecutiveMisses > 0 && _firstMissAt != DateTime.MinValue)
                {
                    double missSec = (now - _firstMissAt).TotalSeconds;
                    int remain = Math.Max(0, Config.LeaveGraceSeconds - (int)missSec);
                    LastStateMessage = string.Format(
                        I18n.T("未检测到手机（第 {0} 次），{1}s 后锁定", "Phone out of range (#{0}), veil in {1}s"),
                        _consecutiveMisses, remain);
                    if (_consecutiveMisses >= 2 && missSec >= Config.LeaveGraceSeconds && now >= _manualUnlockCooldownUntil)
                    {
                        Lock(string.Format("Phone away ({0} x{1}, {2}s)", _lastProbeSource, _consecutiveMisses, (int)missSec));
                    }
                }
                else
                {
                    string rssiInfo = LatestRssi < 0 ? (" · " + LatestRssi + " dBm") : "";
                    string seenPart = LastSeenTime == DateTime.MinValue
                        ? I18n.T("连接检查中...", "Checking...")
                        : string.Format(I18n.T("{0}s 前活跃", "Active {0}s ago"), (int)sinceSeen);
                    LastStateMessage = string.Format(I18n.T("手机在附近{0} · {1}", "Phone nearby{0} · {1}"), rssiInfo, seenPart);
                }
            }
            else
            {
                if (_consecutiveMisses == 0 && LastSeenTime != DateTime.MinValue && sinceSeen <= Math.Max(10, Config.ProbeIntervalSeconds + 4))
                {
                    Unlock(string.Format("Phone returned ({0} {1})", _lastProbeSource, _lastProbeDetail));
                }
                else
                {
                    LastStateMessage = I18n.T("已遮罩 · 等待手机靠近", "Veiled · Waiting for phone");
                }
            }
        }

        public async Task<BluetoothHelper.ProbeResult> RunDiagnosticProbeAsync(ulong classicAddr, ulong bleAddr, string name)
        {
            int rssi = GetRecentBleRssi(classicAddr, bleAddr);
            if (rssi < 0)
            {
                var fast = new BluetoothHelper.ProbeResult
                {
                    Reachable = true,
                    Source = "BLE",
                    Detail = rssi + " dBm",
                    ElapsedMs = 0
                };
                Log(string.Format("Test OK [BLE] {0} dBm", rssi));
                return fast;
            }
            var res = await BluetoothHelper.ProbePhoneOverTheAirAsync(classicAddr, bleAddr, name, 6000);
            Log(string.Format("Test [{0}] ok={1} {2}ms ({3})", res.Source, res.Reachable, res.ElapsedMs, res.Detail));
            return res;
        }

        private async void StartOverTheAirProbeAsync()
        {
            _probeRunning = true;
            try
            {
                if (Config.TargetBleAddress == 0 && !string.IsNullOrEmpty(Config.TargetName))
                {
                    ulong foundBle = await BluetoothHelper.FindMatchingBleAddressAsync(Config.TargetName, Config.TargetAddress);
                    if (foundBle != 0)
                    {
                        Config.TargetBleAddress = foundBle;
                        SaveConfig();
                        Log("Linked paired BLE address: " + BluetoothHelper.FormatMac(foundBle));
                    }
                }

                BluetoothHelper.ProbeResult res = await BluetoothHelper.ProbePhoneOverTheAirAsync(
                    Config.TargetAddress, Config.TargetBleAddress, Config.TargetName, 6000);

                DateTime now = DateTime.Now;
                LastProbeTime = now;
                LastProbeReachable = res.Reachable;
                _lastProbeSource = res.Source;
                _lastProbeDetail = res.Detail;
                _lastProbeMs = res.ElapsedMs;

                if (res.Reachable)
                {
                    if (_consecutiveMisses > 0) Log(string.Format("Recovered [{0}] {1} ({2}ms)", res.Source, res.Detail, res.ElapsedMs));
                    _consecutiveMisses = 0;
                    _firstMissAt = DateTime.MinValue;
                    LastSeenTime = now;
                }
                else
                {
                    if (_consecutiveMisses == 0) _firstMissAt = now;
                    _consecutiveMisses++;
                    Log(string.Format("Miss #{0} [{1}] {2} ({3}ms)", _consecutiveMisses, res.Source, res.Detail, res.ElapsedMs));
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
                    try
                    {
                        using (Ping p = new Ping())
                        {
                            PingReply r = p.Send(host, 1800);
                            return r != null && r.Status == IPStatus.Success;
                        }
                    }
                    catch { return false; }
                });
                LastProbeTime = DateTime.Now;
                LastProbeReachable = ok;
                _lastProbeSource = "LAN";
                _lastProbeDetail = ok ? "ICMP OK" : "No reply";
                if (ok)
                {
                    if (_consecutiveMisses > 0) Log("Ping recovered: " + host);
                    _consecutiveMisses = 0;
                    _firstMissAt = DateTime.MinValue;
                    LastSeenTime = DateTime.Now;
                }
                else
                {
                    if (_consecutiveMisses == 0) _firstMissAt = DateTime.Now;
                    _consecutiveMisses++;
                    Log(string.Format("Ping miss #{0}: {1}", _consecutiveMisses, host));
                }
            }
            finally { _probeRunning = false; }
        }

        public void Lock(string reason)
        {
            if (IsLocked) return;
            IsLocked = true;
            AllowCurtainClose = false;
            _arriveStartedAt = DateTime.MinValue;
            Log("Veiled: " + reason);
            ShowCurtains();
            UpdateTrayUi();
        }

        public void Unlock(string reason)
        {
            if (!IsLocked) return;
            IsLocked = false;
            AllowCurtainClose = true;
            _awayStartedAt = DateTime.MinValue;
            _arriveStartedAt = DateTime.MinValue;
            if (reason.IndexOf("Manual", StringComparison.OrdinalIgnoreCase) >= 0 || reason.Contains("手动"))
            {
                _manualUnlockCooldownUntil = DateTime.Now.AddSeconds(30);
            }
            Log("Unveiled: " + reason);
            CloseCurtains();
            UpdateTrayUi();
        }

        private void ShowCurtains()
        {
            CloseCurtains();
            AllowCurtainClose = false;
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
            {
                bool isPrimary = screens[i].Primary || (i == 0 && !screens.Any(s => s.Primary));
                LockCurtainForm form = new LockCurtainForm(screens[i], isPrimary, this);
                _curtains.Add(form);
                form.Show();
            }
        }

        private void CloseCurtains()
        {
            AllowCurtainClose = true;
            foreach (LockCurtainForm f in _curtains)
            {
                try { f.Close(); f.Dispose(); } catch { }
            }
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

        public void Dispose()
        {
            _disposed = true;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            if (_tickTimer != null) { _tickTimer.Stop(); _tickTimer.Dispose(); _tickTimer = null; }
            if (_watcher != null) { try { _watcher.Stop(); } catch { } _watcher = null; }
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

        // Step 1 controls
        private Label _lblBtStatus;
        private ComboBox _cmbPhone;
        private DeviceCandidate _chosenDevice;
        private ulong _chosenBleAddr;

        // Step 2 controls
        private Label _lblTestResult;
        private Button _btnRunTest;

        // Step 3 controls
        private TextBox _txtPin;
        private CheckBox _chkDisableDynLock;
        private CheckBox _chkAutoStart;

        public SetupWizardForm(GuardController controller)
        {
            _controller = controller;
            Text = I18n.T("NearVeil · 初次配置向导", "NearVeil · Setup Wizard");
            Icon = controller.CreateAppIcon(UiTheme.AccentBlue);
            Size = new Size(500, 390);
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
            _lblStepBadge.Size = new Size(440, 20);
            _lblStepBadge.Font = UiTheme.FontUi(8.5f, FontStyle.Bold);
            _lblStepBadge.ForeColor = UiTheme.AccentBlue;
            Controls.Add(_lblStepBadge);

            _lblHeading = new Label();
            _lblHeading.Location = new Point(24, 40);
            _lblHeading.Size = new Size(440, 28);
            _lblHeading.Font = UiTheme.FontUi(13f, FontStyle.Bold);
            _lblHeading.ForeColor = UiTheme.TextPrimary;
            Controls.Add(_lblHeading);

            _lblSub = new Label();
            _lblSub.Location = new Point(24, 70);
            _lblSub.Size = new Size(440, 22);
            _lblSub.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblSub.ForeColor = UiTheme.TextSecondary;
            Controls.Add(_lblSub);

            _body = UiTheme.CreateCard(24, 102, 436, 182);
            Controls.Add(_body);

            _btnBack = new Button();
            _btnBack.Text = I18n.T("上一步", "Back");
            UiTheme.StyleSecondaryButton(_btnBack);
            _btnBack.Location = new Point(24, 302);
            _btnBack.Size = new Size(92, 34);
            _btnBack.Click += (s, e) => { if (_step > 0) RenderStep(_step - 1); };
            Controls.Add(_btnBack);

            _btnNext = new Button();
            UiTheme.StylePrimaryButton(_btnNext);
            _btnNext.Location = new Point(320, 302);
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
                _lblHeading.Text = I18n.T("连接并选择你的手机", "Select Your Phone");
                _lblSub.Text = I18n.T("离开自动遮罩，靠近自动解锁，不影响后台工作。", "Auto-veils when away, unlocks on return without pausing tasks.");
                _btnNext.Text = I18n.T("下一步", "Next");

                _lblBtStatus = new Label();
                _lblBtStatus.Location = new Point(18, 18);
                _lblBtStatus.Size = new Size(240, 22);
                _lblBtStatus.ForeColor = UiTheme.TextSecondary;
                _lblBtStatus.Text = I18n.T("正在检测蓝牙...", "Checking Bluetooth...");
                _body.Controls.Add(_lblBtStatus);

                Button btnPair = new Button();
                btnPair.Text = I18n.T("打开系统蓝牙配对", "Pair in Windows");
                UiTheme.StyleSecondaryButton(btnPair);
                btnPair.Location = new Point(268, 12);
                btnPair.Size = new Size(150, 30);
                btnPair.Click += (s, e) => { try { Process.Start("ms-settings:bluetooth"); } catch { } };
                _body.Controls.Add(btnPair);

                Label lblPick = new Label();
                lblPick.Text = I18n.T("已配对手机：", "Paired Phone:");
                lblPick.Location = new Point(18, 60);
                lblPick.AutoSize = true;
                lblPick.ForeColor = UiTheme.TextPrimary;
                _body.Controls.Add(lblPick);

                _cmbPhone = new ComboBox();
                _cmbPhone.DropDownStyle = ComboBoxStyle.DropDownList;
                _cmbPhone.Location = new Point(18, 86);
                _cmbPhone.Size = new Size(400, 28);
                _body.Controls.Add(_cmbPhone);

                Button btnRefresh = new Button();
                btnRefresh.Text = I18n.T("刷新设备列表", "Refresh List");
                UiTheme.StyleSecondaryButton(btnRefresh);
                btnRefresh.Location = new Point(18, 130);
                btnRefresh.Size = new Size(124, 30);
                btnRefresh.Click += (s, e) => LoadDevicesForWizardAsync();
                _body.Controls.Add(btnRefresh);

                LoadDevicesForWizardAsync();
            }
            else if (step == 1)
            {
                _lblStepBadge.Text = I18n.T("步骤 2 / 3", "STEP 2 OF 3");
                _lblHeading.Text = I18n.T("验证手机信号", "Verify Phone Signal");
                _lblSub.Text = I18n.T("确认电脑可实时感知：", "Checking live reachability for: ") + (_chosenDevice != null ? _chosenDevice.Name : "");
                _btnNext.Text = I18n.T("下一步", "Next");

                _lblTestResult = new Label();
                _lblTestResult.Location = new Point(18, 22);
                _lblTestResult.Size = new Size(400, 52);
                _lblTestResult.Font = UiTheme.FontUi(10f, FontStyle.Bold);
                _lblTestResult.ForeColor = UiTheme.TextSecondary;
                _lblTestResult.Text = I18n.T("正在检测手机信号...", "Testing phone signal...");
                _body.Controls.Add(_lblTestResult);

                _btnRunTest = new Button();
                _btnRunTest.Text = I18n.T("重新测试连接", "Test Again");
                UiTheme.StyleSecondaryButton(_btnRunTest);
                _btnRunTest.Location = new Point(18, 92);
                _btnRunTest.Size = new Size(140, 34);
                _btnRunTest.Click += (s, e) => RunWizardProbeAsync();
                _body.Controls.Add(_btnRunTest);

                Button btnPreview = new Button();
                btnPreview.Text = I18n.T("预览防窥幕", "Preview Veil");
                UiTheme.StyleSecondaryButton(btnPreview);
                btnPreview.Location = new Point(170, 92);
                btnPreview.Size = new Size(130, 34);
                btnPreview.Click += (s, e) => _controller.Lock("Preview");
                _body.Controls.Add(btnPreview);

                RunWizardProbeAsync();
            }
            else
            {
                _lblStepBadge.Text = I18n.T("步骤 3 / 3", "STEP 3 OF 3");
                _lblHeading.Text = I18n.T("应急解锁与启动项", "Fallback PIN & Startup");
                _lblSub.Text = I18n.T("手机没电时可用 PIN 解锁，也可留空跳过。", "Optional PIN if your phone runs out of battery.");
                _btnNext.Text = I18n.T("完成并开启守护", "Start Guarding");

                Label lblPin = new Label();
                lblPin.Text = I18n.T("应急解锁 PIN（可选，至少 4 位）：", "Emergency PIN (optional, 4+ chars):");
                lblPin.Location = new Point(18, 20);
                lblPin.AutoSize = true;
                _body.Controls.Add(lblPin);

                _txtPin = new TextBox();
                _txtPin.PasswordChar = '●';
                _txtPin.Location = new Point(18, 46);
                _txtPin.Size = new Size(200, 26);
                _body.Controls.Add(_txtPin);

                Label lblPinNote = new Label();
                lblPinNote.Text = string.IsNullOrEmpty(_controller.Config.PinHash)
                    ? I18n.T("留空则按 Ctrl+Alt+Shift+U 直接解锁", "Leave blank to unlock via hotkey")
                    : I18n.T("留空则保留现有 PIN", "Leave blank to keep existing PIN");
                lblPinNote.ForeColor = UiTheme.TextMuted;
                lblPinNote.Location = new Point(230, 50);
                lblPinNote.AutoSize = true;
                _body.Controls.Add(lblPinNote);

                _chkAutoStart = new CheckBox();
                _chkAutoStart.Text = I18n.T("开机自动启动到系统托盘", "Start silently in tray on Windows login");
                _chkAutoStart.Checked = true;
                _chkAutoStart.Location = new Point(18, 96);
                _chkAutoStart.AutoSize = true;
                _body.Controls.Add(_chkAutoStart);

                _chkDisableDynLock = new CheckBox();
                _chkDisableDynLock.Text = I18n.T("关闭系统自带“动态锁”（防止真锁屏中断自动化）", "Disable Windows Dynamic Lock (prevents breaking GUI tasks)");
                _chkDisableDynLock.Checked = true;
                _chkDisableDynLock.Location = new Point(18, 128);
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
            foreach (var b in bleAdv)
            {
                if (!all.Any(x => x.Address == b.Address)) all.Add(b);
            }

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

        private async void RunWizardProbeAsync()
        {
            if (_chosenDevice == null) return;
            _btnRunTest.Enabled = false;
            _lblTestResult.ForeColor = UiTheme.TextSecondary;
            _lblTestResult.Text = I18n.T("正在实测蓝牙信号...", "Probing Bluetooth radio...");

            _chosenBleAddr = await BluetoothHelper.FindMatchingBleAddressAsync(_chosenDevice.Name, _chosenDevice.Address);
            var res = await _controller.RunDiagnosticProbeAsync(_chosenDevice.Address, _chosenBleAddr, _chosenDevice.Name);
            if (IsDisposed) return;

            if (res.Reachable)
            {
                _lblTestResult.ForeColor = UiTheme.StatusGreen;
                _lblTestResult.Text = string.Format(
                    I18n.T("✓ 已连通！[{0}] {1}（耗时 {2} ms）", "✓ Connected! [{0}] {1} ({2} ms)"),
                    res.Source, res.Detail, res.ElapsedMs);
            }
            else
            {
                _lblTestResult.ForeColor = UiTheme.StatusAmber;
                _lblTestResult.Text = string.Format(
                    I18n.T("⚠ 暂未响应（{0}）。请确认手机蓝牙已开且靠近电脑，仍可继续。", "⚠ No response ({0}). Make sure phone Bluetooth is on & nearby."),
                    res.Detail);
            }
            _btnRunTest.Enabled = true;
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_step == 0)
            {
                if (!(_cmbPhone.SelectedItem is DeviceCandidate))
                {
                    MessageBox.Show(
                        I18n.T("请先配对并选择一台手机设备。", "Please pair and select a phone first."),
                        "NearVeil", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                c.MonitoringEnabled = true;
                c.SetupCompleted = true;

                if (pin.Length >= 4)
                {
                    c.PinSalt = SecurityHelper.CreateSalt();
                    c.PinHash = SecurityHelper.HashPin(pin, c.PinSalt);
                }

                if (_chkDisableDynLock.Checked)
                {
                    try { BluetoothHelper.SetDynamicLockEnabled(false); } catch { }
                }
                try { BluetoothHelper.SetAutoStartEnabled(_chkAutoStart.Checked, _controller.ExePath); } catch { }

                _controller.ResetProbeState();
                _controller.SaveConfig();
                _controller.Log("Wizard completed · target=" + c.TargetName);
                Close();
                _controller.ShowMainWindow();
            }
        }
    }

    public class MainForm : Form
    {
        private readonly GuardController _controller;
        private bool _advancedExpanded = false;

        // Primary Calm View controls
        private Label _lblStatusPill;
        private Label _lblPhoneName;
        private Label _lblSignalDetail;
        private Button _btnToggleGuard;
        private Button _btnVeilNow;
        private Button _btnPinQuick;
        private Button _btnAdvToggle;

        // Collapsible Advanced Panel controls
        private System.Windows.Forms.Panel _advPanel;
        private ComboBox _cmbMode;
        private TextBox _txtPingHost;
        private NumericUpDown _numLeaveGrace;
        private NumericUpDown _numProbeInterval;
        private NumericUpDown _numOpacity;
        private NumericUpDown _numLockRssi;
        private NumericUpDown _numUnlockRssi;
        private CheckBox _chkKeepSysAwake;
        private CheckBox _chkKeepDispAwake;
        private CheckBox _chkAutoStart;
        private ComboBox _cmbLang;
        private Label _lblDynLock;
        private Button _btnFixDynLock;
        private TextBox _txtLog;
        private System.Windows.Forms.Timer _refreshTimer;

        private const int COMPACT_HEIGHT = 368;
        private const int EXPANDED_HEIGHT = 724;

        public MainForm(GuardController controller)
        {
            _controller = controller;
            Text = "NearVeil";
            Icon = controller.CreateAppIcon(UiTheme.AccentBlue);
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
            _refreshTimer.Interval = 1200;
            _refreshTimer.Tick += (s, e) => UpdateLiveView();
            _refreshTimer.Start();

            FormClosed += (s, e) =>
            {
                if (_refreshTimer != null) { _refreshTimer.Stop(); _refreshTimer.Dispose(); _refreshTimer = null; }
            };
        }

        private void BuildUi()
        {
            // Header: Clean Brand + Semantic Status Pill only (Calm UI)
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

            // Primary Card: 3 essential chunks (Phone, Guard Toggle, Primary Actions)
            System.Windows.Forms.Panel card = UiTheme.CreateCard(20, 56, 440, 212);
            Controls.Add(card);

            Label lblCapPhone = new Label();
            lblCapPhone.Text = I18n.T("监测手机", "MONITORED PHONE");
            lblCapPhone.Font = UiTheme.FontUi(8f, FontStyle.Bold);
            lblCapPhone.ForeColor = UiTheme.TextMuted;
            lblCapPhone.Location = new Point(18, 16);
            lblCapPhone.AutoSize = true;
            card.Controls.Add(lblCapPhone);

            _lblPhoneName = new Label();
            _lblPhoneName.Font = UiTheme.FontUi(12.5f, FontStyle.Bold);
            _lblPhoneName.ForeColor = UiTheme.TextPrimary;
            _lblPhoneName.Location = new Point(18, 36);
            _lblPhoneName.Size = new Size(240, 26);
            card.Controls.Add(_lblPhoneName);

            _lblSignalDetail = new Label();
            _lblSignalDetail.Font = UiTheme.FontUi(9f, FontStyle.Regular);
            _lblSignalDetail.ForeColor = UiTheme.TextSecondary;
            _lblSignalDetail.Location = new Point(18, 64);
            _lblSignalDetail.Size = new Size(280, 22);
            card.Controls.Add(_lblSignalDetail);

            Button btnWizard = new Button();
            btnWizard.Text = I18n.T("更换 / 向导", "Setup Wizard");
            UiTheme.StyleSecondaryButton(btnWizard);
            btnWizard.Location = new Point(316, 20);
            btnWizard.Size = new Size(106, 30);
            btnWizard.Click += (s, e) => _controller.ShowSetupWizard();
            card.Controls.Add(btnWizard);

            Button btnTest = new Button();
            btnTest.Text = I18n.T("测试连通", "Test Signal");
            UiTheme.StyleSecondaryButton(btnTest);
            btnTest.Location = new Point(316, 56);
            btnTest.Size = new Size(106, 30);
            btnTest.Click += async (s, e) =>
            {
                btnTest.Enabled = false;
                btnTest.Text = I18n.T("探测中...", "Testing...");
                try
                {
                    var res = await _controller.RunDiagnosticProbeAsync(
                        _controller.Config.TargetAddress, _controller.Config.TargetBleAddress, _controller.Config.TargetName);
                    MessageBox.Show(string.Format("{0}: {1}\n{2} ms · {3}",
                        res.Source, res.Reachable ? I18n.T("在线可达", "Reachable") : I18n.T("离线不可达", "Unreachable"),
                        res.ElapsedMs, res.Detail),
                        "NearVeil", MessageBoxButtons.OK,
                        res.Reachable ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
                finally
                {
                    btnTest.Enabled = true;
                    btnTest.Text = I18n.T("测试连通", "Test Signal");
                }
            };
            card.Controls.Add(btnTest);

            // Hairline divider
            System.Windows.Forms.Panel sep = new System.Windows.Forms.Panel();
            sep.BackColor = UiTheme.BorderHairline;
            sep.Bounds = new Rectangle(18, 102, 404, 1);
            card.Controls.Add(sep);

            // Primary CTA Row
            _btnToggleGuard = new Button();
            _btnToggleGuard.Location = new Point(18, 118);
            _btnToggleGuard.Size = new Size(196, 38);
            UiTheme.StylePrimaryButton(_btnToggleGuard);
            _btnToggleGuard.Click += (s, e) =>
            {
                _controller.ToggleMonitoring();
                UpdateLiveView();
            };
            card.Controls.Add(_btnToggleGuard);

            _btnVeilNow = new Button();
            _btnVeilNow.Text = I18n.T("立即防窥锁定", "Veil Now");
            UiTheme.StyleSecondaryButton(_btnVeilNow);
            _btnVeilNow.Location = new Point(226, 118);
            _btnVeilNow.Size = new Size(108, 38);
            _btnVeilNow.Click += (s, e) => _controller.Lock("Manual");
            card.Controls.Add(_btnVeilNow);

            _btnPinQuick = new Button();
            _btnPinQuick.Text = I18n.T("解锁 PIN", "PIN");
            UiTheme.StyleSecondaryButton(_btnPinQuick);
            _btnPinQuick.Location = new Point(342, 118);
            _btnPinQuick.Size = new Size(80, 38);
            _btnPinQuick.Click += (s, e) => PromptQuickPin();
            card.Controls.Add(_btnPinQuick);

            Label lblFootHint = new Label();
            lblFootHint.Text = I18n.T("快捷键：Ctrl+Alt+Shift+L 锁定  ·  Ctrl+Alt+Shift+U 解锁", "Hotkeys: Ctrl+Alt+Shift+L veil  ·  Ctrl+Alt+Shift+U unveil");
            lblFootHint.Font = UiTheme.FontUi(8.5f, FontStyle.Regular);
            lblFootHint.ForeColor = UiTheme.TextMuted;
            lblFootHint.Location = new Point(18, 174);
            lblFootHint.AutoSize = true;
            card.Controls.Add(lblFootHint);

            // Progressive Disclosure Toggle
            _btnAdvToggle = new Button();
            _btnAdvToggle.Text = I18n.T("▸ 高级设置（模式、延迟、RSSI、保活、日志）", "▸ Advanced Settings (Mode, Timing, RSSI, Keep-Awake, Logs)");
            _btnAdvToggle.FlatStyle = FlatStyle.Flat;
            _btnAdvToggle.FlatAppearance.BorderSize = 0;
            _btnAdvToggle.BackColor = UiTheme.BgPage;
            _btnAdvToggle.ForeColor = UiTheme.TextSecondary;
            _btnAdvToggle.Font = UiTheme.FontUi(9f, FontStyle.Bold);
            _btnAdvToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnAdvToggle.Cursor = Cursors.Hand;
            _btnAdvToggle.Location = new Point(18, 280);
            _btnAdvToggle.Size = new Size(442, 30);
            _btnAdvToggle.Click += (s, e) => ToggleAdvanced();
            Controls.Add(_btnAdvToggle);

            // Collapsible Advanced Panel (Hidden by default)
            _advPanel = UiTheme.CreateCard(20, 316, 440, 356);
            _advPanel.Visible = false;
            Controls.Add(_advPanel);
            BuildAdvancedContent(_advPanel);
        }

        private void BuildAdvancedContent(System.Windows.Forms.Panel p)
        {
            int y = 14;

            Label lblMode = new Label();
            lblMode.Text = I18n.T("检测模式：", "Mode:");
            lblMode.Location = new Point(14, y + 3);
            lblMode.AutoSize = true;
            p.Controls.Add(lblMode);

            _cmbMode = new ComboBox();
            _cmbMode.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbMode.Location = new Point(92, y);
            _cmbMode.Size = new Size(216, 25);
            _cmbMode.Items.Add(I18n.T("智能蓝牙（推荐）", "Smart Bluetooth (Recommended)"));
            _cmbMode.Items.Add(I18n.T("BLE RSSI 距离阈值", "BLE RSSI Threshold"));
            _cmbMode.Items.Add(I18n.T("局域网 Ping（备用）", "LAN Wi-Fi Ping (Fallback)"));
            _cmbMode.SelectedIndexChanged += (s, e) => UpdateAdvFieldStates();
            p.Controls.Add(_cmbMode);

            _cmbLang = new ComboBox();
            _cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbLang.Location = new Point(320, y);
            _cmbLang.Size = new Size(104, 25);
            _cmbLang.Items.Add("Auto");
            _cmbLang.Items.Add("中文");
            _cmbLang.Items.Add("English");
            p.Controls.Add(_cmbLang);

            y += 34;

            Label lblIp = new Label();
            lblIp.Text = I18n.T("备用 IP：", "LAN IP:");
            lblIp.Location = new Point(14, y + 3);
            lblIp.AutoSize = true;
            p.Controls.Add(lblIp);

            _txtPingHost = new TextBox();
            _txtPingHost.Location = new Point(92, y);
            _txtPingHost.Size = new Size(140, 24);
            p.Controls.Add(_txtPingHost);

            AddCompactNum(p, I18n.T("不透明度%:", "Opacity%:"), 246, y, 60, 100, out _numOpacity);

            y += 34;

            AddCompactNum(p, I18n.T("离开缓冲(s):", "Leave(s):"), 14, y, 6, 180, out _numLeaveGrace);
            AddCompactNum(p, I18n.T("探测间隔(s):", "Probe(s):"), 226, y, 3, 30, out _numProbeInterval);

            y += 34;

            AddCompactNum(p, I18n.T("锁定 dBm:", "Lock dBm:"), 14, y, -100, -40, out _numLockRssi);
            AddCompactNum(p, I18n.T("解锁 dBm:", "Unlock dBm:"), 226, y, -95, -30, out _numUnlockRssi);

            y += 34;

            _chkKeepSysAwake = new CheckBox();
            _chkKeepSysAwake.Text = I18n.T("防止睡眠", "Keep Awake");
            _chkKeepSysAwake.Location = new Point(14, y);
            _chkKeepSysAwake.AutoSize = true;
            p.Controls.Add(_chkKeepSysAwake);

            _chkKeepDispAwake = new CheckBox();
            _chkKeepDispAwake.Text = I18n.T("保持亮屏(GUI)", "Keep Display");
            _chkKeepDispAwake.Location = new Point(136, y);
            _chkKeepDispAwake.AutoSize = true;
            p.Controls.Add(_chkKeepDispAwake);

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = I18n.T("开机自启", "Auto-Start");
            _chkAutoStart.Location = new Point(282, y);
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
            _btnFixDynLock.Click += (s, e) =>
            {
                try { BluetoothHelper.SetDynamicLockEnabled(false); CheckDynLock(); }
                catch { }
            };
            p.Controls.Add(_btnFixDynLock);

            y += 32;

            Button btnSaveAdv = new Button();
            btnSaveAdv.Text = I18n.T("保存高级设置", "Save Advanced Settings");
            UiTheme.StylePrimaryButton(btnSaveAdv);
            btnSaveAdv.Location = new Point(14, y);
            btnSaveAdv.Size = new Size(180, 30);
            btnSaveAdv.Click += (s, e) => SaveAdvancedFromUi();
            p.Controls.Add(btnSaveAdv);

            Button btnOpenDir = new Button();
            btnOpenDir.Text = I18n.T("打开程序目录", "Open Folder");
            UiTheme.StyleSecondaryButton(btnOpenDir);
            btnOpenDir.Location = new Point(204, y);
            btnOpenDir.Size = new Size(110, 30);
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
            _txtLog.Size = new Size(412, 92);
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
                ? I18n.T("▾ 收起高级设置", "▾ Hide Advanced Settings")
                : I18n.T("▸ 高级设置（模式、延迟、RSSI、保活、日志）", "▸ Advanced Settings (Mode, Timing, RSSI, Keep-Awake, Logs)");
        }

        private void LoadConfigToUi()
        {
            AppConfig c = _controller.Config;
            if (c.Mode == "BLE") _cmbMode.SelectedIndex = 1;
            else if (c.Mode == "WiFiPing") _cmbMode.SelectedIndex = 2;
            else _cmbMode.SelectedIndex = 0;

            if (c.Language == "zh") _cmbLang.SelectedIndex = 1;
            else if (c.Language == "en") _cmbLang.SelectedIndex = 2;
            else _cmbLang.SelectedIndex = 0;

            _txtPingHost.Text = c.PingHost ?? "";
            _numLeaveGrace.Value = Clamp(c.LeaveGraceSeconds, 6, 180);
            _numProbeInterval.Value = Clamp(c.ProbeIntervalSeconds, 3, 30);
            _numOpacity.Value = Clamp(c.OpacityPercent, 60, 100);
            _numLockRssi.Value = Clamp(c.LockRssi, -100, -40);
            _numUnlockRssi.Value = Clamp(c.UnlockRssi, -95, -30);
            _chkKeepSysAwake.Checked = c.KeepSystemAwake;
            _chkKeepDispAwake.Checked = c.KeepDisplayAwake;
            _chkAutoStart.Checked = BluetoothHelper.IsAutoStartEnabled();
            UpdateAdvFieldStates();
            CheckDynLock();
        }

        private void UpdateAdvFieldStates()
        {
            int idx = _cmbMode.SelectedIndex;
            _txtPingHost.Enabled = (idx == 2);
            _numLockRssi.Enabled = (idx == 1);
            _numUnlockRssi.Enabled = (idx == 1);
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
            if (_cmbMode.SelectedIndex == 1) c.Mode = "BLE";
            else if (_cmbMode.SelectedIndex == 2) c.Mode = "WiFiPing";
            else c.Mode = "Hybrid";

            string oldLang = c.Language;
            if (_cmbLang.SelectedIndex == 1) c.Language = "zh";
            else if (_cmbLang.SelectedIndex == 2) c.Language = "en";
            else c.Language = "auto";

            c.PingHost = _txtPingHost.Text.Trim();
            c.LeaveGraceSeconds = (int)_numLeaveGrace.Value;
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

            try { BluetoothHelper.SetAutoStartEnabled(_chkAutoStart.Checked, _controller.ExePath); } catch { }

            _controller.ResetProbeState();
            _controller.SaveConfig();
            _controller.Log("Advanced settings saved");

            string msg = oldLang != c.Language
                ? I18n.T("已保存。语言切换将在下次启动后完全生效。", "Saved. Language change applies fully on next launch.")
                : I18n.T("高级设置已保存并生效。", "Advanced settings saved.");
            MessageBox.Show(msg, "NearVeil", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PromptQuickPin()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = I18n.T("设置应急解锁 PIN", "Emergency Unlock PIN");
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
                    if (pin.Length == 0)
                    {
                        _controller.Config.PinSalt = "";
                        _controller.Config.PinHash = "";
                    }
                    else
                    {
                        _controller.Config.PinSalt = SecurityHelper.CreateSalt();
                        _controller.Config.PinHash = SecurityHelper.HashPin(pin, _controller.Config.PinSalt);
                    }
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
                _lblStatusPill.Text = I18n.T("● 已防窥锁定", "● Veiled");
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

        [STAThread]
        static void Main(string[] args)
        {
            bool createdNew;
            _mutex = new Mutex(true, @"Local\NearVeil_SingleInstance", out createdNew);
            if (!createdNew) return;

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

            if (!silent)
            {
                bool needWizard = forceWizard || (!controller.Config.SetupCompleted && controller.Config.TargetAddress == 0 && string.IsNullOrEmpty(controller.Config.PingHost));
                if (needWizard) controller.ShowSetupWizard();
                else controller.ShowMainWindow();
            }

            Application.ApplicationExit += (s, e) => controller.Dispose();
            Application.Run();
            GC.KeepAlive(_mutex);
        }
    }
}
