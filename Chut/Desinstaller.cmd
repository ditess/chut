@echo off
setlocal
set "SYS=%SystemRoot%\System32"
"%SYS%\chcp.com" 65001 >nul
title Désinstallation de Chut

set "DEST=%LOCALAPPDATA%\Chut"
set "LNK=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\Chut.lnk"
set "MENU=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Chut.lnk"

if exist "%DEST%\Chut.exe" start "" /wait "%DEST%\Chut.exe" --quitter
if exist "%LNK%" del "%LNK%"
if exist "%MENU%" del "%MENU%"
"%SYS%\reg.exe" delete "HKCU\Software\Chut%CHUT_ESSAI%" /f >nul 2>&1
"%SYS%\reg.exe" delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Chut%CHUT_ESSAI%" /f >nul 2>&1
rem Seulement nos fichiers, et le dossier maj ou Chut deplie ses mises a jour.
if exist "%DEST%\Chut.exe" del "%DEST%\Chut.exe" 2>nul
if exist "%DEST%\Chut.exe" (
  "%SYS%\ping.exe" -n 3 127.0.0.1 >nul
  del "%DEST%\Chut.exe"
)
if exist "%DEST%\journal.txt" del "%DEST%\journal.txt"
if exist "%DEST%\maj" rmdir /s /q "%DEST%\maj"
if exist "%DEST%" rmdir "%DEST%"

if exist "%DEST%\Chut.exe" (
  echo Impossible de supprimer Chut : ferme-le puis relance ce fichier.
) else (
  echo Chut est désinstallé. Pense à retirer le raccourci « Appuyer-pour-rendre-muet » dans Discord.
)
pause
