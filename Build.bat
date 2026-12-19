@echo off
setlocal
cd /d "%~dp0"

set "GAME_ROOT=..\.."
set "HARMONY_PATH=%GAME_ROOT%\..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"
set "PROJECT=Source\LillySettlementLiquidation.csproj"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] .NET SDK 10 / dotnet was not found.
    exit /b 1
)

if not exist "%GAME_ROOT%\Assembly-CSharp.dll" (
    echo [ERROR] Assembly-CSharp.dll not found: %GAME_ROOT%\Assembly-CSharp.dll
    exit /b 1
)
if not exist "%GAME_ROOT%\UnityStubs.dll" (
    echo [ERROR] UnityStubs.dll not found: %GAME_ROOT%\UnityStubs.dll
    exit /b 1
)
if not exist "%HARMONY_PATH%" (
    echo [ERROR] Harmony 3.0 DLL not found: %HARMONY_PATH%
    exit /b 1
)
if not exist "%PROJECT%" (
    echo [ERROR] Project not found: %PROJECT%
    exit /b 1
)

dotnet build "%PROJECT%" --configuration Release --nologo
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo [OK] Build completed.
exit /b 0
