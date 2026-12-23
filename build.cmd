@echo off
setlocal
cd /d "%~dp0"
call test.cmd
if errorlevel 1 exit /b 1
dotnet publish src\ChronoDual.App\ChronoDual.App.csproj -c Release -f net48 --self-contained false -o publish\lightweight
if errorlevel 1 exit /b 1
echo Built: publish\lightweight\ChronoDual.exe
