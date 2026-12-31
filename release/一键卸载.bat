@echo off
chcp 65001 >nul
setlocal

set "DST=%USERPROFILE%\.gemini\config\plugins\nvm-switcher"

if not exist "%DST%" (
    echo 未检测到已安装的 nvm-switcher 插件。
    pause
    exit /b 0
)

rmdir /s /q "%DST%"
if errorlevel 1 (
    echo [错误] 卸载失败，请先关闭 Antigravity 后重试。
    pause
    exit /b 1
)

echo [卸载成功] 已移除：%DST%
echo 重启 Antigravity 即可生效。
pause
