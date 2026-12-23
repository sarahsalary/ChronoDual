# Verification report — v0.2.2 — validated Portable / final source
[فارسی](TEST-REPORT.fa.md)

## v0.2.2 Windows results (reported by the user)
Windows 11 x64, Intel Core i5-1135G7, SDK 10.0.405, Desktop Runtime 10.0.16, Framework 4.8.1 (Release 534296). Both net48 and net10.0 engine runs reported PASS: 5,628 reference dates, 73,414 dates, monthly grids, known dates, validation, JSON, ICS, storage and popup retention policy. The net48 WPF build completed without reported errors or warnings; development publish folder measured 1.38 MiB. The net10 WPF release itself was not tested.

| State (Cached120s) | Seconds | WS MiB | Private MiB | CPU % | Handles | Threads | GDI | USER |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Cold Tray |30.01|44.56|36.09|0|305|7|14|12|
| Open |30.01|97.69|68.77|0.0456|516|15|36|32|
| Warm Tray 60s |30|98.79|70.20|0|517|10|36|30|
| After 20 cycles |30.01|105.99|73.72|0.026|509|10|34|31|
| Idle after expiry |30|107.59|75.25|0|493|9|28|24|

CPU is normalized to all logical processors; zero means reported sample value, not permanent zero utilization. Cold WS meets the <50 MiB target in this run; warm and expired idle do not. Handles decreased after expiry (509 to 493; GDI 34 to 28, USER 31 to 24), while WS/private increased. From warm to 20 cycles, WS grew 7.20 MiB and private 3.52 MiB. One sequence cannot prove a leak or its absence. ImmediateClose/extended/repeated samples remain pending. No forced collection or trimming.

## Original Portable evidence
- User ran package.cmd -SkipInstaller after successful MIT metadata patch; PowerShell 5.1 parser returned no errors and both engine test runs passed. Build UTC 2026-12-23T17:40:06.9436177Z.
- ZIP: 665,221 bytes (0.634 MiB); uncompressed distribution: 1,818,154 bytes (1.734 MiB), including documentation and licenses. Both below 2 MiB. The 1.38 MiB development output is a different measurement.
- SHA256: c853e8d1aad0379a728b4d40836b3905729d1729de43018c1f96ca17fd5952dd
- User extracted the Portable into a fresh temporary folder and confirmed the running process came from that folder. This is a startup smoke test on an SDK-equipped x64 machine, not a clean-system or full functional test.
- Independent inspection of the supplied ZIP in the finalization workspace: both manifest hashes matched, all 43 ZIP entries passed CRC; payload sum matched, nine distributed NuGet packages each contain MIT text with nuspec copyright, four include additional notices. See [evidence](evidence/PACKAGES.md), [hashes](evidence/SHA256SUMS-lightweight.txt) and [build info](evidence/BUILD-INFO-lightweight.txt). The ZIP uses Windows path separators; Windows extraction was successful. This is not a signature or security audit.
- This updated source ZIP is separate; future builds include revised documentation and can have different hashes/sizes. Do not apply the historical manifest to a rebuilt ZIP.


## Real evidence (reported by user, not measured here)
Windows 11 x64, Intel i5-1135G7, SDK 10.0.405, Desktop Runtime 10.0.16, Framework Release 534296 (4.8.1).
v0.2.1 built and tested successfully without local patches: 5,628 reference rows and 73,414 dates PASS per target, no reported WPF warnings/errors, publish folder 1.37 MiB (not ZIP/setup size).
| State | Seconds | WS MiB | Private MiB | CPU % | Handles | Threads |
|---|---:|---:|---:|---:|---:|---:|
| Cold Tray |30.01|45.83|36.05|0|305|7|
| Open |30|95.67|66.98|0.0911|474|12|
| Warm Tray |30|96.08|67.25|0|471|8|
| After 20 cycles |30.02|109.88|77.26|0.1887|513|12|

Warm Tray to 20 cycles: +13.80 MiB WS, +10.01 MiB private, +42 handles, +4 threads. Relative increases 14.36%, 14.88% in WS/private, respectively. These are endpoint samples, not allocation stacks or leak proof. No GDI/USER count was measured in this baseline. v0.2.0 WS 114.61 open / 113.70 Tray, 1.37 MiB publish folder; v0.1.1 self-contained folder 171.35 MiB, ZIP 70.43 MiB and Lite folder 0.31 MiB.

