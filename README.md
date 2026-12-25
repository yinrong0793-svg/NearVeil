<div align="center">

<img src="assets/hero-banner.svg" alt="NearVeil Hero Banner" width="100%" />

<br />

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#quick-start)
[![Binary Size](https://img.shields.io/badge/Size-~155%20KB-22C55E.svg)](#why-nearveil)
[![Dependencies](https://img.shields.io/badge/Dependencies-Zero-6366F1.svg)](#build-from-source)
[![Release](https://img.shields.io/github/v/release/yinrong0793-svg/NearVeil?color=2563EB)](https://github.com/yinrong0793-svg/NearVeil/releases)

**English** | [简体中文](README.zh-CN.md)

</div>

---

## What Is NearVeil?

**NearVeil automatically hides your Windows screen when your phone walks away and unlocks it when you return — without triggering `Win+L` (`LockWorkStation`) or pausing background & GUI automation.**

Standard Windows Dynamic Lock switches to the Secure Desktop (`WinSta0\Winlogon`). The moment it locks, headed browser automation (Playwright/Selenium), vision-based AI coding agents, RPA bots, and screenshot workflows freeze or fail. Worse, Windows Dynamic Lock never unlocks automatically when you sit back down.

NearVeil replaces hard lock screens with a lightweight, multi-monitor **privacy veil** while keeping your interactive desktop session 100% alive.

---

## Why NearVeil?

| Feature | Windows Dynamic Lock | Paid Remote Unlock Apps | **NearVeil** |
| :--- | :---: | :---: | :---: |
| Auto-hide screen when phone leaves | Yes | Usually requires Dynamic Lock | **Yes** |
| Auto-unlock when phone returns | **No** | Paid subscription (~$30/yr) | **Yes (Free)** |
| Keeps headed browser / GUI / AI agents running | **No** (Secure Desktop blocks GUI) | **No** (real OS lock) | **Yes** |
| Works without installing any phone app | Yes | No (mobile app + login plugin) | **Yes (iPhone & Android)** |
| Modifies Windows Credential Provider | No | Yes (system login hook) | **No** |
| Binary size & runtime | Built-in | 50–150 MB + background service | **~155 KB native C# (0 deps)** |

---

## Interface

Clean, distraction-free tray app with a 3-step setup wizard and progressive disclosure (advanced controls stay collapsed until needed). Automatically switches between **English** and **Chinese** based on your Windows language.

<table>
  <tr>
    <td width="50%" align="center">
      <img src="assets/wizard-en.png" alt="3-Step Setup Wizard" /><br />
      <sub><b>First-Run Wizard</b> — Pair, test live signal, set optional PIN</sub>
    </td>
    <td width="50%" align="center">
      <img src="assets/main-en.png" alt="Compact Main UI" /><br />
      <sub><b>Calm Main Panel</b> — Only 3 core controls; advanced settings folded</sub>
    </td>
  </tr>
  <tr>
    <td colspan="2" align="center">
      <img src="assets/curtain-en.png" alt="Multi-Monitor Privacy Veil" width="76%" /><br />
      <sub><b>Privacy Veil Overlay</b> — Covers all monitors without breaking active desktop automation</sub>
    </td>
  </tr>
</table>

---

## Quick Start

### Option A: Download Prebuilt Binary (Fastest)
1. Download `NearVeil.exe` from the [Latest Release](https://github.com/yinrong0793-svg/NearVeil/releases/latest) (transparently compiled by GitHub Actions — verify with `SHA256SUMS.txt`).
2. Double-click `NearVeil.exe`. The 3-step setup wizard guides you through pairing your phone via Windows Bluetooth, testing live signal reachability, and optionally setting a fallback PIN.

### Option B: Build from Source in 2 Seconds (Zero Tooling Needed)
Every Windows 10/11 PC already ships with Microsoft's built-in `.NET Framework` compiler (`csc.exe`). Audit `src/NearVeil.cs` (~1,000 lines of plain C#) and compile locally without Visual Studio or .NET SDK:

```powershell
git clone https://github.com/yinrong0793-svg/NearVeil.git
cd NearVeil
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

---

## How Detection, Anti-False-Lock, Multi-Signal Fusion & Remote Lock Work

1. **v1.4 Anti-False-Lock BLE Engine (600ms Burst Coalescing + Active-Input Guard + 2-Strike GATT):** Collapses Active-scan `ScanResponse` 1ms duplicates and takes the peak across BLE channels 37/38/39 inside each 600ms burst to reject indoor multipath fades. Never triggers false locks while you are actively typing/mousing (`GetLastInputInfo`), requires 2 consecutive 9s `BLE-GATT` probe misses before declaring a screen-off Android/Xiaomi phone offline, and records full audit trails to `telemetry.csv`.
2. **Optional Local Offline Camera Face Fusion (Zero Cloud, Zero Disk Writes):** Built-in Windows WinRT `FaceDetector` (disabled by default; opt-in via tray or Advanced Settings as **On-Demand** with LED off during normal work, or **Continuous** every 2.5s). Eliminates 2.4 GHz 50 cm vs 100 cm RSSI overlap while still **requiring paired phone Bluetooth to unlock** (never face-only unlock).
3. **4-Layer PIN Focus & Anti-Keystroke-Leak Guard:** Forces foreground focus onto the PIN input (`AttachThreadInput` + `ImeMode.Disable` + visual focus border) and activates a low-level `WH_KEYBOARD_LL` guard during local locks that swallows stray physical keystrokes whenever foreground focus is not NearVeil (so passwords can never leak into a hidden chat window), while passing `LLKHF_INJECTED` synthetic events so background AI/GUI automation keeps running uninterrupted.
4. **Manual Persistent Lock (After-Work + Remote Desktop Passthrough):** Click **Manual Lock** (or `Ctrl+Alt+Shift+L`) when leaving for hours. Proximity auto-unlock is completely disabled, while **`WDA_EXCLUDEFROMCAPTURE`** + click-through keeps the opaque lock screen visible to anyone standing by your monitor — yet lets **UU Remote / ToDesk / Sunlogin / Parsec / AI vision tools** view and operate your real desktop cleanly!
5. **2-Step Dual-Point Calibration, Room / Far Range & LAN Wi-Fi Ping Modes:** Switchable anytime in collapsed Advanced Settings.

> **Honest physics note on Bluetooth distance:** Standard 2.4 GHz BLE RSSI naturally fluctuates ±10–25 dBm on a stationary desk due to channel fading and body shielding, so an exact 50 cm cutoff via pure Bluetooth alone is physically impossible without UWB/NFC. For tight 50 cm accuracy, pair Bluetooth with the built-in **On-Demand Local Camera Face Fusion** (BLE + keyboard/mouse + offline WinRT `FaceDetector`).

---

## Frequently Asked Questions (FAQ)

### Is there a free Windows tool like NearLock (Mac) that both auto-locks and auto-unlocks with a phone?
Yes — **NearVeil** is free, MIT open-source, requires **no phone app** (works with paired iPhone & Android), and handles both walking away (auto-veil) and returning (auto-unlock) without subscriptions or modifying Windows Credential Providers.

### How do I lock my Windows screen without breaking Playwright, Selenium, RPA, or AI coding agents?
Standard `Win+L` and Windows Dynamic Lock switch to the Secure Desktop (`WinSta0\Winlogon`), which freezes headed browser/GUI automation and turns screenshots black. NearVeil covers all monitors with a privacy curtain while keeping `WinSta0\Default` active and using `WDA_EXCLUDEFROMCAPTURE`, so both GUI automation and screen capture continue seamlessly.

### Can I still use UU Remote / ToDesk / remote desktop while my office monitor looks locked?
Yes. Use NearVeil's **Manual Lock** mode: the curtain uses Windows' `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` so physical onlookers only see the dark lock screen, while DXGI/WGC remote desktop streams see and control the real desktop underneath.

### Why did my Android/Xiaomi phone previously trigger locks when locked right next to the PC?
Android/HyperOS throttles BLE advertisements into 10–25s idle bursts when the screen turns off. NearVeil v1.2+ detects active PC input, checks `BLE-GATT` liveness before locking on silence, and measures your phone's real idle gap during **Calibrate Distance** (30–60s).

### Hotkeys
- `Ctrl + Alt + Shift + L` — Veil screen immediately
- `Ctrl + Alt + Shift + U` — Unveil immediately (or focus PIN input if an emergency PIN is configured)

---

## Honest Security Model (Read Before Using)

NearVeil is a **privacy & anti-bump curtain**, **not** a replacement for OS-level encryption or Windows Hello in untrusted public places.

- **Use NearVeil** at your home office, studio, or trusted workstation where you want visual privacy, accidental-click protection, and uninterrupted AI agents / builds / GUI automation.
- **Do NOT rely solely on NearVeil** to protect sensitive data in hostile or public spaces where someone has physical keyboard access and knows how to kill user-mode processes. For those environments, use real OS lock (`Win+L`) + BitLocker.
- Emergency PINs are stored locally as **salted SHA-256 hashes** (`config.json`), never in plaintext.

---

## Uninstall

Run `uninstall.ps1` (also copied to `%LOCALAPPDATA%\NearVeil\uninstall.ps1`):

```powershell
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\NearVeil\uninstall.ps1"
```

This stops NearVeil, removes startup and Start Menu entries, and restores Windows Dynamic Lock (`EnableGoodbye = 1`).

---

## Contributing & Star

If NearVeil keeps your long-running tasks alive while protecting your screen, consider giving it a **Star** — it helps other Windows developers and automation users find it!

Issues, PRs, and device-compatibility reports (iPhone / Pixel / Xiaomi / Samsung / wearables) are welcome.

Licensed under the [MIT License](LICENSE).
