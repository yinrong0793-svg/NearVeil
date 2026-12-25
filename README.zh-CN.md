<div align="center">

<img src="assets/hero-banner.svg" alt="NearVeil 架构对比" width="100%" />

<br />

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-0078D6.svg)](#快速开始)
[![Binary Size](https://img.shields.io/badge/体积-~85%20KB-22C55E.svg)](#为什么需要-nearveil)
[![Dependencies](https://img.shields.io/badge/外部依赖-零依赖-6366F1.svg)](#源码-2-秒本地编译)
[![Release](https://img.shields.io/github/v/release/yinrong0793-svg/NearVeil?color=2563EB)](https://github.com/yinrong0793-svg/NearVeil/releases)

[English](README.md) | **简体中文**

</div>

---

## NearVeil 是什么？

**NearVeil 是一款 Windows 蓝牙接近防窥工具：手机离开自动遮罩屏幕，手机靠近自动解锁，全程不触发系统 `Win+L`（`LockWorkStation`），不中断任何后台与界面自动化任务。**

当你的电脑正在跑 **AI 编程 Agent、有头浏览器自动化（Playwright / Selenium）、RPA、长时编译或渲染任务**时，Windows 原生锁屏会切到安全桌面导致 GUI 自动化中断或截屏黑屏；而且原生动态锁只管锁屏、回来不能自动解锁。

NearVeil 用多屏防窥幕替代系统硬锁屏，让桌面会话 100% 保持活跃。

---

## 核心对比

| 能力 | Windows 自带动态锁 | 付费手机解锁软件 | **NearVeil** |
| :--- | :---: | :---: | :---: |
| 手机离开自动遮屏 | 支持 | 需配合动态锁 | **支持** |
| 手机靠近自动解锁 | **不支持** | 需付费订阅（约 $30/年） | **支持（完全免费）** |
| 不中断有头浏览器 / GUI / AI Agent | **否**（切入安全桌面会卡死） | **否**（真锁屏） | **是（桌面会话全程活跃）** |
| 手机端零安装 App | 支持 | 需装 App + 登录组件 | **支持（iPhone / Android 通用）** |
| 不修改 Windows 登录组件 | 是 | 否（注入 Credential Provider） | **是（零系统侵入）** |
| 体积与依赖 | 系统自带 | 50~150 MB | **单文件 ~85 KB（零依赖）** |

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

## 核心能力：双点校准 2～3 秒快锁、防息屏误锁与 UU 远程穿透

- **双点后台「校准解锁距离」+ CUSUM 2～3 秒快锁（v1.3 新增）**：第 1 步测**在位解锁位置**（20～45s，可自由切窗办公，同时测算小米/安卓息屏静默间隔防误锁），第 2 步测**离开即锁边界**（10s），自动算出最佳分界线并给出 dB 区分度体检；移开手机 **约 1.5 秒即出 46% 渐暗预告幕（余光立见、动键鼠秒退），约 2.5～3 秒拉满全黑锁屏**，回来 **<1 秒自动解锁**，零 AI 费用、手机零额外耗电。
- **手工持久锁（下班长时间离开 + 兼容 UU 远程 / ToDesk / 向日葵）**：点击主界面 **「手工持久锁」** 后，**完全禁用蓝牙靠近自动解锁**（杜绝误解锁）；同时启用 Windows 原生 **`WDA_EXCLUDEFROMCAPTURE`** + 点击穿透——**旁人在电脑前只能看到全黑锁屏界面，但你通过 UU 远程回家连入时可正常看到真实桌面并自由操作**！
- **多距离档位 + 物理边界说明**：提供「工位近距」「中距」「远距兼容」与「局域网 Ping」；2.4GHz 蓝牙受人体遮挡与多径反射影响（静止也会有 ±8～12 dBm 波动），无 UWB/NFC 硬件无法做到厘米级绝对精度，双点校准后实测办公区可稳定做到 **约 0.5～1.2m 回到桌边解锁 / 2～3 秒移开快锁**。

<p align="center">
  <img src="assets/calibrate-zh.png" alt="后台校准解锁距离" width="52%" />
</p>

---

## 常见问题（FAQ）

### Windows 有没有免费开源、类似 Mac NearLock 的「手机靠近自动解锁、离开自动锁屏」软件？
有。**NearVeil** 基于 MIT 协议完全免费开源，支持 iPhone 与 Android 手机零装 App 配对，单文件约 120 KB、零外部依赖，且不修改 Windows 登录组件（Credential Provider）。

### Windows 锁屏时怎么不断开 AI Agent、Playwright / Selenium 浏览器自动化或挂机脚本？
Windows 原生 `Win+L` 和自带动态锁会切入安全桌面导致有头 GUI 自动化卡死或截黑屏。NearVeil 用多屏防窥幕替代系统硬锁屏，桌面会话全程保持活跃，并通过 `WDA_EXCLUDEFROMCAPTURE` 让截屏与视觉 AI Agent 正常读取底层桌面。

### 下班离开后想用 UU 远程控制电脑，怎么做到旁人看起来依然是锁屏？
点击 NearVeil 主界面或托盘菜单中的 **「手工持久锁」**（或快捷键 `Ctrl+Alt+Shift+L`）：它会关闭蓝牙自动解锁防止误解，并让防窥幕仅在物理显示器可见、对 UU 远程等 DXGI/WGC 远控采集完全透明可操作。

---

## 快捷键与卸载

- `Ctrl + Alt + Shift + L`：立即覆盖防窥幕
- `Ctrl + Alt + Shift + U`：应急解锁（未设 PIN 直接解锁，已设 PIN 聚焦输入框）
- **一键卸载并恢复系统动态锁**：

```powershell
powershell -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\NearVeil\uninstall.ps1"
```

---

## 诚实的安全边界说明

NearVeil 定位为 **防偷窥 / 防误触遮罩**（保护持续运行的桌面与自动化任务不中断），**不能替代**公用场所的系统级安全锁屏。在家庭办公、工作室或可信工位使用最佳；如离开公共场所电脑，请使用系统 `Win+L` 锁屏与 BitLocker。本地应急 PIN 以加盐 SHA-256 哈希保存，绝不明文落盘。

---

如果 NearVeil 帮你的自动化或后台任务省心不少，欢迎点个 **Star** 支持！采用 [MIT 协议](LICENSE) 开源。
