@echo off
setlocal
cd /d "%~dp0"
echo This runs the local ChronoDual script in a new PowerShell process.
echo Continue only if you have reviewed and trust the source.
echo No persistent execution policy setting will be changed.
choice /C YN /N /M "Run this trusted script with process-only execution policy Bypass? [Y/N] "
if not "%errorlevel%"=="1" exit /b 1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Package.Modern.ps1" %*
exit /b %errorlevel%
