<div align="center">

<img src="assets/hero-banner.svg" alt="NearVeil 架构对比" width="100%" />

<br />

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#快速开始)
[![Binary Size](https://img.shields.io/badge/体积-~165%20KB-22C55E.svg)](#为什么需要-nearveil)
[![Dependencies](https://img.shields.io/badge/外部依赖-零依赖-6366F1.svg)](#源码-2-秒本地编译)
[![Release](https://img.shields.io/github/v/release/yinrong0793-svg/NearVeil?color=2563EB)](https://github.com/yinrong0793-svg/NearVeil/releases)

[English](README.md) | **简体中文**

</div>

---

## NearVeil 是什么？

**NearVeil — 让 AI 持续工作、下班远程控 AI 防窥的 Windows `Win+L` 替代工具。** 离座按 `Win+Alt+L` 一键秒锁（不中断 AI Agent 与 GUI 自动化），下班切「下班持久锁」支持 UU 远程 / ToDesk 穿透操作 AI 而旁人只见黑屏，回来手机靠近自动免密解锁（蓝牙失效时直接在同窗口输入应急 PIN）。

当电脑正在跑 **Claude Code、Cursor、Antigravity 等 AI 编程 Agent、有头浏览器自动化（Playwright / Selenium）、RPA、长时编译或渲染任务**时，Windows 原生 `Win+L` 会切到安全桌面导致 GUI 自动化中断或截屏黑屏；而纯蓝牙自动锁屏受 2.4GHz 信号抖动影响，很容易在你坐工位时误锁屏。

NearVeil v2.0 建立更可靠的日常习惯：**离开顺手按 `Win+Alt+L` 秒锁安心，离座后自动武装靠近解锁，零误锁、不断任务。**

---

## 核心对比

| 能力 | Windows 自带动态锁 | 付费手机解锁软件 | **NearVeil v2.0** |
| :--- | :---: | :---: | :---: |
| 离开一键秒锁（`Win+Alt+L` · 零误锁） | 不支持（靠蓝牙抖动判离） | 通常需真锁屏 | **支持（0 秒安心锁）** |
| 手机靠近自动解锁 | **不支持** | 需付费订阅（约 $30/年） | **支持（离座武装 · 免费）** |
| 同屏内联应急 PIN（蓝牙失效兜底） | 系统密码 | 独立登录组件 | **支持（防后台漏密）** |
| 不中断有头浏览器 / GUI / AI Agent | **否**（切入安全桌面会卡死） | **否**（真锁屏） | **是（桌面会话全程活跃）** |
| 手机端零安装 App | 支持 | 需装 App + 登录组件 | **支持（iPhone / Android 通用）** |
| 不修改 Windows 登录组件 | 是 | 否（注入 Credential Provider） | **是（零系统侵入）** |
| 体积与依赖 | 系统自带 | 50~150 MB | **单文件 ~165 KB（零依赖）** |

---

## 极简界面与初次引导向导

按低认知负荷设计：初次打开自动进入 **3 步引导向导**；日常主界面只保留 **3 项核心操作**，其余参数全部折叠在「高级设置」内。根据系统语言自动切换中文/英文。

<p align="center">
  <img src="assets/main-zh.png" alt="NearVeil 中文主界面" width="48%" />
  &nbsp;
  <img src="assets/curtain-en.png" alt="多屏防窥幕效果" width="48%" />
</p>

---

## 快速开始

### 方式一：直接下载发布版（推荐）
1. 前往 [Releases 页面](https://github.com/yinrong0793-svg/NearVeil/releases/latest) 下载 `NearVeil.exe`（由 GitHub Actions 公开源码自动构建，附带 `SHA256SUMS.txt` 校验）。
2. 双击运行，按 3 步向导完成手机配对、信号测试和可选应急 PIN 设置即可。

### 方式二：2 秒源码自编译（无需安装 Visual Studio / .NET SDK）
每台 Windows 10/11 都内置 `.NET Framework` 编译器 `csc.exe`，可直接审阅 `src/NearVeil.cs` 后本地编译安装：

```powershell
git clone https://github.com/yinrong0793-svg/NearVeil.git
cd NearVeil
powershell -ExecutionPolicy Bypass -File .\install.ps1
```

---

## 核心能力：v2.0 手动秒锁 + 离座武装自动解锁 + 同屏防漏密 PIN

- **默认「手动秒锁 + 靠近自动解锁」（零工位误锁）**：起身按 **`Win+Alt+L`**（或点主按钮/托盘第一项）**0 秒立刻黑屏**，不断任何 AI / 自动化任务；彻底消除坐工位时因小米息屏或 2.4GHz 信号跳水导致的误锁。
- **离座武装防弹回（Leave-Armed）**：手动锁屏时手机还在桌上，系统会先等到手机真正信号变弱或静默离开一次，才激活「回来靠近自动解锁」，绝不会刚锁上就自己解开。
- **100% 同窗口内联 PIN + 4 层防泄密焦点护盾**：**彻底移除独立弹窗**，所有锁屏模式（含 UU 远程持久锁）均在锁幕**同窗口内**输入应急 PIN，蓝牙息屏/没电随时手工秒解。底层 `WH_KEYBOARD_LL` 拦截非本窗口物理按键（防密码误发到后台聊天窗口），同时按 `LLKHF_INJECTED` 放行脚本注入按键，不中断后台 AI 与 GUI 自动化。
- **下班持久锁（兼容 UU 远程 / ToDesk / 向日葵）**：按 **`Win+Alt+Shift+L`** 或点 **「下班持久锁(UU)」** 后完全禁用自动解锁，同时启用 **`WDA_EXCLUDEFROMCAPTURE`** + 点击穿透，旁人只见黑屏锁幕，远控软件正常操作真实桌面；本地按 **`Win+Alt+U`** 直接在同屏呼出 PIN 解锁（`Esc` 返回穿透）。
- **高级设置可选开关**：如需「全自动离开锁屏」或「本地离线 WinRT `FaceDetector` 摄像头人脸融合（默认关闭、零上传不存图）」，可在主界面折叠的「高级设置」中随时开启。

<p align="center">
  <img src="assets/calibrate-zh.png" alt="后台校准解锁距离" width="52%" />
</p>

---

## 常见问题（FAQ）

### Windows 有没有免费开源、类似 Mac NearLock 的「手机靠近自动解锁、离开自动锁屏」软件？
有。**NearVeil** 基于 MIT 协议完全免费开源，支持 iPhone 与 Android 手机零装 App 配对，单文件约 165 KB、零外部依赖，且不修改 Windows 登录组件（Credential Provider）。

### Windows 锁屏时怎么不断开 AI Agent、Playwright / Selenium 浏览器自动化或挂机脚本？
Windows 原生 `Win+L` 和自带动态锁会切入安全桌面导致有头 GUI 自动化卡死或截黑屏。NearVeil 用多屏防窥幕替代系统硬锁屏，桌面会话全程保持活跃，并通过 `WDA_EXCLUDEFROMCAPTURE` 让截屏与视觉 AI Agent 正常读取底层桌面。

### 下班离开后想远程控制电脑里的 AI（UU 远程 / ToDesk），怎么做到旁人看起来依然是锁屏？
点击 NearVeil 主界面或托盘菜单中的 **「下班持久锁(UU)」**（或快捷键 `Win+Alt+Shift+L`）：它会关闭蓝牙自动解锁防止误解，并让防窥幕仅在物理显示器可见、对 UU 远程 / ToDesk 等 DXGI/WGC 远控采集完全透明可操作，随时随地安全远程指挥 AI 干活。

---

## 快捷键与卸载

- `Win + Alt + L`：一键防窥锁屏（离座后自动激活靠近解锁）
- `Win + Alt + U`：聚焦/呼出同窗口内联 PIN 解锁（两种锁屏模式通用）
- `Win + Alt + Shift + L`：下班持久锁（禁自动解锁，兼容 UU 远程穿透）
- `Ctrl + Alt + Shift + L` / `U`：保留旧版快捷键兼容
- **一键卸载并恢复系统动态锁**：

```powershell
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\NearVeil\uninstall.ps1"
```

---

## 诚实的安全边界说明

NearVeil 定位为 **防偷窥 / 防误触遮罩**（保护持续运行的桌面与自动化任务不中断），**不能替代**公用场所的系统级安全锁屏。在家庭办公、工作室或可信工位使用最佳；如离开公共场所电脑，请使用系统 `Win+L` 锁屏与 BitLocker。本地应急 PIN 以加盐 SHA-256 哈希保存，绝不明文落盘。

---

如果 NearVeil 帮你的自动化或后台任务省心不少，欢迎点个 **Star** 支持！采用 [MIT 协议](LICENSE) 开源。