## Code audit and decisions
| Source observation in v0.2.1 | v0.2.2 intervention |
|---|---|
| Every reopen creates HWND/Window, visual tree, templates, event editor if expanded, parses event JSON again. | Keep one hidden window for rapid reuse, no repeated initial render/JSON while reused. Close on idle policy (120s plus up to a 30s dispatch tick) or immediate A/B mode. Cold background still skips window construction. |
| App timers already detached on exit; clock stopped when closed. No static window event subscription identified. | Keep one DispatcherTimer; hidden timer date/contrast/expiry only. Explicit dismissal, closing, shutdown and modal guards, same Closed cleanup path; no forced GC. |
| Per-window icon decode, repeated same icon/menu on preference save; GDI code already disposed HICON clone/bitmap/graphics/font. | Frozen shared lazy window icon; update day icon only if digit/contrast changes; menu only if language changes. Dispose previous owned icon/menu and temporary GDI path; no evidence prior GDI leak. |
| Every selection/navigation renders whole view; editor retained while collapsed. | Do not render unchanged tabs; lazy editor release on collapse with draft snapshot; simpler date cell styling and frozen category brushes. Navigation and theme changes still rebuild; monitor before further refactor. |
| Event copy serializes and reparses JSON. | Copy dictionary/list structure before atomic write, retain validation at input/import, immutable event values. |
| WPF/CLR/native graphics caches may remain committed after close; handle counts include file/thread/event resources. | Distinguish GDI/USER counts, record cold/warm/post-expiry/20 and optional 40 cycles, same-build --no-reuse mode, no native memory trimming or GC. |

Tradeoff: warm cache deliberately retains one visual tree and data for rapid reuse; may not improve Warm Tray RAM and may use more than immediate-close mode. Goal of <50 MiB in Tray applies separately to cold, warm and expired idle; only cold achieved in v0.2.1. Setting/tool inputs survive quick reuse but reset on idle eviction, and event draft snapshot is memory-only. External file edits are reloaded when the next window is constructed, not on every cached reopen.

## UI review
Real screenshot shows separated header/clock, tiny secondary numbers, small arrows, flat rectangular border and narrow scrolling area. New layout groups today and clock, larger date pairs, full contrast selected day, explicit LTR Gregorian/RTL Persian navigation, vector chevrons, rounded DWM preference without transparent layered window, native positioning and scroll fallback. DWM may decline rounding on some systems; screenshot validation needed. Vazirmatn remains optional with Windows fallback; no unverified font file shipped.

## New acceptance and limitations
All four compatibility patches and previous tests retained (calendar engine, civil date, occasion code and fixture byte-identical); six pure policy boundary checks added. CI parses scripts with Windows PowerShell 5.1, compiles both targets, packages and checks portable, produces hashes and manual workflow artifacts. Command wrappers request explicit consent for process-only Bypass; no persistent policy change or auto-upgrade. 2 MiB size remains a target; actual installer may exceed it.

This finalization environment has no .NET SDK, Windows WPF, PowerShell or ISCC. No new Windows build was performed here. The reported Windows results and inspected original Portable are documented above. Setup, clean SDK-free Windows, ARM64, full UI/DPI, code signing and CI execution remain pending. No GitHub publication or workflow executed. Build with existing SDK; run measure.cmd, then optionally measure.cmd -NoReuse for comparative diagnosis, and package.cmd -SkipInstaller or manual workflow for full setup.

Completed source checks: baseline source tree exactly matches previous ZIP; XML and YAML parse, 5,628 unchanged CSV rows, inclusive calendar range of 73,414 days independently checked, five original core files byte-identical, all prior test lines preserved, six new policy checks present, wrapper/cleanup/packaging versions checked. These are structural checks, not a C# build.

Historical evidence files are provided in the source repository only, not copied into a rebuilt Portable. / فایل‌های مدرک تاریخی در مخزن سورس هستند و به Portable بازسازی‌شده کپی نمی‌شوند.
