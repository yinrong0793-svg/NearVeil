<div align="center">

<img src="assets/hero-banner.svg" alt="NearVeil Hero Banner" width="100%" />

<br />

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#quick-start)
[![Binary Size](https://img.shields.io/badge/Size-~165%20KB-22C55E.svg)](#why-nearveil)
[![Dependencies](https://img.shields.io/badge/Dependencies-Zero-6366F1.svg)](#build-from-source)
[![Release](https://img.shields.io/github/v/release/yinrong0793-svg/NearVeil?color=2563EB)](https://github.com/yinrong0793-svg/NearVeil/releases)

**English** | [简体中文](README.zh-CN.md)

</div>

---

## What Is NearVeil?

**NearVeil — Keep AI Agents Running & Remote-Control AI Privately on Windows.** It is the drop-in `Win+L` replacement for autonomous AI workflows: press `Win+Alt+L` to hide your screen immediately without pausing AI agents or GUI automation, remote-control your AI privately after work via UU Remote / ToDesk / Parsec while onlookers only see a lock curtain, and let your phone auto-unlock on return (with same-window inline PIN fallback).

Standard `Win+L` and Windows Dynamic Lock switch to the Secure Desktop (`WinSta0\Winlogon`). The moment it locks, headed browser automation (Playwright/Selenium), vision-based AI coding agents (Claude Code, Cursor, Antigravity), RPA bots, and screenshot workflows freeze or fail. Worse, Bluetooth auto-lock alone fluctuates wildly indoors and triggers annoying false locks right while you are sitting at your desk.

NearVeil builds a reliable, zero-false-lock habit: **lock intentionally when you leave (`Win+Alt+L`, just like `Win+L`), and enjoy effortless proximity auto-unlock on return** — all while keeping your interactive desktop session 100% alive.

---

## Why NearVeil?

| Feature | Windows Dynamic Lock | Paid Remote Unlock Apps | **NearVeil v2.0** |
| :--- | :---: | :---: | :---: |
| Instant zero-false-lock veil when leaving (`Win+Alt+L`) | No (waits on flaky BT) | Usually requires OS lock | **Yes (0s, 0 false locks)** |
| Auto-unlock when phone returns | **No** | Paid subscription (~$30/yr) | **Yes (Leave-Armed, Free)** |
| Same-window inline PIN fallback (if BLE sleeps/dies) | OS password | Separate login hook | **Yes (Anti-leak `WH_KEYBOARD_LL`)** |
| Keeps headed browser / GUI / AI agents running | **No** (Secure Desktop blocks GUI) | **No** (real OS lock) | **Yes** |
| Works without installing any phone app | Yes | No (mobile app + login plugin) | **Yes (iPhone & Android)** |
| Modifies Windows Credential Provider | No | Yes (system login hook) | **No** |
| Binary size & runtime | Built-in | 50–150 MB + background service | **~165 KB native C# (0 deps)** |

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
Every Windows 10/11 PC already ships with Microsoft's built-in `.NET Framework` compiler (`csc.exe`). Audit `src/NearVeil.cs` (single-file plain C#) and compile locally without Visual Studio or .NET SDK:

```powershell
git clone https://github.com/yinrong0793-svg/NearVeil.git
cd NearVeil
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

---

## How v2.0 Works: One-Key Lock + Leave-Armed Auto-Unlock + Same-Window PIN

1. **Manual-Lock-First Habit (Default, Zero Desk False Locks):** Press **`Win+Alt+L`** (or click the main button / tray item) as you stand up — just like `Win+L`, except your screen veils instantly in **0 seconds** without stopping AI agents, Playwright/Selenium, or builds. No more random false locks while sitting at your desk.
2. **Leave-Armed Proximity Auto-Unlock:** After you lock manually, NearVeil waits until your phone actually moves away or goes quiet once before arming auto-unlock (so it never bounces open while you're still grabbing your mug). When you walk back to your desk, your phone auto-unlocks in **<1s** using dual-path RSSI detection.
3. **100% Same-Window Inline PIN Fallback & 4-Layer Focus Shield:** Because phone Bluetooth can occasionally sleep or run out of battery, the **same lock screen window** always hosts an inline PIN box (no popup dialogs that lose focus). It forces foreground focus (`AttachThreadInput` + `ImeMode.Disable` + blue/amber focus ring) and runs a `WH_KEYBOARD_LL` physical-keystroke guard that prevents stray passwords from leaking into hidden chat windows — while allowing `LLKHF_INJECTED` events so background AI/GUI automation keeps running uninterrupted.
4. **After-Work Persistent Lock (Remote Desktop Passthrough):** Press **`Win+Alt+Shift+L`** (or click **Remote Lock**) when leaving for hours. Proximity auto-unlock is completely disabled, while **`WDA_EXCLUDEFROMCAPTURE`** + click-through keeps the opaque lock screen visible to bystanders — yet lets **UU Remote / ToDesk / Sunlogin / Parsec / AI vision tools** view and operate your real desktop cleanly! Press **`Win+Alt+U`** anytime to reveal the inline PIN box inside the same curtain.
5. **Opt-In Auto-Leave Lock & Offline Camera Fusion (Advanced Settings):** Hands-free automatic walk-away locking (`AutoLockOnLeave`) and local offline WinRT `FaceDetector` fusion (`On-Demand` / `Continuous`, zero cloud, zero disk writes) remain available as optional toggles in collapsed Advanced Settings.

> **Honest physics note on Bluetooth distance:** Standard 2.4 GHz BLE RSSI naturally fluctuates ±10–25 dBm on a stationary desk due to channel fading and body shielding. That is why NearVeil v2.0 defaults to **intentional `Win+Alt+L` lock + Leave-Armed auto-unlock** for 100% daily reliability, while keeping optional auto-leave lock & offline camera fusion in Advanced Settings for users who want hands-free locking.

---

## Frequently Asked Questions (FAQ)

### Is there a free Windows tool like NearLock (Mac) that both auto-locks and auto-unlocks with a phone?
Yes — **NearVeil** is free, MIT open-source, requires **no phone app** (works with paired iPhone & Android), and handles both walking away (auto-veil) and returning (auto-unlock) without subscriptions or modifying Windows Credential Providers.

### How do I lock my Windows screen without breaking Playwright, Selenium, RPA, or AI coding agents?
Standard `Win+L` and Windows Dynamic Lock switch to the Secure Desktop (`WinSta0\Winlogon`), which freezes headed browser/GUI automation and turns screenshots black. NearVeil covers all monitors with a privacy curtain while keeping `WinSta0\Default` active and using `WDA_EXCLUDEFROMCAPTURE`, so both GUI automation and screen capture continue seamlessly.

### Can I remote-control my AI agents (UU Remote / ToDesk / Parsec) after work while my office monitor looks locked?
Yes. Press **`Win+Alt+Shift+L`** (or click **Remote Lock**): the curtain disables Bluetooth auto-unlock and uses Windows' `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)` + click-through so physical onlookers only see the dark lock screen, while remote desktop streams see and control your AI agents on the real desktop underneath.

### Why did my Android/Xiaomi phone previously trigger locks when locked right next to the PC?
Android/HyperOS throttles BLE advertisements into 10–25s idle bursts when the screen turns off. NearVeil v1.2+ detects active PC input, checks `BLE-GATT` liveness before locking on silence, and measures your phone's real idle gap during **Calibrate Distance** (30–60s).

### Hotkeys
- `Win + Alt + L` — Lock screen immediately (auto-unlock arms once you leave with your phone)
- `Win + Alt + U` — Focus / reveal same-window inline PIN unlock (works in both smart & remote lock modes)
- `Win + Alt + Shift + L` — After-work Persistent Lock (auto-unlock OFF, UU Remote / ToDesk passthrough ON)
- `Ctrl + Alt + Shift + L` / `U` — Legacy compatibility aliases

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
