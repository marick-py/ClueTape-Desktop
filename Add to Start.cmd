@echo off
setlocal
set "RK_APP=%~dp0portable\OrmaLoop.exe"
if not exist "%RK_APP%" (
  echo Extract the entire Windows ZIP, including the portable folder.
  pause
  exit /b 1
)
powershell.exe -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $path=Join-Path ([Environment]::GetFolderPath('Programs')) 'OrmaLoop.lnk'; $shell=New-Object -ComObject WScript.Shell; $link=$shell.CreateShortcut($path); if((Test-Path -LiteralPath $path) -and $link.TargetPath -ne $env:RK_APP){throw 'An OrmaLoop shortcut already points to another folder. Remove the old shortcut before changing folders.'}; $link.TargetPath=$env:RK_APP; $link.WorkingDirectory=Split-Path -Parent $env:RK_APP; $link.Arguments=''; $link.IconLocation=$env:RK_APP+',0'; $link.Description='OrmaLoop - Record, annotate and export clips'; $link.Save(); if($shell.CreateShortcut($path).TargetPath -ne $env:RK_APP){throw 'Shortcut verification failed'}"
if errorlevel 1 (
  echo Could not create the shortcut.
  pause
  exit /b 1
)
echo Press the Windows key and search for OrmaLoop.
pause
exit /b 0
