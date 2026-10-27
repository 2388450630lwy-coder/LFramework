@echo off
setlocal
cd /d "%~dp0"

set WORKSPACE=%~dp0
set LUBAN_DLL=%WORKSPACE%..\Tools\Luban\Luban.dll
set OUTPUT_CODE=%WORKSPACE%..\..\client\Assets\Scripts\HotPatch\Tables
set OUTPUT_DATA=%WORKSPACE%..\..\client\Assets\GameRes\Table

if not exist "%LUBAN_DLL%" (
  echo [ERROR] Luban.dll not found: %LUBAN_DLL%
  exit /b 1
)

dotnet "%LUBAN_DLL%" ^
  -t client ^
  -c cs-simple-json ^
  -d json ^
  --conf "%WORKSPACE%luban.conf" ^
  -x outputCodeDir="%OUTPUT_CODE%" ^
  -x outputDataDir="%OUTPUT_DATA%"

exit /b %ERRORLEVEL%
