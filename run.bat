@echo off
title Launching Limelight...

set "DOTNET_CMD=dotnet"
if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
    set "DOTNET_CMD=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
)

:: Close any currently running instance to unlock files
taskkill /f /im Limelight.exe >nul 2>&1

:: Build latest code changes
echo ========================================================
echo   Building latest changes and launching Limelight...
echo ========================================================
"%DOTNET_CMD%" build -c Debug -p:Platform=x64 --nologo -v q

if %ERRORLEVEL% equ 0 (
    if exist "%~dp0bin\x64\Debug\net8.0-windows10.0.26100.0\win-x64\Limelight.exe" (
        cd /d "%~dp0bin\x64\Debug\net8.0-windows10.0.26100.0\win-x64"
        start "" "Limelight.exe"
        exit /b 0
    )
    if exist "%~dp0bin\Debug\net8.0-windows10.0.26100.0\win-x64\Limelight.exe" (
        cd /d "%~dp0bin\Debug\net8.0-windows10.0.26100.0\win-x64"
        start "" "Limelight.exe"
        exit /b 0
    )
)

:: If build failed or dotnet is unavailable, fall back to published Release executable
if exist "%~dp0bin\Release\net8.0-windows10.0.26100.0\win-x64\publish\Limelight.exe" (
    echo Launching published Release build...
    cd /d "%~dp0bin\Release\net8.0-windows10.0.26100.0\win-x64\publish"
    start "" "Limelight.exe"
    exit /b 0
)

echo.
echo [ERROR] Could not build or launch Limelight.
pause
