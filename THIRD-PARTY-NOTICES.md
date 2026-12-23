# Third-party notices
ChronoDual source is MIT (LICENSE). The following dependencies are not copied as binaries into the source archive.

- .NET Framework 4.8 reference assemblies: [Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net48/1.0.3), build-only, not shipped. Framework runtime is a Windows component, not redistributed with Lightweight.
- [System.Text.Json 10.0.16](https://www.nuget.org/packages/System.Text.Json/10.0.16) and transitively resolved packages for net48: Microsoft OSS dependencies; exact versions and license terms are those in restored package metadata. Packaging copies legal files and nuspec for runtime-bearing packages into licenses; if a standalone license is absent, only an exact MIT expression and nonempty nuspec copyright are accepted to generate the full MIT notice. Other missing/unsupported metadata fails closed. Review actual contents and vulnerability advisories before publishing. No package binary included here.
- .NET 10 modern: [licensing information](https://github.com/dotnet/core/blob/main/license-information.md), exact runtime-pack notices copied by modern script.
- Vazirmatn: optional font, SIL OFL 1.1; [license](https://github.com/rastikerdar/vazirmatn/blob/master/OFL.txt), [authors](https://github.com/rastikerdar/vazirmatn/blob/master/AUTHORS.txt). Font NOT bundled; when distributing a future release, retain original OFL and copyright. Segoe UI Variable, Segoe UI and Tahoma come from Windows; do not redistribute proprietary font files.
- Inno Setup: [license](https://github.com/jrsoftware/issrc/blob/main/license.txt); build tool and generated setup engine, check current terms (especially commercial use).
- GitHub Actions: checkout, setup-dotnet, upload-artifact; tooling only, not runtime.
- Original icon and reference fixture from user-supplied ChronoDual project; maintainer should confirm original asset rights.

فارسی: فایل فونت و Runtime ویندوز در سورس حاضر نیست. نسخه سبک هنگام ساخت مجوزهای واقعی کتابخانه‌های JSON و وابستگی‌های آن را جمع می‌کند. نسخه مدرن مجوز Runtime packهای دقیق را جمع می‌کند. در صورت نبود مجوز، انتشار را متوقف کنید. مجوز OFL فونت وزیرمتن و مجوز ابزار Inno Setup از لینک‌های بالا قابل بررسی‌اند.

Observed nine deployed packages, exact versions and additional notices: [inventory](docs/evidence/PACKAGES.md). Actual original ZIP was checked for the nine MIT texts and copyright metadata. No broad license or vulnerability certification is implied.

فارسی: اصلاحیه موفق فقط MIT صریح و copyright معتبر را در نبود فایل مجوز می‌پذیرد. فهرست دقیق نه وابستگی توزیع‌شده در پیوند بالا است.

Historical evidence files are provided in the source repository only, not copied into a rebuilt Portable. / فایل‌های مدرک تاریخی در مخزن سورس هستند و به Portable بازسازی‌شده کپی نمی‌شوند.
