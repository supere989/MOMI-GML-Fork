@echo off
setlocal
cd /d "%~dp0upstream"

echo Running MOMI GML Fork tests...
dotnet test ModsOfMistriaInstaller.sln -c Release
if errorlevel 1 exit /b %errorlevel%

echo Publishing experimental GUI...
dotnet publish ModsOfMistriaGUI\ModsOfMistriaGUI.csproj -c Release -r win-x64 --self-contained false -o "%~dp0dist\gui"
if errorlevel 1 exit /b %errorlevel%

echo Publishing experimental CLI...
dotnet publish ModsOfMistriaCommandLine\ModsOfMistriaCommandLine.csproj -c Release -r win-x64 --self-contained false -o "%~dp0dist\cli"
if errorlevel 1 exit /b %errorlevel%

echo.
echo Build complete. Use Run-Sandbox-GUI.cmd or Run-Sandbox-CLI.cmd.
