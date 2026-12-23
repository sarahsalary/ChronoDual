@echo off
cd /d "%~dp0"
dotnet run --project src\ChronoDual.App\ChronoDual.App.csproj -f net48
exit /b %errorlevel%
