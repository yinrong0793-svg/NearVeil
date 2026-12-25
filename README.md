<div align="center">

<img src="assets/hero-banner.svg" alt="NearVeil Hero Banner" width="100%" />

<br />

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#quick-start)
[![Binary Size](https://img.shields.io/badge/Size-~85%20KB-22C55E.svg)](#why-nearveil)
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
| Binary size & runtime | Built-in | 50–150 MB + background service | **~85 KB native C# (0 deps)** |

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

## How Detection, Dual-Point Calibration & Manual Remote Lock Work

1. **CUSUM 2–3s Fast Lock + 1.5s Pre-Dimming Veil (Default):** Replaces slow windowed delays with a sequential **CUSUM change-point detector** running on active BLE packets (~250ms tick). Single-packet multipath spikes are ignored, while genuinely walking away dims the screen to a 46% translucent preview in **~1.5s** (instantly cancellable by moving mouse/key or returning) and snaps to full 96% opaque veil in **~2.5–3s**. Returning unlocks in **<1s**.
2. **2-Step Dual-Point Background Calibration (`Calibrate Distance`):** Step 1 samples your **Desk (Unlock) Zone** (20–45s, switch windows freely while it runs) to measure stationary RSSI variance and screen-off BLE silence gaps; Step 2 samples your **Leave (Fast-Lock) Boundary** (10s) to compute the exact optimal separation threshold and report signal separability (dB).
3. **Manual Persistent Lock (After-Work + Remote Desktop Passthrough):** Click **Manual Lock** (or `Ctrl+Alt+Shift+L`) when leaving for hours. Proximity auto-unlock is completely disabled, while **`WDA_EXCLUDEFROMCAPTURE`** + click-through keeps the opaque lock screen visible to anyone standing by your monitor — yet lets **UU Remote / ToDesk / Sunlogin / Parsec / AI vision tools** view and operate your real desktop cleanly!
4. **Room (~1.5–3.5 m), Far Range, & LAN Wi-Fi Ping Modes:** Switchable anytime in collapsed Advanced Settings.

> **Honest physics note on Bluetooth distance:** Standard 2.4 GHz BLE RSSI naturally fluctuates ±8–12 dBm due to body orientation and multipath reflection, so an exact ±5 cm cutoff at 50 cm is physically impossible without UWB/NFC hardware. Using **30–45s Calibration + peak filtering**, real-world office accuracy is typically **~0.5–1.2 m unlock / ~1.5–2.5 m lock**.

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
