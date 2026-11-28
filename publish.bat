@echo off
title Publishing Limelight Standalone Executable...
echo ========================================================
echo   Publishing Limelight (Release - Self-Contained x64)
echo ========================================================

:: Close any running instance so binaries are not locked during publish
taskkill /f /im Limelight.exe >nul 2>&1

set "DOTNET_CMD=dotnet"
if exist "%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe" (
    set "DOTNET_CMD=%LOCALAPPDATA%\Microsoft\dotnet\dotnet.exe"
)

"%DOTNET_CMD%" publish -c Release -p:Platform=x64

if %ERRORLEVEL% equ 0 (
    echo.
    echo ========================================================
    echo   BUILD SUCCEEDED!
    echo   Your standalone executable is ready in:
    echo   bin\Release\net8.0-windows10.0.26100.0\win-x64\publish\
    echo ========================================================
    echo.
    explorer "%~dp0bin\Release\net8.0-windows10.0.26100.0\win-x64\publish"
) else (
    echo.
    echo [ERROR] Publish failed with error code %ERRORLEVEL%.
)
pause
