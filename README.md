<div align="center">

<h1>NearVeil</h1>

<p><b>Keep AI Agents Running &amp; Remote-Control AI Privately on Windows</b><br />
<sub>Press <code>Win+Alt+L</code> for an instant privacy veil with physical anti-bump shield · AI &amp; remote desktop stay 100% live · Walk back to auto-unlock via phone Bluetooth</sub></p>

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#quick-start)
[![Binary Size](https://img.shields.io/badge/Size-~170%20KB-22C55E.svg)](#why-nearveil)
[![Dependencies](https://img.shields.io/badge/Dependencies-Zero-6366F1.svg)](#quick-start)
[![Release](https://img.shields.io/github/v/release/yinrong0793-svg/NearVeil?color=2563EB)](https://github.com/yinrong0793-svg/NearVeil/releases)

**English** | [简体中文](README.zh-CN.md)

<br />

<img src="assets/demo.gif" alt="NearVeil 10-Second Interactive Workflow Demo" width="100%" />

</div>

---

## What Is NearVeil?

**NearVeil — Keep AI Agents Running & Remote-Control AI Privately on Windows.** It is the drop-in `Win+L` replacement for autonomous AI workflows: press `Win+Alt+L` to hide your screen immediately without pausing AI agents or GUI automation, remote-control your AI privately after work via UU Remote / ToDesk / Parsec while onlookers only see a lock curtain, and let your phone auto-unlock on return (with same-window inline PIN fallback).

Standard `Win+L` and Windows Dynamic Lock switch to the Secure Desktop (`WinSta0\Winlogon`). The moment it locks, headed browser automation (Playwright/Selenium), vision-based AI coding agents (Claude Code, Cursor, Antigravity), RPA bots, and screenshot workflows freeze or fail. Worse, Bluetooth auto-lock alone fluctuates wildly indoors and triggers annoying false locks right while you are sitting at your desk.

NearVeil builds a reliable, zero-false-lock habit: **lock intentionally when you leave (`Win+Alt+L`, just like `Win+L`), and enjoy effortless proximity auto-unlock on return** — all while keeping your interactive desktop session 100% alive.

---

## Why NearVeil?

| Feature | Windows Dynamic Lock | Paid Remote Unlock Apps | **NearVeil v2.1** |
| :--- | :---: | :---: | :---: |
| Instant zero-false-lock veil when leaving (`Win+Alt+L`) | No (waits on flaky BT) | Usually requires OS lock | **Yes (0s, 0 false locks)** |
| Auto-unlock when phone returns | **No** | Paid subscription (~$30/yr) | **Yes (Leave-Armed, Free)** |
| Physical anti-bump shield (`Alt+Tab`/clicks blocked, AI `INJECTED` passes) | OS lock | OS lock | **Yes (`WH_KEYBOARD_LL` + `WH_MOUSE_LL`)** |
| Same-window inline PIN fallback (if BLE sleeps/dies) | OS password | Separate login hook | **Yes (Exact-HWND focus lock)** |
| Keeps headed browser / GUI / AI agents running | **No** (Secure Desktop blocks GUI) | **No** (real OS lock) | **Yes (`WinSta0\Default` stays live)** |
| Works without installing any phone app | Yes | No (mobile app + login plugin) | **Yes (iPhone & Android)** |
| Modifies Windows Credential Provider | No | Yes (system login hook) | **No** |
| Binary size & zero-SmartScreen local build | Built-in | 50–150 MB + background service | **~170 KB native C# (1-line `csc.exe` build)** |

<p align="center"><img src="assets/hero-banner.svg" alt="NearVeil vs Standard Win+L Architecture" width="100%" /></p>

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

### Option A: 1-Line Local Source Compile (Recommended · Zero SmartScreen · Zero Tooling)
Every Windows 10/11 PC already ships with Microsoft's built-in `.NET Framework` compiler (`csc.exe`). This 1-liner fetches the auditable single-file `src/NearVeil.cs` directly from GitHub, compiles locally on your machine in ~2 seconds (no unsigned `.exe` download, no Visual Studio, no .NET SDK), and launches the 3-step setup wizard:

```powershell
irm https://raw.githubusercontent.com/yinrong0793-svg/NearVeil/main/install.ps1 | iex
```

### Option B: Audit Locally & Build from Git Clone
```powershell
git clone https://github.com/yinrong0793-svg/NearVeil.git
cd NearVeil
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

### Option C: Download Prebuilt Binary
Download `NearVeil.exe` from the [Latest Release](https://github.com/yinrong0793-svg/NearVeil/releases/latest) (transparently compiled by GitHub Actions — verify with `SHA256SUMS.txt`).

---

## How v2.1 Works: One-Key Lock + Physical Anti-Bump Shield + Leave-Armed Auto-Unlock

1. **Manual-Lock-First Habit (Default, Zero Desk False Locks):** Press **`Win+Alt+L`** (or click the main button / tray item) as you stand up — just like `Win+L`, except your screen veils instantly in **0 seconds** without stopping AI agents, Playwright/Selenium, or builds. No more random false locks while sitting at your desk.
2. **Physical Anti-Bump Shield (Passes AI `INJECTED` Input!):** While veiled in Smart mode, `WH_KEYBOARD_LL` + `WH_MOUSE_LL` block accidental bystander/cat bumps (`Alt+Tab`, `Alt+Esc`, `Alt+F4`, `Ctrl+Esc`, `Win+D/M/E/R/Tab`, stray physical keystrokes outside the PIN box, and physical mouse clicks/scrolls outside the PIN card) — while explicitly allowing **`LLKHF_INJECTED` & `LLMHF_INJECTED`** synthetic events so Claude Code, Playwright, RPA, and Windows-MCP keep operating uninterrupted! (`Win+L` and `Ctrl+Alt+Del` remain untouched.)
3. **Leave-Armed Proximity Auto-Unlock:** After you lock manually, NearVeil waits until your phone actually moves away or goes quiet once before arming auto-unlock (so it never bounces open while you're still grabbing your mug). When you walk back to your desk, your phone auto-unlocks in **<1s** using dual-path RSSI detection.
4. **100% Same-Window Inline PIN Fallback & Exact-HWND Focus Shield:** Because phone Bluetooth can occasionally sleep or run out of battery, the **same lock screen window** always hosts an inline PIN box (no popup dialogs that lose focus). It forces foreground focus (`AttachThreadInput` + `ImeMode.Disable` + blue/amber focus ring) and prevents stray passwords from ever leaking into hidden chat windows.
5. **After-Work Persistent Lock (Remote-Control AI Privately):** Press **`Win+Alt+Shift+L`** (or click **Remote Lock**) when leaving for hours. Proximity auto-unlock and the mouse hook are disabled so **UU Remote / ToDesk / Sunlogin / Parsec** (even kernel virtual HID drivers) work 100% cleanly, while **`WDA_EXCLUDEFROMCAPTURE`** + click-through keep the dark lock screen visible to physical onlookers! Press **`Win+Alt+U`** anytime to reveal the inline PIN box inside the same curtain.
6. **Opt-In Auto-Leave Lock & Offline Camera Fusion (Advanced Settings):** Hands-free automatic walk-away locking (`AutoLockOnLeave`) and local offline WinRT `FaceDetector` fusion (`On-Demand` / `Continuous`, zero cloud, zero disk writes) remain available as optional toggles in collapsed Advanced Settings.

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
