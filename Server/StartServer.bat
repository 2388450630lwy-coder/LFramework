@echo off
chcp 65001 >nul
setlocal

set "SERVER_ROOT=%~dp0"
cd /d "%SERVER_ROOT%"

set "MAIN_EXE=Main\bin\Debug\net10.0\Main.exe"

netstat -ano | findstr /R /C:":20000 .*LISTENING" >nul 2>&1
if not errorlevel 1 (
    echo [StartServer] 端口 20000 已被占用，可能已有 Gate 在运行。
    echo [StartServer] 请先运行 StopServer.bat 关闭旧进程，或手动关闭 Gate 控制台窗口。
    pause
    exit /b 1
)

echo [StartServer] 正在编译当前源码 Server.sln ...
dotnet build "%SERVER_ROOT%Server.sln" -c Debug -p:RestoreLockedMode=true
if errorlevel 1 (
    echo [StartServer] 编译失败。
    pause
    exit /b 1
)

if not exist "%MAIN_EXE%" (
    echo [StartServer] 编译完成但仍找不到: %MAIN_EXE%
    pause
    exit /b 1
)

netstat -ano | findstr /R /C:":20000 .*LISTENING" >nul 2>&1
if not errorlevel 1 (
    echo [StartServer] 端口 20000 已被占用，可能已有 Gate 在运行。
    echo [StartServer] 请先运行 StopServer.bat 关闭旧进程，或手动关闭 Gate 控制台窗口。
    pause
    exit /b 1
)

echo [StartServer] 启动 Fantasy Gate（TCP :20000，--m Develop）
echo [StartServer] 工作目录: %SERVER_ROOT%Main\bin\Debug\net10.0
cd /d "%SERVER_ROOT%Main\bin\Debug\net10.0"
Main.exe --m Develop
set "SERVER_EXIT_CODE=%ERRORLEVEL%"

echo.
echo [StartServer] 进程已退出，代码: %SERVER_EXIT_CODE%
pause
exit /b %SERVER_EXIT_CODE%
