# Build and package
[فارسی](BUILD.fa.md) · [Install](INSTALL.md)

.NET 10 SDK (e.g. 10.0.405) on Windows 11 suffices for both targets; reference assemblies 1.0.3 and JSON packages are restored from official NuGet by NuGet.Config. No Visual Studio or separate Framework developer pack required if NuGet restore succeeds. Framework 4.8+ runtime is required to run net48 tests; on ARM use 4.8.1. Network may be needed only for development. Optional Inno Setup 6.4+ (6/7) compiler for Setup: https://jrsoftware.org/isdl.php; review license. Install SDK only if developing, official [downloads](https://dotnet.microsoft.com/download/dotnet/10.0) or winget install --id Microsoft.DotNet.SDK.10 --exact --source winget --architecture x64 (arm64 on ARM host).

From the extracted folder:
```powershell
.\test.cmd
.\build.cmd
.\publish\lightweight\ChronoDual.exe
```
test.cmd builds/runs net48 tests and runs net10.0 tests; failures stop. build.cmd reruns tests and publishes the lightweight folder. Exit any former ChronoDual process first. Keep entire folder; this is development output, not the distribution.

Build ZIP only (no Inno Setup):
```powershell
.\package.cmd -SkipInstaller
```
For Setup too, install Inno Setup then run ` .\package.cmd ` (optional -IsccPath "C:\Tools\Inno Setup 6\ISCC.exe"). Output dist\lightweight contains the AnyCPU Portable, Setup, BUILD-INFO and SHA256SUMS. The script copies legal files and nuspec for shipped runtime dependencies. If no standalone license exists it accepts only a nuspec expression exactly MIT with nonempty copyright and writes LICENSE-MIT.txt; unknown/missing metadata stops packaging. Individual artifacts >=2 MiB warn; actual sizes are recorded. Original ZIP/payload measured below 2 MiB; each rebuilt artifact must be measured independently. If PowerShell policy blocks a trusted inspected script, use a process-scoped RemoteSigned session if organizational policy permits; do not weaken security for untrusted scripts.

Modern .NET 10 remains available:
```powershell
.\build-modern.cmd win-x64
.\package-modern.cmd -Rid win-x64 -SkipInstaller
# or win-arm64; omit SkipInstaller if compiler is installed
```
Modern outputs dist\win-x64 or dist\win-arm64 include Self-contained Setup/Portable and Desktop Runtime dependent Lite. Runtime packs can be large. Modern 10 and Lightweight share data and single-instance mutex but installers have distinct directories and IDs. Builds are not bitwise reproducible merely from SDK policy.

## GitHub
Upload complete source root including hidden .github (do not upload output directories or credentials). Pull Requests trigger Windows build/tests for both frameworks. Actions > Windows build and package > Run workflow manually packages Lightweight; optionally select build_modern to produce modern x64/ARM64. Workflow runs on Windows Server 2022 x64, not a Windows 11/ARM64 UI test. Artifacts expire in 14 days. They are NOT GitHub Releases. After inspecting actual sizes, hashes, dependency licenses and checklist on clean compatible Windows 11 devices, manually publish if desired. Neither CI nor source contains automatic release/tag/deployment. No signing configured; sign before final checksums if signing later.

## Performance acceptance (no additional tools)
Exit any old instance; run measure.cmd after build.cmd. Review the script and confirm Y to use a process-only execution policy Bypass. This is explicit consent to run the reviewed script, not a change to persistent PowerShell policy. N cancels. MachinePolicy/UserPolicy can still override it; if blocked, ask the administrator rather than changing organization policy. The same confirmation is used by package.cmd and package-modern.cmd. If you prefer your normal policy, run the reviewed .ps1 script directly when permitted.

Default mode: background cold start, 60s settle, 30s sample; open popup; warm tray after 60s; 20 open/dismiss cycles and warm sample; 180s idle plus sample after cache expiry. Keep popup open during the open sample and closed in other phases. Results are saved incrementally in publish/performance-Cached120s.csv. For comparable A/B on the same build, exit via Tray and run measure.cmd -NoReuse (publish/performance-ImmediateClose.csv). Optional -Extended adds another 20 cycles and long idle. Use default 30s for comparison; long sampling intervals can straddle the idle expiry. GDI and USER resource counts are separate from general handles; zero can also indicate a failed native counter. CPU uses frozen counters and actual elapsed time divided by logical CPU count. Do not equate private bytes with physical RAM. No forced GC or artificial working-set trimming. Run on the same display/theme/event dataset; at least three repeats before estimating trends. A single series does not establish a leak or attainment of a memory goal.

Official technical references:
- https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_execution_policies
- https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getguiresources
- https://learn.microsoft.com/windows/win32/api/dwmapi/nf-dwmapi-dwmsetwindowattribute
