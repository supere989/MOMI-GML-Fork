@echo off
setlocal
set "ROOT=%~dp0"
set "APP_EXE=%ROOT%dist\win-x64\gui\MOMI-GML-Edition.exe"

if not exist "%APP_EXE%" (
  echo MOMI - GML Edition GUI is not built. Run Build.cmd first.
  pause
  exit /b 1
)

set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%ROOT%sandbox\dotnet-bundle"
"%APP_EXE%" --game-dir "%ROOT%sandbox\game" --mods-dir "%ROOT%sandbox\mods" --config-dir "%ROOT%sandbox\config"
