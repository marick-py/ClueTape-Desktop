@echo off
setlocal
set "OUT=%TEMP%\OrmaLoop-Check-%RANDOM%-%RANDOM%"
echo Test locale con un video sintetico. Nessuna registrazione.
if not exist "%~dp0portable\OrmaLoop.exe" (
  echo Estrai tutto lo ZIP, inclusa la cartella portable.
  pause
  exit /b 1
)
start "" /wait "%~dp0portable\OrmaLoop.exe" --check "%~dp0samples\test-pattern.mp4" "%OUT%"
set "CODE=%ERRORLEVEL%"
if exist "%OUT%\check.txt" (
  for /f "tokens=2 delims=:" %%C in ('chcp') do set "OLDCP=%%C"
  chcp 65001 >nul
  type "%OUT%\check.txt"
  call chcp %%OLDCP%% >nul
) else (
  echo Avvio fallito. Consulta docs\COLLAUDO.md.
  set "CODE=1"
)
echo.
echo Risultati in "%OUT%"
pause
exit /b %CODE%
