@echo off
setlocal
set "OUT=%TEMP%\ClueTape-Check-%RANDOM%-%RANDOM%"
echo Checking the bundled sample locally. No recording will start.
if not exist "%~dp0portable\ClueTape.exe" (
  echo Extract the entire ZIP, including the portable folder.
  pause
  exit /b 1
)
start "" /wait "%~dp0portable\ClueTape.exe" --check "%~dp0samples\test-pattern.mp4" "%OUT%"
set "CODE=%ERRORLEVEL%"
if exist "%OUT%\check.txt" (
  for /f "tokens=2 delims=:" %%C in ('chcp') do set "OLDCP=%%C"
  chcp 65001 >nul
  type "%OUT%\check.txt"
  call chcp %%OLDCP%% >nul
) else (
  echo Launch failed. See docs\TESTING.md.
  set "CODE=1"
)
echo.
echo Results in "%OUT%"
pause
exit /b %CODE%
