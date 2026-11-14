@echo off
chcp 65001 >nul
setlocal

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0StopServer.ps1" %*
exit /b %ERRORLEVEL%
