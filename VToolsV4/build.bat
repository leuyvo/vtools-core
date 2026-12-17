@echo off
REM Build script for VTools Core - multi-version support from a single project.

setlocal EnableDelayedExpansion
cd /d "%~dp0"

set SUPPORTED_VERSIONS=2022 2023 2024 2025 2026 2027

if "%~1"=="" goto :Usage

if /i "%~1"=="all" (
    set SELECTED_VERSIONS=%SUPPORTED_VERSIONS%
) else (
    set SELECTED_VERSIONS=%~1
    set IS_VALID=0
    for %%V in (%SUPPORTED_VERSIONS%) do (
        if "%%V"=="%~1" set IS_VALID=1
    )
    if "!IS_VALID!"=="0" goto :InvalidVersion
)

echo ========================================
echo Building VTools Core
echo Selected versions: %SELECTED_VERSIONS%
echo ========================================
echo.

for %%V in (%SELECTED_VERSIONS%) do (
    call :BuildVersion %%V
    if errorlevel 1 exit /b !errorlevel!
)

echo ========================================
echo Build completed successfully.
echo ========================================
echo.
echo Installation:
for %%V in (%SELECTED_VERSIONS%) do (
    echo   Revit %%V: Copy bin\%%V\Release\* to "%%APPDATA%%\Autodesk\Revit\Addins\%%V\"
)
echo.
pause
endlocal
exit /b 0

:BuildVersion
set VERSION=%~1
echo ========================================
echo Building for Revit %VERSION%...
echo ========================================
dotnet build VToolsV4.csproj --configuration Release --no-incremental /p:RevitVersion=%VERSION%
if errorlevel 1 (
    echo ERROR: Build failed for Revit %VERSION%
    pause
    exit /b %errorlevel%
)

echo [SUCCESS] Revit %VERSION% build completed.
echo.
echo Checking output files...
echo ========================================
dir "bin\%VERSION%\Release\VTools Core" /b
echo ========================================
echo.
exit /b 0

:Usage
echo Usage: build.bat [2022^|2023^|2024^|2025^|2026^|2027^|all]
echo.
echo Examples:
echo   build.bat 2023    - Build for Revit 2023 only
echo   build.bat 2024    - Build for Revit 2024 only
echo   build.bat all     - Build for all versions
echo.
pause
exit /b 1

:InvalidVersion
echo ERROR: Invalid version "%~1"
echo Valid options: 2022, 2023, 2024, 2025, 2026, 2027, all
echo.
pause
exit /b 1
