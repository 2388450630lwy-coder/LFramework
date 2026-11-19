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
  --validationFailAsError ^
  -x outputCodeDir="%OUTPUT_CODE%" ^
  -x outputDataDir="%OUTPUT_DATA%"

if errorlevel 1 exit /b %ERRORLEVEL%
dotnet "%LUBAN_DLL%" -t server -c cs-dotnet-json -d json --conf "%WORKSPACE%luban.conf" --validationFailAsError -x outputCodeDir="%WORKSPACE%..\..\Server\Entity\Generate\Tables" -x outputDataDir="%WORKSPACE%..\..\Server\Config\Tables"
if errorlevel 1 exit /b %ERRORLEVEL%
dotnet run --file "%WORKSPACE%tools\ValidateBasicTables.cs" -- "%OUTPUT_DATA%"
if errorlevel 1 exit /b %ERRORLEVEL%
dotnet run --file "%WORKSPACE%tools\GenerateErrorCodes.cs" -- "%WORKSPACE%..\.."
if errorlevel 1 exit /b %ERRORLEVEL%
dotnet run --file "%WORKSPACE%tools\SyncExcelDropdowns.cs" -- "%WORKSPACE%Data"
exit /b %ERRORLEVEL%
