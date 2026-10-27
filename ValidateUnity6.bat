@echo off
setlocal
set "UNITY_EDITOR=D:\softWare\Unity6\Editor\Unity.exe"
if not exist "%UNITY_EDITOR%" exit /b 1
if not exist "%~dp0MigrationReports" mkdir "%~dp0MigrationReports"
start "" /wait "%UNITY_EDITOR%" -batchmode -nographics -quit -accept-apiupdate -projectPath "%~dp0client" -executeMethod Unity6MigrationValidation.Validate -logFile "%~dp0MigrationReports\target-validation.log"
exit /b %ERRORLEVEL%
