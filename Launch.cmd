@echo off
setlocal
if not exist "%~dp0portable\ClueTape.exe" (
  echo Executable missing. See README.md for build instructions.
  pause
  exit /b 1
)
start "" "%~dp0portable\ClueTape.exe"
