# ChronoDual Native v0.2.2 Lightweight
[فارسی](RELEASE-NOTES.fa.md)

Suggested GitHub release status: **pre-release**, pending wider Windows validation. Version remains 0.2.2.

- Compact bilingual dual calendar for Windows 11; offline, per-user, no Region/Explorer modifications.
- Lightweight uses .NET Framework 4.8+ already installed on compatible x64 Windows; ARM64 target requires 4.8.1 and remains untested. Users do not need an SDK to run the compiled application.
- Original tested Portable: 665,221 bytes (0.634 MiB); extracted payload 1,818,154 bytes (1.734 MiB). Extract all files, then run ChronoDual.exe. SHA256: `c853e8d1aad0379a728b4d40836b3905729d1729de43018c1f96ca17fd5952dd`.
- On the user's Windows 11 x64 computer, both net48/net10 engine suites passed (5,628 reference dates and 73,414 dates each, plus other checks); net48 WPF build and fresh Portable startup succeeded.
- Cold tray WS 44.56 MiB; open 97.69; warm 98.79; after 20 cycles 105.99; post-cache expiry 107.59. Warm <50 MiB target not met; no leak conclusion. Idle CPU reported 0% in this sequence.
- MIT nuspec fallback integrated; original distributed dependencies/notice files inspected. Final source preserves all application and test files byte-for-byte.

**Pending:** Setup build and install/upgrade/uninstall, ARM64, clean Windows without SDK/modern runtime, modern WPF builds and delivery, full UX/DPI, repeated resource tests, vulnerability review and signing. The original executable is unsigned; hashes verify integrity only. No automatic release. See [test report](docs/TEST-REPORT.md) and [manual release instructions](GITHUB-RELEASE.md) in source.
