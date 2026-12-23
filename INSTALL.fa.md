# نصب ChronoDual
[English](INSTALL.md) · [راهنمای ساخت](BUILD.fa.md)

این ZIP فقط سورس است. Portable واقعی روی x64 اجرا شده؛ Setup، سیستم پاک بدون SDK و ARM64 هنوز آزموده نشده‌اند. فقط بسته متناسب با سیستم را پس از انتشار دستی دریافت کنید.

| بسته | پیش‌نیاز | دانلود اضافی |
| --- | --- | --- |
| ChronoDual-0.2.2-Lightweight-Setup.exe | ویندوز ۱۱ x64 با Framework 4.8 یا ARM64 با 4.8.1 و بالاتر | ندارد در سیستم سازگار |
| ChronoDual-0.2.2-Lightweight-Portable.zip | مانند Setup؛ کل پوشه استخراج شود | ندارد |
| ChronoDual-0.2.2-Setup-win-x64.exe یا win-arm64 | نسخه مدرن مستقل | ندارد |
| ChronoDual-0.2.2-Portable-win-x64.zip یا win-arm64 | نسخه مدرن مستقل | ندارد |
| ChronoDual-0.2.2-Lite-win-x64.zip یا win-arm64 | نسخه مدرن وابسته | Desktop Runtime 10 |
| ZIP سورس | توسعه‌دهنده | SDK 10 برای کامپایل |

در Settings ← System ← About ← System type معماری را ببینید. Intel/AMD 64-bit یعنی x64؛ Windows on ARM یعنی ARM64. بسته سبک AnyCPU برای هر دو هدف دارد، اما اجرای ARM64 نیازمند آزمون است.
برای بررسی Framework:
```powershell
Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" | Select-Object Release, Version
```
Release از 528040 به بالا یعنی 4.8 یا جدیدتر؛ 533320 به بالا یعنی 4.8.1 یا جدیدتر. نصب‌کننده بررسی می‌کند و چیزی دانلود نمی‌کند. اگر نسخه سازگار ندارید، [Framework رسمی مایکروسافت](https://dotnet.microsoft.com/download/dotnet-framework) یا نسخه مدرن مستقل را انتخاب کنید. نسخه جدیدتر Framework را حذف یا Downgrade نکنید.

برای Lite مدرن فقط [صفحه .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) ← Desktop Runtime ← Windows x64 Installer (یا ARM64)، یا دستور:
```powershell
winget install --id Microsoft.DotNet.DesktopRuntime.10 --exact --source winget --architecture x64
```
برای ARM64 معماری را عوض کنید. .NET Runtime معمولی یا ASP.NET کافی نیست. SDK فقط برای ساخت سورس لازم است.

## استفاده
هش فایل مورد اعتماد را با SHA256SUMS هم‌معماری مقایسه کنید: Get-FileHash -Algorithm SHA256 و مسیر فایل. هش به‌تنهایی اصالت ناشر را تأیید نمی‌کند؛ نسخه پیش‌نمایش امضای دیجیتال ندارد. هشدار امنیتی فایل ناشناس را دور نزنید. نصب‌کننده سبک به‌صورت کاربر جاری در %LOCALAPPDATA%\Programs\ChronoDual-Lightweight نصب می‌شود؛ مدرن در ChronoDual. تیک میانبر دسکتاپ و Startup اختیاری و پیش‌فرض خاموش است. در Portable کل ZIP از جمله DLL و EXE.config را استخراج کنید. از Tray کلیک چپ برای تقویم و راست برای تنظیمات/خروج. اگر آیکون دیده نشد فلش آیکون‌های مخفی را ببینید. فونت [Vazirmatn](https://github.com/rastikerdar/vazirmatn/releases) اختیاری و جداگانه نصب می‌شود؛ برنامه فونت جایگزین دارد.
پیش از ارتقا یا تغییر نسخه از Tools پشتیبان JSON بگیرید. از Tray خارج شوید. در Settings ← Apps برنامه نصب‌شده را حذف کنید؛ داده محلی حفظ می‌شود. در Portable اول Startup را غیرفعال کنید، سپس خارج و پوشه اجرایی را حذف کنید. داده مستقل در %LOCALAPPDATA%\ChronoDual است؛ تنها پس از پشتیبان‌گیری و در صورت تمایل به حذف دائمی، آن را دستی پاک کنید. راهنمای نصب‌کننده انگلیسی است.

## رفع خطا
- خطای Runtime: Framework Release یا Desktop Runtime مناسب نسخه را بررسی کنید.
- خطای DLL/Config: کل ZIP را دوباره استخراج کنید و هش را بسنجید؛ دو نسخه را مخلوط نکنید.
- Already running: از آیکون کنار ساعت Exit کنید؛ اجرای هم‌زمان مجاز نیست.
- آیکون ناپدید: تنظیمات Taskbar ← Other system tray icons.
- Startup بعد از انتقال: از تنظیمات خاموش و دوباره روشن کنید.
- خراب بودن رویدادها: نخست داده قبلی را حفظ و سپس JSON معتبر بازیابی کنید.
- NU1100 هنگام ساخت: NuGet.Config منبع رسمی nuget.org را تعریف کرده؛ اینترنت و Proxy را بررسی کنید. دستور dotnet nuget list source داخل پوشه سورس. کاربر نسخه اجرایی نیاز به NuGet ندارد.
- برای گزارش خطا، معماری، نسخه ویندوز و برنامه، هش و متن خطا بدون اطلاعات شخصی را ارسال کنید.

نسخه ۰٫۲٫۲ بعد از بستن پنجره، برنامه را در Tray نگه می‌دارد؛ یک پنجره برای استفاده مجدد کوتاه‌مدت باقی می‌ماند و پس از حدود دو دقیقه بیکاری آزاد می‌شود. برای توقف کامل گزینه «خروج» را از Tray انتخاب کنید. از تغییر Region یا Explorer خبری نیست. نصب فونت یا SDK برای کاربران Framework سازگار الزامی نیست.
