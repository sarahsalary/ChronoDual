# ChronoDual

<!-- DOWNLOAD-START -->

[![Installer](https://img.shields.io/badge/Download-Installer-blue)](https://github.com/sarahsalary/ChronoDual/releases/download/v0.2.2/ChronoDual-Setup.exe)
[![Portable](https://img.shields.io/badge/Download-Portable-green)](https://github.com/sarahsalary/ChronoDual/releases/download/v0.2.2/ChronoDual-Portable.zip)
[![Release](https://img.shields.io/badge/Release-v0.2.2-orange)](https://github.com/sarahsalary/ChronoDual/releases/tag/v0.2.2)
[![License](https://img.shields.io/badge/License-MIT-blue)](LICENSE)

Windows 11 | Offline | Open Source

<!-- DOWNLOAD-END -->


[English](README.md) · [نصب](INSTALL.fa.md) · [ساخت](BUILD.fa.md) · [تغییرات](CHANGELOG.md)

ChronoDual تقویم مستقل فارسی و میلادی ویندوز ۱۱ با C# و WPF است. نویسنده: Sarah Salary. این سورس آماده بارگذاری، کد مشترک با دو هدف .NET Framework 4.8 (نسخه سبک پیشنهادی) و .NET 10 (نسخه مدرن اختیاری) دارد. بسته Portable واقعی روی x64 کاربر اجرا شده، اما فایل اجرایی داخل این ZIP سورس نیست.

- نمای فشرده دوگانه، رابط فارسی/انگلیسی، تم روشن/تاریک/سیستم، ارقام اختیاری، فونت Vazirmatn در صورت نصب.
- آیکون روز شمسی کنار ساعت، ساعت محلی، تبدیل و فاصله تاریخ و شمارش تا نوروز.
- مدیریت رویداد و دسته‌بندی، پشتیبان JSON و خروجی ICS، اجرای اختیاری در Startup؛ بدون تغییر Region، Time Zone یا Explorer.
- داده‌ها در %LOCALAPPDATA%\ChronoDual بین دو نسخه مشترک‌اند؛ اجرای هم‌زمان مجاز نیست. Portable یعنی بدون نصب، نه انتقال داده همراه فلش.
- بازه ۱۹۰۰–۲۱۰۰ میلادی؛ مناسبت‌های نمونه، نه تعطیلات کامل رسمی؛ دسته یادآور هنوز اعلان زمان‌بندی‌شده نیست.

## کدام نسخه؟
پس از ساخت و آزمون، Setup و Portable سبک از Framework نصب‌شده ویندوز استفاده می‌کنند: x64 نسخه 4.8 یا بالاتر و ARM64 نسخه 4.8.1 (شرط نصب‌کننده). کاربر سازگار به دانلود SDK یا Runtime جداگانه نیاز ندارد. بسته AnyCPU است و اجرای واقعی ARM64 هنوز آزموده نشده. بسته Portable واقعی ۶۶۵٬۲۲۱ بایت و محتوای استخراج‌شده ۱٫۷۳۴ MiB است. WS سرد ۴۴٫۵۶، گرم ۹۸٫۷۹ و پس از انقضا ۱۰۷٫۵۹ MiB است؛ هدف حافظه گرم محقق نشده. Setup ساخته نشده است. نسخه مدرن .NET 10 حفظ شده؛ Lite آن به Desktop Runtime 10 نیاز دارد. [راهنمای نصب](INSTALL.fa.md).

## ساخت
SDK نصب‌شده 10.0.405 کافی است. فایل NuGet.Config منبع رسمی را در سطح پروژه تعریف می‌کند. ابتدا test.cmd سپس build.cmd؛ برای بسته ZIP/Setup از package.cmd (با Inno Setup یا -SkipInstaller) استفاده کنید. GitHub Actions نیز از طریق Run workflow بسته سبک و در صورت انتخاب، نسخه مدرن را می‌سازد. انتشار خودکار انجام نمی‌شود. [راهنمای ساخت فارسی](BUILD.fa.md).

## شواهد واقعی و مصرف منابع
نسخه ۰٫۲٫۱ در ویندوز ۱۱ x64 کاربر، در هر دو هدف ۵٬۶۲۸ تاریخ مرجع و ۷۳٬۴۱۴ تاریخ PASS شد. ساخت WPF net48 بدون خطا/هشدار گزارش شد و پوشه خروجی ۱٫۳۷ MiB بود. Working Set سرد/باز/گرم/پس از ۲۰ چرخه به‌ترتیب ۴۵٫۸۳/۹۵٫۶۷/۹۶٫۰۸/۱۰۹٫۸۸ MiB و Private Bytes برابر ۳۶٫۰۵/۶۶٫۹۸/۶۷٫۲۵/۷۷٫۲۶ بود. در ۰٫۲٫۲، یک پنجره برای بازکردن مجدد سریع تا ۱۲۰ ثانیه به‌علاوه حداکثر یک بازه تایمر پس‌زمینه در حافظه نگه داشته می‌شود، سپس Close می‌شود. در اجرای پس‌زمینه قبل از اولین استفاده، پنجره ساخته نمی‌شود. هدف جلوگیری از تخصیص مکرر پنجره و کاهش روند افزایش منابع است؛ نه ادعای حل قطعی نشت حافظه. پس از ساخت measure.cmd و در صورت نیاز measure.cmd -NoReuse برای مقایسه بستن فوری روی همین نسخه اجرا شود. [گزارش آزمون](docs/TEST-REPORT.fa.md).

[یادداشت انتشار](RELEASE-NOTES.fa.md) · [انتشار دستی GitHub](GITHUB-RELEASE.fa.md) · [گزارش آزمون](docs/TEST-REPORT.fa.md)

<!-- SCOOP-START -->
## نصب از طریق Scoop

نصب و حذف بسته نسخه 0.2.2 در محیط Windows متعلق به GitHub Actions با موفقیت آزمایش شده است.

    scoop bucket add sarahsalary https://github.com/sarahsalary/scoop-bucket
    scoop install sarahsalary/chronodual

[Scoop Bucket](https://github.com/sarahsalary/scoop-bucket) | [CI Tests](https://github.com/sarahsalary/scoop-bucket/actions)
<!-- SCOOP-END -->
