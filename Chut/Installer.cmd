@echo off
setlocal
rem Chemins complets partout : un faux programme pose dans ce dossier ne peut pas etre lance a la place.
set "SYS=%SystemRoot%\System32"
"%SYS%\chcp.com" 65001 >nul
title Installation de Chut

set "SRC=%~dp0src"
set "DEST=%LOCALAPPDATA%\Chut"
set "NEUF=%DEST%\neuf"
set "EXE=%DEST%\Chut.exe"
set "LNK=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup\Chut.lnk"
set "MENU=%APPDATA%\Microsoft\Windows\Start Menu\Programs\Chut.lnk"
set "NET=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%NET%\csc.exe" set "NET=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
set "CSC=%NET%\csc.exe"
rem --discret : lance par Chut lui-meme pour une mise a jour, sans rien demander. La suite est passee au nouveau Chut.
set "DISCRET="
if "%~1"=="--discret" set "DISCRET=1"

if not exist "%SRC%\Programme.cs" (
  echo Extrais d'abord tout le zip dans un dossier, puis relance Installer.cmd.
  goto echec
)
if not exist "%CSC%" (
  echo Le compilateur .NET Framework 4 de Windows est introuvable sur ce PC.
  goto echec
)

rem On fabrique a cote : si ca rate, la version deja installee reste intacte.
if not exist "%NEUF%" mkdir "%NEUF%"
echo Fabrication de Chut sur ton PC...
"%CSC%" -nologo -codepage:65001 -optimize+ -target:winexe "-lib:%NET%\WPF" -r:UIAutomationClient.dll -r:UIAutomationTypes.dll -r:WindowsBase.dll -r:PresentationCore.dll -r:PresentationFramework.dll -r:System.Xaml.dll -r:System.IO.Compression.dll "-resource:%SRC%\polices.resources,Chut.g.resources" "-win32icon:%SRC%\chut.ico" "-win32manifest:%SRC%\chut.manifest" "-out:%NEUF%\Chut.exe" "%SRC%\*.cs"
if errorlevel 1 (
  rmdir /s /q "%NEUF%"
  goto echec
)

if exist "%EXE%" start "" /wait "%EXE%" --quitter
move /y "%NEUF%\Chut.exe" "%EXE%" >nul 2>&1
if errorlevel 1 (
  "%SYS%\ping.exe" -n 3 127.0.0.1 >nul
  move /y "%NEUF%\Chut.exe" "%EXE%" >nul
)
if exist "%NEUF%\Chut.exe" (
  echo L'ancien Chut est encore ouvert. Ferme-le, puis relance Installer.cmd.
  rmdir /s /q "%NEUF%"
  goto echec
)
rmdir "%NEUF%"

rem Pour une mise a jour, les raccourcis existent deja (ou la personne les a retires expres) : on n'y touche pas.
if not defined DISCRET "%SYS%\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command "$ErrorActionPreference='Stop'; $w=New-Object -ComObject WScript.Shell; $s=$w.CreateShortcut($env:LNK); $s.TargetPath=$env:EXE; $s.Save(); $s=$w.CreateShortcut($env:MENU); $s.TargetPath=$env:EXE; $s.Arguments='--reglages'; $s.Save()"
if errorlevel 1 echo Chut est installé, mais ne se lancera pas tout seul au démarrage de Windows.

if defined DISCRET (
  start "" "%EXE%" %~2
  exit /b 0
)
start "" "%EXE%" --installe
echo.
echo C'est installé. Chut vient de s'ouvrir.
pause
exit /b 0

:echec
echo.
echo L'installation n'a pas abouti.
if not defined DISCRET pause
exit /b 1
