@echo off
title Creating Limelight Desktop Shortcut...
set "TARGET=%~dp0bin\Release\net8.0-windows10.0.26100.0\win-x64\publish\Limelight.exe"
set "ICON=%~dp0bin\Release\net8.0-windows10.0.26100.0\win-x64\publish\Assets\AppIcon.ico"

if not exist "%TARGET%" (
    echo [ERROR] Published executable not found. Running publish.bat first...
    call "%~dp0publish.bat"
)

powershell -NoProfile -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut([System.IO.Path]::Combine([Environment]::GetFolderPath('Desktop'), 'Limelight.lnk')); $s.TargetPath = '%TARGET%'; $s.WorkingDirectory = [System.IO.Path]::GetDirectoryName('%TARGET%'); if (Test-Path '%ICON%') { $s.IconLocation = '%ICON%'; }; $s.Save()"

if %ERRORLEVEL% equ 0 (
    echo.
    echo ========================================================
    echo   Desktop shortcut created successfully!
    echo   You can now launch Limelight directly from your Desktop.
    echo ========================================================
    echo.
) else (
    echo [ERROR] Failed to create desktop shortcut.
)
pause
