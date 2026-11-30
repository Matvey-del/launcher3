@echo off
setlocal
cd /d "%~dp0"
echo ============================================
echo           DOOMS LAUNCHER BUILD
echo ============================================
where dotnet >nul 2>nul
if errorlevel 1 (
  echo [ERROR] .NET SDK not found.
  echo Install the .NET SDK with WPF support on a Windows build machine.
  echo Then run build.bat again.
  pause
  exit /b 1
)
echo [1/2] Restoring NuGet packages...
dotnet restore DoomsLauncher.csproj
if errorlevel 1 goto failed
echo [2/2] Building Release...
dotnet build DoomsLauncher.csproj -c Release --no-restore
if errorlevel 1 goto failed
echo.
echo BUILD COMPLETE.
echo Output: bin\Release\net48\DoomsLauncher.exe
echo.
pause
exit /b 0
:failed
echo.
echo BUILD FAILED. See errors above.
pause
exit /b 1
