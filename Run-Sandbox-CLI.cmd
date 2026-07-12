@echo off
setlocal
set "ROOT=%~dp0"
set "APP_EXE=%ROOT%dist\win-x64\cli\MOMI-GML-Edition-cli.exe"

if not exist "%APP_EXE%" (
  echo MOMI - GML Edition CLI is not built. Run Build.cmd first.
  pause
  exit /b 1
)

set "EXIT_ON_COMPLETE=true"
set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%ROOT%sandbox\dotnet-bundle"
"%APP_EXE%" --game-dir "%ROOT%sandbox\game" --mods-dir "%ROOT%sandbox\mods" --config-dir "%ROOT%sandbox\config"
set "RESULT=%ERRORLEVEL%"
echo.
echo Sandbox installer exit code: %RESULT%
pause
exit /b %RESULT%
