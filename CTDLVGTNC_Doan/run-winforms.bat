@echo off
echo ========================================
echo   Robust VRPTW - WinForms Application
echo ========================================
echo.
echo Building project...
dotnet build RobustVRPTW.WinForms/RobustVRPTW.WinForms.csproj

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Starting application...
    echo.
    dotnet run --project RobustVRPTW.WinForms/RobustVRPTW.WinForms.csproj
) else (
    echo.
    echo Build failed!
    pause
)
