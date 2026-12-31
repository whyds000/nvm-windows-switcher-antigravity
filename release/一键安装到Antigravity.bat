@echo off
chcp 65001 >nul
setlocal

set "SRC=%~dp0nvm-switcher"
set "DST=%USERPROFILE%\.gemini\config\plugins\nvm-switcher"
set "NVM_URL=https://github.com/coreybutler/nvm-windows/releases"

echo ==========================================
echo   Antigravity 插件安装：NVM 版本切换
echo ==========================================
echo.

if not exist "%SRC%\plugin.json" (
    echo [错误] 未找到插件目录：%SRC%
    echo 请先解压整个压缩包后再运行本脚本。
    pause
    exit /b 1
)

:: 检测本机是否已安装 nvm-windows (v2 / v1 / PATH)
set "NVM_FOUND=0"
if exist "%LOCALAPPDATA%\Author Software\nvm\nvm.exe" set "NVM_FOUND=1"
if defined NVM_HOME if exist "%NVM_HOME%\nvm.exe" set "NVM_FOUND=1"
where nvm >nul 2>&1 && set "NVM_FOUND=1"

if "%NVM_FOUND%"=="0" (
    echo [提示] 未检测到本机安装 nvm-windows！
    echo 本插件依赖 nvm-windows 才能查看和切换 Node.js 版本。
    echo 官方下载地址：%NVM_URL%
    echo.
    set /p "CHOICE=请选择：[回车/Y] 仍然安装插件  [O] 打开下载页后继续  [N] 取消安装: "
    if /i "%CHOICE%"=="N" (
        echo 已取消安装。请先安装 nvm-windows 后再运行本脚本。
        pause
        exit /b 0
    )
    if /i "%CHOICE%"=="O" (
        start "" "%NVM_URL%"
        echo 已在浏览器打开下载页，继续为你安装插件...
        echo.
    )
)

if not exist "%USERPROFILE%\.gemini\config\plugins" (
    mkdir "%USERPROFILE%\.gemini\config\plugins"
)

if exist "%DST%" (
    echo 检测到已安装旧版本，正在覆盖更新...
    rmdir /s /q "%DST%"
)

xcopy "%SRC%" "%DST%\" /e /i /y /q >nul
if errorlevel 1 (
    echo [错误] 复制文件失败，请关闭占用该插件的程序后重试。
    pause
    exit /b 1
)

echo [安装成功] 插件已安装到：
echo   %DST%
echo.
if "%NVM_FOUND%"=="0" (
    echo [提醒] 安装好 nvm-windows 后，在插件面板点击「刷新」即可使用。
    echo.
)
echo 使用方式（不会退出当前项目）：
echo   1. 打开或重启 Antigravity
echo   2. 在项目右侧边栏 "+" 菜单中点击 "NVM 切换"
echo   3. 或在对话中输入：打开 NVM 版本切换面板
echo   4. 点击面板右上角「独立弹窗」可弹出置顶悬浮小窗
echo.
pause
