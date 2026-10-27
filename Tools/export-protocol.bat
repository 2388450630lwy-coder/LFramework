@echo off
chcp 65001 >nul
set "SCRIPT_DIR=%~dp0ProtocolExportTool\"
dotnet "%SCRIPT_DIR%Fantasy.ProtocolExportTool.dll" export --silent --config "%SCRIPT_DIR%ExporterSettings.json"
if errorlevel 1 exit /b 1
echo Protocol export completed.
exit /b 0
