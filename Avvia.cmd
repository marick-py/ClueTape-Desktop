@echo off
setlocal
if not exist "%~dp0portable\OrmaLoop.exe" (
  echo Eseguibile assente. Vedi README.md per compilare il progetto.
  pause
  exit /b 1
)
start "" "%~dp0portable\OrmaLoop.exe"
