# 铸星 · Orbit

深空星体自律观测台 — 纯本地离线的极简习惯打卡应用。每一次坚持都在宇宙中点亮并铸就一颗属于你的星体，所有打卡记录与照片均保存在本地设备，无需账号、无云端追踪。

## 下载安装

可直接点击下方链接下载最新版本，或前往 **[Releases 页面](https://github.com/Apollo465/orbit-stars/releases/latest)** 查看全部发布说明与校验值：

| 平台 | 直接下载 | 系统要求 | 说明 |
| --- | --- | --- | --- |
| **Windows** | **[Orbit-v1.0.8-Windows-Setup.exe](https://github.com/Apollo465/orbit-stars/releases/download/v1.0.8/Orbit-v1.0.8-Windows-Setup.exe)** | Windows 10 / 11 (64 位) | 标准安装向导，支持自选安装目录、桌面与开始菜单快捷方式、原生文件保存与导出，卸载时自动保留本地打卡数据 |
| **Android** | **[Orbit-v1.0.8.apk](https://github.com/Apollo465/orbit-stars/releases/download/v1.0.8/Orbit-v1.0.8.apk)** | Android 7.0+ (API 24+) | 直接安装使用，支持拍照/相册记录、本地备份导出与高清纪念海报保存 |

> **提示**：Windows 安装包目前为开源未签名版本，首次下载运行时如触发 Windows Defender SmartScreen 提示，点击「更多信息」→「仍要运行」即可完成安装。

## 核心特性

- **100% 本地离线运行**：内置字体与完整星体演化渲染引擎，断网可用，数据保存在本地（`localStorage` + `IndexedDB` 离线照片库）。
- **跨端数据互通**：Windows 端与 Android 端均支持一键导出/导入含照片的 `.json` 备份文件，换机或跨平台迁移无忧。
- **高清纪念海报 & 照片保存**：支持将星体演化成果导出为高清 PNG 海报，通过系统原生「另存为」对话框保存到任意位置。

## 项目结构

```text
.
├── index.html          # 应用核心前端（Windows 与 Android 共用）
├── fonts/              # 本地离线字体资源
├── desktop/            # Windows 桌面端（Electron + NSIS）
│   ├── main.js         # 主进程（app://orbit 持久化源、原生保存对话框、深浅色主题联动）
│   ├── preload.js      # 安全桥接 window.OrbitNative
│   ├── after-pack.js   # Windows 可执行文件图标与版本信息注入
│   └── build/          # Windows 应用图标（icon.ico / icon.png）
├── app/                # Android 原生 WebView 壳层（Gradle 工程）
└── package.json        # Windows 打包配置（electron-builder）
```

## 从源码构建

### 1. 构建 Windows 安装包（`.exe`）

环境要求：Node.js 18+（Windows 64 位）

```bash
npm install
npm run dist:win
```

构建完成后，安装包位于 `dist-win/铸星-Orbit-v1.0.8-Windows-Setup.exe`。

如需本地开发运行：

```bash
npm start
```

### 2. 构建 Android 安装包（`.apk`）

环境要求：JDK 17、Android SDK（API 36）

```bash
# Windows
.\gradlew.bat assembleRelease

# macOS / Linux
./gradlew assembleRelease
```

## 数据备份说明

- **Windows 端数据位置**：`%APPDATA%\orbit-stars\`（卸载程序不会清除你的打卡记录与照片）
- 建议定期在应用内点击导出备份，将 `.json` 备份文件妥善保存。
