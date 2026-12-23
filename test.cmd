@echo off
setlocal
cd /d "%~dp0"
dotnet build tests\ChronoDual.Tests\ChronoDual.Tests.csproj -c Release -f net48
if errorlevel 1 exit /b 1
"tests\ChronoDual.Tests\bin\Release\net48\ChronoDual.Tests.exe"
if errorlevel 1 exit /b 1
dotnet run --project tests\ChronoDual.Tests\ChronoDual.Tests.csproj -c Release -f net10.0
exit /b %errorlevel%
