@echo off
setlocal
cd /d "%~dp0"
set "RID=%~1"
if "%RID%"=="" set "RID=win-x64"
if /i not "%RID%"=="win-x64" if /i not "%RID%"=="win-arm64" exit /b 1
dotnet run --project tests\ChronoDual.Tests\ChronoDual.Tests.csproj -c Release -f net10.0
if errorlevel 1 exit /b 1
dotnet publish src\ChronoDual.App\ChronoDual.App.csproj -c Release -f net10.0-windows -r "%RID%" --self-contained true -p:PublishTrimmed=false -o "publish\%RID%"
exit /b %errorlevel%
