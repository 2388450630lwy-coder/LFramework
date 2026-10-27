@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo [StopServer] 正在停止占用 TCP 20000 的进程 ...

set "FOUND=0"
for /f "tokens=5" %%p in ('netstat -ano ^| findstr /R /C:":20000 .*LISTENING"') do (
    set "FOUND=1"
    echo [StopServer] 结束 PID=%%p
    taskkill /PID %%p /F >nul 2>&1
)

for /f "tokens=2" %%p in ('tasklist /FI "IMAGENAME eq Main.exe" /FO LIST ^| findstr /I "PID:"') do (
    set "FOUND=1"
    echo [StopServer] 结束 Main.exe PID=%%p
    taskkill /PID %%p /F >nul 2>&1
)

if "%FOUND%"=="0" (
    echo [StopServer] 未发现 Gate 相关进程。
) else (
    echo [StopServer] 已尝试停止 Gate 服务器。
)

timeout /t 1 /nobreak >nul
exit /b 0
