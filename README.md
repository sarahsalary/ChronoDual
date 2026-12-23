# ChronoDual

<!-- DOWNLOAD-START -->

[![Installer](https://img.shields.io/badge/Download-Installer-blue)](https://github.com/sarahsalary/ChronoDual/releases/download/v0.2.2/ChronoDual-Setup.exe)
[![Portable](https://img.shields.io/badge/Download-Portable-green)](https://github.com/sarahsalary/ChronoDual/releases/download/v0.2.2/ChronoDual-Portable.zip)
[![Release](https://img.shields.io/badge/Release-v0.2.2-orange)](https://github.com/sarahsalary/ChronoDual/releases/tag/v0.2.2)
[![License](https://img.shields.io/badge/License-MIT-blue)](LICENSE)

Windows 11 | Offline | Open Source

<!-- DOWNLOAD-END -->


[فارسی](README.fa.md) · [Install](INSTALL.md) · [Build](BUILD.md) · [Changes](CHANGELOG.md)

A local-first Persian/Gregorian calendar for Windows 11 by Sarah Salary. This **GitHub-ready source snapshot** keeps a single C# WPF app and core targeting both .NET Framework 4.8 (recommended lightweight edition) and .NET 10 (modern option). The original user-built Lightweight Portable passed x64 startup verification; no executable is included in this source ZIP.

- Compact calendar, dual dates, Persian/English UI, light/dark/system themes, configurable digits and optional installed Vazirmatn.
- Notification-area day icon, tooltip, clock, calendar navigation, date conversion/difference and Nowruz countdown.
- Local events/categories, JSON import/export and all-day ICS, optional per-user startup; no Region/time-zone/Explorer modification.
- Events/settings are shared in %LOCALAPPDATA%\ChronoDual across editions; no simultaneous instances. Portable means no installation, not data stored on a USB drive.
- Calendar range Gregorian 1900–2100; selected fixed occasions aren't a complete official holiday calendar; reminder is a category, not an alarm.

## Downloads (manual release)
Lightweight Setup and Portable use the Framework already installed on compatible Windows 11 (x64: 4.8 or newer; ARM64: 4.8.1 recommended/required by installer). No SDK or extra runtime for those users. One AnyCPU payload; native ARM64 behavior remains untested. Measured original Portable: 665,221 bytes (0.634 MiB); payload 1.734 MiB. Setup not built. Cold tray WS 44.56 MiB; warm tray 98.79 MiB and idle after expiry 107.59 MiB, so the warm target remains unmet. Optional .NET 10 modern setup/portable and Lite remain buildable; Lite needs Desktop Runtime 10. See [INSTALL.md](INSTALL.md).

## Development
Existing .NET 10 SDK suffices; NuGet restores reference assemblies and JSON dependencies from the official source in project NuGet.Config. Run `test.cmd`, then `build.cmd`. Complete package build: `package.cmd` (Inno Setup required unless -SkipInstaller). Or manually dispatch Windows build and package on GitHub Actions; optional modern matrix is off by default. No automatic release. See [BUILD.md](BUILD.md).

## Evidence and performance
The user's real Windows 11 x64 v0.2.1 results: both targets passed 5,628 reference rows and 73,414 dates, net48 WPF build succeeded without reported warnings, published folder 1.37 MiB. Cold/Open/Warm/20-cycle working sets were 45.83/95.67/96.08/109.88 MiB; private bytes 36.05/66.98/67.25/77.26 MiB. In v0.2.2 a single hidden popup is retained for up to 120 seconds plus one background timer interval, then closed. Cold start remains lazy; quick reopen avoids repeated WPF window/template construction. WPF/CLR caches may still remain. No proof of a leak. Both v0.2.2 test targets passed; see the full measured resource table and original artifact SHA256. Run measure.cmd after build; optionally measure.cmd -NoReuse to compare immediate release on the same build. [Test report](docs/TEST-REPORT.md).

MIT [LICENSE](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.md) · [Security](SECURITY.md) · [Contributing](CONTRIBUTING.md)

[Release notes](RELEASE-NOTES.md) · [Manual GitHub release](GITHUB-RELEASE.md) · [Evidence](docs/TEST-REPORT.md)

<!-- SCOOP-START -->
## Install via Scoop

Package installation and removal for v0.2.2 passed automated testing on a GitHub-hosted Windows runner.

    scoop bucket add sarahsalary https://github.com/sarahsalary/scoop-bucket
    scoop install sarahsalary/chronodual

[Scoop Bucket](https://github.com/sarahsalary/scoop-bucket) | [CI Tests](https://github.com/sarahsalary/scoop-bucket/actions)
<!-- SCOOP-END -->
