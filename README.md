<div align="center">

<img src="docs/images/icon.png" width="118" height="118" alt="铸星 · Orbit 图标" />

# 铸星 · Orbit

**深空星体自律观测台 — 纯本地离线习惯打卡应用**

*安静记录，只与昨天的自己对话 · 每一次坚持，都在宇宙中亲手点亮并铸就一颗属于你的星体*

[![Version](https://img.shields.io/badge/release-v1.1.0-F2B857?style=flat-square)](https://github.com/Apollo465/orbit-stars/releases/latest)
[![Windows](https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-13223A?style=flat-square&logo=windows)](https://github.com/Apollo465/orbit-stars/releases/download/v1.1.0/Orbit-v1.1.0-Windows-Setup.exe)
[![Android](https://img.shields.io/badge/Android-7.0%2B%20APK-1B7F5C?style=flat-square&logo=android)](https://github.com/Apollo465/orbit-stars/releases/download/v1.1.0/Orbit-v1.1.0.apk)
[![Offline](https://img.shields.io/badge/100%25%20离线-纯本地存储-5A6B8C?style=flat-square)](#-核心特性)
[![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)

</div>

---

## 下载安装

直接点击下方链接下载最新 **`v1.1.0`** 安装包，或前往 **[Releases 页面](https://github.com/Apollo465/orbit-stars/releases/latest)** 查看更新说明与 SHA-256 校验值：

| 平台 | 直接下载 | 系统要求 | 说明 |
| --- | --- | --- | --- |
| **Windows** | **[Orbit-v1.1.0-Windows-Setup.exe](https://github.com/Apollo465/orbit-stars/releases/download/v1.1.0/Orbit-v1.1.0-Windows-Setup.exe)** | Windows 10 / 11 (64 位) | **轻量原生 WebView2 版（安装包仅约 2 MB，解压不足 3 MB，后台自动休眠低内存）**；标准中文安装向导，支持三页极简布局与原生「另存为」导出，卸载自动保留本地数据 |
| **Android** | **[Orbit-v1.1.0.apk](https://github.com/Apollo465/orbit-stars/releases/download/v1.1.0/Orbit-v1.1.0.apk)** | Android 7.0+ (API 24+) | 全新自适应图标，直接安装使用；支持拍照/相册留影、本地备份导出与高清纪念海报保存 |

> **提示**：Windows 安装包目前为开源未签名版本，首次下载运行时如触发 Windows Defender SmartScreen 提示，点击「更多信息」→「仍要运行」即可正常安装。

---

## 应用界面预览

Windows 桌面端与 Android 手机端统一采用 **「星辰 / 日历 / 星图」三页极简架构**，告别信息堆砌，聚焦每日自律仪式感（Windows 端支持底部悬浮胶囊切换，也支持 `Ctrl + 1 / 2 / 3` 快捷键切换）。

### 1. 星辰 · 沉浸式 3D 星体观测台
每天点亮一次习惯，实时见证星体从星尘凝聚到完整成形的演化过程；支持鼠标/双指自由拖动、缩放星体，以及点亮后的昼夜氛围切换。

<p align="center">
  <img src="docs/images/desktop-home.png" width="92%" alt="星辰观测台 — 主页面" />
</p>

### 2. 日历 · 打卡月历与今日手账
左侧清晰呈现整月打卡星历，右侧联动记录当日状态胶囊（精力满满 / 咬牙拿下 / 渐入佳境 / 平静安稳）、训练或心境微记，以及每日最多 5 张本地留影照片。

<p align="center">
  <img src="docs/images/desktop-record.png" width="92%" alt="打卡日历与今日手账 — 第二页" />
</p>

### 3. 星图 · 成长殿堂与观测台设置
一览当前习惯演化进度、已铸星体殿堂（支持严格模式 / 护星盾模式切换），并内置宇宙演化预览、打卡风铃音效、含照片本地备份与恢复，以及**应用内检查版本更新**。

<p align="center">
  <img src="docs/images/desktop-cosmos.png" width="92%" alt="星图殿堂与设置中心 — 第三页" />
</p>

---

## 核心特性

- **100% 纯本地离线运行**：内置字体与完整 3D 星体演化渲染引擎，无需注册账号、无云端追踪、断网可用；所有文字与照片均保存在本机（`localStorage` + `IndexedDB` 离线照片库）。
- **宏大星体演化体系**：内置太阳系 10 大天体与深空 7 大巨星/黑洞演化阶段，支持自定义习惯轨道（健身自律、戒烟、早睡、阅读等）与自由预览全阶段天体形态。
- **双端统一体验，数据无缝互通**：Windows 安装包与 Android APK 共享同一套数据备份格式，点击「导出本地备份」即可打包全部习惯、日记与照片为单个 `.json` 文件，跨设备导入无损恢复。
- **高清纪念海报与原生保存**：每铸就一颗星体，均可一键生成高清 PNG 纪念海报，通过系统原生「另存为」对话框保存到任意位置。
- **内置一键检查更新**：Windows 与 Android 双端均可在「星图 → 观测台设置 → 检查版本更新」中手动查询 GitHub Releases 最新版本，自动匹配对应平台安装包一键跳转下载（不后台静默联网，保护本地离线隐私）。

---

## 项目结构

```text
.
├── index.html                    # 应用核心前端（Windows 与 Android 共用）
├── fonts/                        # 本地离线字体资源（woff2）
├── docs/images/                  # 应用图标与界面展示截图
├── windows/                      # Windows 轻量原生桌面端（.NET 4.8 WinForms + Edge WebView2 + NSIS）
│   ├── OrbitApp.cs               # 原生宿主（固定 https://orbit.app 离线源、最小化自动挂起降内存、DWM 深浅标题栏）
│   ├── app.manifest              # Per-Monitor V2 高清 DPI 清单
│   ├── installer.nsi             # NSIS 安装向导脚本（约 2 MB）
│   └── build.ps1                 # 一键原生编译与打包脚本
├── desktop/                      # 图标资源与生成脚本（icon.ico / icon.png / generate-icon.py）
├── app/                          # Android 原生 WebView 工程（Gradle）
├── package.json                  # Windows 构建配置（electron-builder）
└── LICENSE                       # MIT 开源协议
```

---

## 从源码构建

### 1. 构建 Windows 安装包（`.exe`，仅约 2 MB）

环境要求：Windows 10 / 11（内置 .NET Framework 4.8 `csc.exe`，无需额外安装 Visual Studio）+ NSIS（`makensis`）

```powershell
powershell -ExecutionPolicy Bypass -File windows/build.ps1
```

构建完成后，安装包位于 `dist-win/铸星-Orbit-v1.1.0-Windows-Setup.exe`（约 2.0 MB）。

### 2. 构建 Android 安装包（`.apk`）

环境要求：JDK 17 / 21、Android SDK（compileSdk 36）

```bash
# Windows
.\gradlew.bat assembleDebug

# macOS / Linux
./gradlew assembleDebug
```

---

## 数据与隐私说明

- **Windows 数据位置**：`%LOCALAPPDATA%\OrbitStars\`（卸载或覆盖升级安装包均**不会**删除你的本地打卡记录与照片）
- **Android 数据位置**：应用私有 WebView 存储空间（`localStorage` + `IndexedDB`）
- 建议定期在「星图 → 观测台设置 → 导出本地备份」中保存 `.json` 备份文件，换设备或重装系统时可一键无损恢复。

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
