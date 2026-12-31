# NVM Windows Switcher & Antigravity Plugin

极简 Node.js (`nvm-windows`) 版本一键切换工具：包含一个 **19 KB 零依赖 Windows 原生桌面小工具**，以及一个 **自适应黑白主题的 Antigravity MCP App 插件**。

> Minimalist Node.js (`nvm-windows`) version switcher — includes a 19 KB native Windows GUI and an Antigravity MCP App plugin with light/dark theme support.

## ✨ 特性

- **极简懒人操作**：免去每次打开终端输入 `nvm ls` / `nvm use` 的繁琐步骤，点击版本号即可一键切换。
- **零运行时依赖**：Windows 桌面端与 Antigravity 插件的 MCP 服务端均为 C# 原生编译的独立 `.exe`，切换任意 Node 版本（包括旧版 v14）都不会影响工具本身运行。
- **自适应黑白主题**：Antigravity 插件接入 `@modelcontextprotocol/ext-apps`，自动跟随宿主浅色/深色主题切换。
- **兼容 v1 & v2**：自动识别 `nvm-windows` v2（`%LOCALAPPDATA%\Author Software\nvm`）与 v1（`NVM_HOME` / `PATH`）。
- **未安装引导**：安装脚本和插件界面均内置 `nvm-windows` 检测与下载引导。

---

## 🚀 使用方式

### 方式一：让 AI 帮你一键安装（最省事）

直接复制下面这句话发给 Antigravity（或其他 AI 编程助手）即可自动完成安装：

```text
请帮我从 https://github.com/whyds000/nvm-windows-switcher-antigravity 下载 release/nvm-switcher 目录，安装到我的 Antigravity 插件目录（%USERPROFILE%\.gemini\config\plugins\nvm-switcher），并帮我检查本机是否已安装 nvm-windows。
```

### 方式二：手动安装 Antigravity 插件

1. 下载本仓库（或直接下载 [nvm-switcher-antigravity插件.zip](./nvm-switcher-antigravity插件.zip)）并解压。
2. 双击运行 `release/一键安装到Antigravity.bat`（自动安装到 `%USERPROFILE%\.gemini\config\plugins\nvm-switcher`）。
3. 重启或刷新 Antigravity，即可通过以下任一方式打开（**不会退出当前项目**）：
   - 右侧边栏 `+` 菜单 → **NVM 切换**（在当前项目侧边栏打开）
   - 对话中直接输入：`打开 NVM 版本切换面板`
   - 点击面板右上角 **「独立弹窗」** 可弹出置顶小窗悬浮在 Antigravity 上方

如需卸载，双击 `release/一键卸载.bat` 或在 Antigravity 插件管理页关闭/卸载即可。

### 方式三：直接使用 Windows 桌面独立版

直接双击根目录的 `nvm切换器.exe` 即可运行（不弹黑框，可固定到任务栏或创建桌面快捷方式）。

---

## 📁 目录结构

```text
.
├── nvm切换器.exe                         # Windows 原生桌面版（19 KB 独立程序）
├── NvmSwitcher.cs                        # 桌面版 C# 源码
├── build.ps1                             # 桌面版编译脚本（使用系统自带 .NET 4.x csc.exe）
├── nvm-switcher-antigravity插件.zip      # Antigravity 插件一键安装包
├── release/                              # Antigravity 插件分发目录
│   ├── 一键安装到Antigravity.bat
│   ├── 一键卸载.bat
│   └── nvm-switcher/                     # 可直接复制到 plugins 目录的插件包
└── antigravity-plugin/                   # Antigravity 插件源码
    ├── server-src/NvmMcpServer.cs        # 零依赖原生 MCP Stdio 服务端源码
    └── ui-src/                           # MCP App 前端源码（esbuild 打包为单文件 HTML）
```

---

## 🛠️ 从源码自行构建

### 编译 Windows 桌面版
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

### 编译 Antigravity 插件 UI 与 MCP 服务端
```powershell
# 1. 打包单文件 UI
cd antigravity-plugin\ui-src
npm install
node build-ui.mjs

# 2. 编译原生 MCP 服务端
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:exe /optimize+ /utf8output ^
  /r:System.dll /r:System.Web.Extensions.dll ^
  /out:release\nvm-switcher\bin\nvm-switcher-mcp.exe ^
  antigravity-plugin\server-src\NvmMcpServer.cs
```

---

## 📋 环境要求

- Windows 10 / 11
- 已安装 [nvm-windows](https://github.com/coreybutler/nvm-windows/releases)（v1.x 或 v2.x）
