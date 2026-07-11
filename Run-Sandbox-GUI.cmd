@echo off
setlocal
set "ROOT=%~dp0"
set "FORK_EXE=%ROOT%dist\gui\MOMI-GML-Fork.exe"

if not exist "%FORK_EXE%" (
  echo Fork GUI is not built. Run Build.cmd first.
  pause
  exit /b 1
)

set "DOTNET_BUNDLE_EXTRACT_BASE_DIR=%ROOT%sandbox\dotnet-bundle"
"%FORK_EXE%" --game-dir "%ROOT%sandbox\game" --mods-dir "%ROOT%sandbox\mods" --config-dir "%ROOT%sandbox\config"
