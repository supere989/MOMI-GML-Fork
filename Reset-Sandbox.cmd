@echo off
setlocal
set "ROOT=%~dp0"
set "BACKUP=%ROOT%sandbox\game\assets.bak.zip"
set "ACTIVE=%ROOT%sandbox\game\assets.zip"

if not exist "%BACKUP%" (
  echo Sandbox backup not found: %BACKUP%
  pause
  exit /b 1
)

copy /y "%BACKUP%" "%ACTIVE%" >nul
if errorlevel 1 exit /b %errorlevel%
echo Sandbox assets.zip restored from its isolated vanilla backup.
