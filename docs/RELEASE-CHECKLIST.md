# Release checklist / چک‌لیست انتشار
## Completed with evidence / انجام‌شده
- [x] Windows 11 x64 user: 5,628 reference dates, 73,414 dates and other engine checks passed on net48 and net10.0.
- [x] net48 WPF build without reported errors/warnings; 1.38 MiB development folder.
- [x] PowerShell 5.1 parser accepted the MIT nuspec patch; package.cmd -SkipInstaller succeeded.
- [x] Original Portable (665,221 bytes) extracted independently and launched by user; source workspace independently checked SHA256, CRC, payload and licenses.
- [x] Cached120s cold/open/warm/20 cycles/post-expiry samples recorded; cold goal met, warm target unmet.
- [x] Source version 0.2.2 retained; application, test code and reference fixture unchanged.
## Remaining / انجام‌نشده
- [ ] Run updated source workflow and local rebuild if desired; record new artifact hashes/sizes. Run dependency vulnerability review.
- [ ] Build/test modern WPF x64 and ARM64, self-contained and Lite; check WFO0003, actual runtime dependencies.
- [ ] Compile both Inno recipes; test per-user install, upgrade, startup opt-in/out (including existing path), uninstall, data retention and Framework/architecture guards. Verify setup size and signing status.
- [ ] Clean x64 Windows with compatible Framework and no SDK/modern runtime: offline Portable and Setup.
- [ ] Windows 11 ARM64 Framework 4.8.1: actual native execution and installer behavior.
- [ ] DPI 100/125/150/200%, multi-monitor, themes, RTL/LTR, keyboard, date rollover, sleep/resume, event CRUD and backup/restore, malformed JSON, ICS, startup, region unchanged, popup/modal and explicit Exit.
- [ ] Cached120s vs NoReuse, repeated runs and 40 cycles, GDI/USER/handles/threads and memory; no artificial trimming or forced GC.
- [ ] CMD consent cancellation and organizational PowerShell policy; independent hash for each new artifact.
- [ ] Review asset rights, license terms and code signing status; label unsigned preview. Manually publish only after maintainer review. No automatic GitHub release.
