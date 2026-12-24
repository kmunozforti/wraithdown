@echo off
setlocal

:: WraithDown v1.0.3 Installer - Creates desktop and Start Menu shortcuts to portable exe
title WraithDown Setup

echo.
echo ========================================
echo   WraithDown Installation
echo   Offline Markdown Studio + Ghostwriter AI
echo ========================================
echo.

set INSTALL_DIR=%LOCALAPPDATA%\WraithDown
set EXE_PATH="C:\Users\kmunozforti\Documents\PhantomDraft\WraithDown.exe"

:: Create installation directory
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"

:: Create desktop shortcut
echo Creating Desktop shortcut...
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut([Environment]::GetFolderPath('Desktop') + '\WraithDown.lnk'); $sc.TargetPath = 'C:\Users\kmunozforti\Documents\PhantomDraft\WraithDown.exe'; $sc.WorkingDirectory = '%INSTALL_DIR%'; $sc.Save()"

:: Create Start Menu shortcut
echo Creating Start Menu entry...
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $sc = $ws.CreateShortcut([Environment]::GetFolderPath('Programs') + '\WraithDown.lnk'); $sc.TargetPath = 'C:\Users\kmunozforti\Documents\PhantomDraft\WraithDown.exe'; $sc.WorkingDirectory = '%INSTALL_DIR%'; $sc.Save()"

echo.
echo ========================================
echo   Installation complete!
echo   Launch WraithDown from Desktop or Start Menu
echo ========================================
echo.
pause
