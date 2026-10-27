@echo off
setlocal
set "UNITY_EDITOR=D:\softWare\Unity6\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" (
    echo Unity 6000.4.2f1 was not found at "%UNITY_EDITOR%".
    exit /b 1
)
start "" "%UNITY_EDITOR%" -projectPath "%~dp0client"
