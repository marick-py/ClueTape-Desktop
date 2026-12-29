@echo off
setlocal
if not exist "%~dp0portable\ReviewKit.exe" (
  echo Eseguibile assente. Vedi README.md per compilare il progetto.
  pause
  exit /b 1
)
start "" "%~dp0portable\ReviewKit.exe"
