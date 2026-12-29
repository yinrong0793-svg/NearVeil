<div align="center">

<h1>NearVeil</h1>

<p><b>Keep AI Agents Running &amp; Remote-Control AI Privately on Windows</b><br />
<sub>Press <code>Win+Alt+L</code> for a lively animated privacy veil with anti-bump shield · Click anywhere or press Space to verify phone nearby (or inline PIN) · AI &amp; remote desktop stay 100% live</sub></p>

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#quick-start)
[![Binary Size](https://img.shields.io/badge/Size-~190%20KB-22C55E.svg)](#why-nearveil)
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

| Feature | Windows Dynamic Lock | Paid Remote Unlock Apps | **NearVeil v2.2** |
| :--- | :---: | :---: | :---: |
| Instant zero-false-lock veil when leaving (`Win+Alt+L`) | No (waits on flaky BT) | Usually requires OS lock | **Yes (0s, 0 false locks)** |
| Click-to-verify phone unlock (tap veil → check BLE or PIN) | **No** | Paid subscription (~$30/yr) | **Yes (0 accidental unlocks, Free)** |
| 5 customizable animated themes + 5 palettes + greeting | Static picture | Static picture | **Yes (40 FPS pure GDI+, 0% idle CPU)** |
| Physical anti-bump shield (`Alt+Tab`/clicks blocked, AI `INJECTED` passes) | OS lock | OS lock | **Yes (`WH_KEYBOARD_LL` + `WH_MOUSE_LL`)** |
| Same-window inline PIN fallback (if BLE sleeps/dies) | OS password | Separate login hook | **Yes (Exact-HWND focus lock)** |
| Keeps headed browser / GUI / AI agents running | **No** (Secure Desktop blocks GUI) | **No** (real OS lock) | **Yes (`WinSta0\Default` stays live)** |
| Works without installing any phone app | Yes | No (mobile app + login plugin) | **Yes (iPhone & Android)** |
| Modifies Windows Credential Provider | No | Yes (system login hook) | **No** |
| Binary size & zero-SmartScreen local build | Built-in | 50–150 MB + background service | **~190 KB native C# (1-line `csc.exe` build)** |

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

## How v2.2 Works: Click-to-Verify Unlock + 5 Lively Animated Themes + Anti-Bump Shield

1. **Manual-Lock-First Habit (Default, Zero Desk False Locks):** Press **`Win+Alt+L`** (or click the main button / tray item) as you stand up — just like `Win+L`, except your screen veils instantly in **0 seconds** without stopping AI agents, Playwright/Selenium, or builds. No more random false locks while sitting at your desk.
2. **Click-to-Verify Phone or PIN (Default — Zero Accidental Unlocks):** Passive Bluetooth auto-unlock can unlock prematurely or miss a sleeping phone. In v2.2, click anywhere on the veil (or press **`Space`** / **`Enter`**) to trigger an instant active phone-proximity check (fresh BLE RSSI + parallel GATT wakeup probe): if your phone is nearby, a smooth 420ms celebration unveils your desktop; if not, the card does a playful spring-shake and opens the **same-window inline PIN box** (typing any character also switches straight to PIN). Prefer hands-free passive unlock? Disable Click-to-Verify inside collapsed Advanced Settings.
3. **5 Customizable Lively Animated Themes + 5 Palettes + Custom Greeting:** Choose right on the main panel between **Aurora Wave**, **Radar Pulse**, **Neon Curtain** (theatrical split reveal on unlock!), **Starfield Warp**, and **Minimal Fade**, paired with 5 color palettes (**Aurora Blue**, **Emerald Mint**, **Cyber Violet**, **Sunset Amber**, **Rose Neon**), click ripples, sonar verification rings, and an optional custom lock-screen greeting — all rendered in pure double-buffered 40 FPS GDI+ (0% CPU while unlocked).
4. **Physical Anti-Bump Shield (Passes AI `INJECTED` Input!):** While veiled in Smart mode, `WH_KEYBOARD_LL` + `WH_MOUSE_LL` block accidental bystander/cat bumps (`Alt+Tab`, `Alt+Esc`, `Alt+F4`, `Ctrl+Esc`, `Win+D/M/E/R/Tab`, stray physical keystrokes outside the PIN box, and right-clicks/scrolls/secondary-monitor clicks) — while explicitly allowing **`LLKHF_INJECTED` & `LLMHF_INJECTED`** synthetic events so Claude Code, Playwright, RPA, and Windows-MCP keep operating uninterrupted! (`Win+L` and `Ctrl+Alt+Del` remain untouched.)
5. **100% Same-Window Inline PIN Fallback & Exact-HWND Focus Shield:** Zero popup dialogs that lose focus — the **same lock screen window** always hosts the inline PIN box (`AttachThreadInput` + `ImeMode.Disable` + focus ring), preventing stray passwords from ever leaking into hidden chat windows.
6. **After-Work Persistent Lock (Remote-Control AI Privately):** Press **`Win+Alt+Shift+L`** (or click **Remote Lock**) when leaving for hours. Proximity verification and the mouse hook are disabled so **UU Remote / ToDesk / Sunlogin / Parsec** (even kernel virtual HID drivers) work 100% cleanly, while **`WDA_EXCLUDEFROMCAPTURE`** + click-through keep your animated lock screen visible to physical onlookers! Press **`Win+Alt+U`** anytime to jump straight into the inline PIN box.
7. **Opt-In Passive Auto-Unlock, Auto-Leave Lock & Offline Camera Fusion (Advanced Settings):** Hands-free Leave-Armed auto-unlock, automatic walk-away locking (`AutoLockOnLeave`), and local offline WinRT `FaceDetector` fusion (`On-Demand` / `Continuous`, zero cloud, zero disk writes) remain available as optional toggles in collapsed Advanced Settings.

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
