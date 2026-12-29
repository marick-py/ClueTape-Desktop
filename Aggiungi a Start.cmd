@echo off
setlocal
set "RK_APP=%~dp0portable\ReviewKit.exe"
if not exist "%RK_APP%" (
  echo Estrai lo ZIP completo della release Windows, inclusa la cartella portable.
  pause
  exit /b 1
)
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $path=Join-Path ([Environment]::GetFolderPath('Programs')) 'ReviewKit.lnk'; $shell=New-Object -ComObject WScript.Shell; $link=$shell.CreateShortcut($path); if((Test-Path -LiteralPath $path) -and $link.TargetPath -ne $env:RK_APP){throw 'Esiste un altro collegamento ReviewKit in Start. Rimuovilo prima di cambiare cartella.'}; $link.TargetPath=$env:RK_APP; $link.WorkingDirectory=Split-Path -Parent $env:RK_APP; $link.Arguments=''; $link.IconLocation=$env:RK_APP+',0'; $link.Description='ReviewKit - Registra, annota ed esporta clip'; $link.Save(); if($shell.CreateShortcut($path).TargetPath -ne $env:RK_APP){throw 'Verifica collegamento fallita'}"
if errorlevel 1 (
  echo Collegamento non creato.
  pause
  exit /b 1
)
echo Ora premi il tasto Windows e cerca ReviewKit.
pause
exit /b 0
