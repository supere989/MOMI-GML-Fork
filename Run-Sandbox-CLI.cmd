@echo off
setlocal
set "ROOT=%~dp0"
set "FORK_EXE=%ROOT%dist\cli\MOMI-GML-Fork-cli.exe"

if not exist "%FORK_EXE%" (
  echo Fork CLI is not built. Run Build.cmd first.
  pause
  exit /b 1
)

set "EXIT_ON_COMPLETE=true"
set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%ROOT%sandbox\dotnet-bundle"
"%FORK_EXE%" --game-dir "%ROOT%sandbox\game" --mods-dir "%ROOT%sandbox\mods" --config-dir "%ROOT%sandbox\config"
set "RESULT=%ERRORLEVEL%"
echo.
echo Sandbox installer exit code: %RESULT%
pause
exit /b %RESULT%
