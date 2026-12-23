# Installation
[فارسی](INSTALL.fa.md) · [Build](BUILD.md)

This ZIP is source only. The original Lightweight Portable was built and smoke-tested on x64; Setup, clean SDK-free and ARM64 tests remain pending. Download only the matching manually released package.

| Package | Compatible Windows 11 | Extra download |
|---|---|---|
| ChronoDual-0.2.2-Lightweight-Setup.exe | x64 .NET Framework ≥4.8; ARM64 ≥4.8.1 | None if compatible |
| ChronoDual-0.2.2-Lightweight-Portable.zip | same; extract entire folder | None if compatible |
| ChronoDual-0.2.2-Setup-win-x64.exe or win-arm64 | modern, self-contained | No separate .NET |
| ChronoDual-0.2.2-Portable-win-x64.zip or win-arm64 | modern, self-contained | No separate .NET |
| ChronoDual-0.2.2-Lite-win-x64.zip or win-arm64 | modern, framework-dependent | .NET 10 Desktop Runtime |
| Source ZIP | Windows 11 development | .NET 10 SDK only for compilation |

Open Settings > System > About > System type. Intel/AMD 64-bit is x64; Windows on ARM is ARM64. Lightweight AnyCPU is intended for both with appropriate Framework; ARM64 execution must be verified before claiming support. Check installed Framework:
```powershell
Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" | Select-Object Release, Version
```
Release ≥528040 indicates 4.8 or newer; ≥533320 indicates 4.8.1 or newer. The installer checks these thresholds and never downloads a runtime. If the Framework is missing, use the [official Framework downloads](https://dotnet.microsoft.com/download/dotnet-framework) or choose a tested modern self-contained build. Keep the existing newer in-place Framework (do not downgrade).

For modern Lite only, use [Microsoft .NET 10 Windows Installer](https://dotnet.microsoft.com/download/dotnet/10.0) > Desktop Runtime > x64/ARM64, or:
```powershell
winget install --id Microsoft.DotNet.DesktopRuntime.10 --exact --source winget --architecture x64
```
Replace x64 for ARM64. Core Runtime alone or ASP.NET Runtime is not sufficient for WPF. SDK is for developers; no need to install it for any compiled edition.

## Use
Verify SHA-256 against the matching trusted SHA256SUMS file (`Get-FileHash -Algorithm SHA256 <download>`). Preview EXEs are unsigned; hashes do not authenticate the publisher; do not disable SmartScreen/Defender. Setup installs per user under %LOCALAPPDATA%\Programs\ChronoDual-Lightweight (modern uses ChronoDual). Desktop shortcut and startup are optional and unchecked. Portable: extract the entire folder, including EXE.config and dependency DLLs. Never copy only EXE. Click tray icon, inspect overflow arrow if hidden. Right-click for Settings/Exit. Optional install [Vazirmatn](https://github.com/rastikerdar/vazirmatn/releases) from official source, restart; fallback fonts work without it. No bundled fonts. 
Back up via Tools > JSON backup before upgrade or switching editions. Exit the running instance via tray. Uninstall from Settings > Apps; saved events/preferences remain. Startup entries pointing at that exact installation are removed. Portable removal: disable startup first, exit, remove program folder. Data shared under %LOCALAPPDATA%\ChronoDual; only delete manually after backing up if wanted. Installer prompts in English.

## Troubleshooting
- Missing runtime: check Framework Release or modern Desktop Runtime as applicable.
- Missing DLL/config: re-extract full ZIP; do not combine payloads. Validate hash.
- Already running: use Tray Exit; no simultaneous editions.
- Tray invisible: check Settings > Personalization > Taskbar > Other system tray icons.
- Startup after moving: toggle in Settings to set new path.
- Invalid events: preserve current data, restore a valid JSON backup.
- NU1100 during build: project NuGet.Config specifies official nuget.org; check internet/proxy and run `dotnet nuget list source` in source folder. Users of compiled editions do not need NuGet.
- For unresolved errors report exact version, architecture, Windows build, package/hash and redacted errors; no personal calendar data.

In v0.2.2 dismissing the popup retains one reusable window temporarily; after about two minutes idle it is released while the tray icon stays active. Use Exit from its menu to terminate the process. No changes to Region or Explorer and no additional font/SDK download for users with compatible Framework.
