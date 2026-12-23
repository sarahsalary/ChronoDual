# Changelog

## 0.2.2 — Lightweight (GitHub-ready source snapshot)
- Bounded lazy reusable popup, 120s idle expiry, immediate-close A/B mode, modal/close guards and scalar state preservation. Avoid re-render on already active tab, cache icon/brushes, avoid recreating Tray icon/menu when inputs unchanged; dispose owned resources.
- Event editor content released on collapse; preserve event draft in memory; copy event lists rather than JSON round-trip for editing.
- Typography: larger secondary dates, higher-contrast selection, compact navigation with explicit directions, clock grouped with today date; rounded native DWM preference, DPI clamping and high-contrast fallback.
- Measure script with GDI/USER handles, cold/open/warm/20 cycles/long idle, optional 40 cycles, repeatable immediate-close comparison, incremental CSV. Process-only trusted-script consent wrappers.
- net48/net10 retention policy regression, Windows PowerShell 5.1 parser and package path in CI, ZIP validation and test report included.
- User verified both v0.2.2 engine targets, net48 build, 665,221-byte Portable and independent extraction/startup. Integrated tested nuspec MIT/copyright fallback, historical checksums, bilingual release notes and CI artifact verification. Setup, ARM64, SDK-free host, modern WPF delivery and repeated measurements remain pending. No binary included or automatic GitHub release.

## 0.2.1 — Lightweight source candidate
- Integrated the four successful net48 compatibility changes (dictionary insertion, ordered KeyValuePair access, UTF-8 byte count, CRLF Split). Added duplicate-date regression.
- Lazy popup creation and real Close on dismissal; snapshot selection, month, page, expanded state and current event draft; release WPF visual tree and app-owned references; detach timer and Tray handlers on shutdown.
- Slimmer 358 DIP layout, removed repeated today label, transparent calendar cells, keyboard focus outline, explicit Persian/Latin font fallbacks and numeric direction, refreshed high-contrast day icon.
- Reduced background work to 30-second date/contrast check; clock/theme work only with popup. Lazy event editor. Added repeatable cold/warm measurement script with actual elapsed time.
- Portable validation in CI, correct version metadata, payload/file sizes and hashes, 2 MiB warning threshold. No automatic release.
- New builds and performance not measured in this Linux environment; previous Windows evidence in test report.

## 0.2.0 — lightweight source preview
- Shared net48/net10 targets, same validated calendar algorithm and data schema. CivilDate, SHA-256, UTF-8 folding and atomic replacement compatible with both.
- Compact screenshot-driven layout: separate short weekday header, omit trailing empty weeks, shorter cells, collapsible events and distinct Persian/English typography.
- Slower hidden timer, reuse day-calendar instance per thread and button template; anchor popup when size changes; separate DPI manifest and modern entry-point configuration. Performance not measured.
- NuGet.Config scoped to project, Framework reference and JSON dependencies, separate lightweight installer/Portable, preserved modern packaging, optional GitHub matrix and checksums/size report.
- Added civil-date normalization, leap distance, timezone neutrality, surrogate folding and atomic replacement tests while retaining all existing reference rows and exhaustive checks.
- User subsequently compiled/tested locally patched 0.2.0 on both targets and measured 1.37 MiB publish folder; see evidence.

## 0.1.1 — verified by user on Windows 11 x64
- 5,628 reference dates and 73,414 civil date checks passed; Lite WPF build/run and self-contained build succeeded after enabling nuget.org. WFO0003 warning remained.
- Measured Lite folder 0.31 MiB, self-contained folder 171.35 MiB, ZIP 70.43 MiB.
- Bilingual guides, CI, installer source. No verified installer build.

## 0.1.0
- Initial WPF source preview.
