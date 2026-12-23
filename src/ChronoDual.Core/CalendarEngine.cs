using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
namespace ChronoDual.Core;

public readonly record struct PersianDate(int Year, int Month, int Day);
public static class CalendarEngine
{
    // Use BCL PersianCalendar rather than reimplementing the web application's arithmetic.
    [ThreadStatic] private static PersianCalendar? calendar;
    private static PersianCalendar Calendar => calendar ??= new PersianCalendar();
    public static readonly CivilDate Min = new(1900, 1, 1);
    public static readonly CivilDate Max = new(2100, 12, 31);
    public static readonly string[] MonthsFa = ["فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"];
    public static readonly string[] MonthsEn = ["Farvardin","Ordibehesht","Khordad","Tir","Mordad","Shahrivar","Mehr","Aban","Azar","Dey","Bahman","Esfand"];
    public static readonly string[] WeekFa = ["یکشنبه","دوشنبه","سه‌شنبه","چهارشنبه","پنجشنبه","جمعه","شنبه"];
    public static PersianDate ToPersian(CivilDate date)
    {
        var c = Calendar; var dt = date.ToDateTime();
        return new(c.GetYear(dt), c.GetMonth(dt), c.GetDayOfMonth(dt));
    }
    public static CivilDate ToGregorian(PersianDate date)
        => CivilDate.FromDateTime(Calendar.ToDateTime(date.Year,date.Month,date.Day,0,0,0,0));
    public static int MonthLength(int y,int m) => Calendar.GetDaysInMonth(y,m);
    public static string Digits(string s, bool fa) => fa ? string.Concat(s.Select(c => c is >= '0' and <= '9' ? (char)('۰'+c-'0') : c)) : s;
    public static string Latin(string s) => string.Concat(s.Select(c => c is >= '۰' and <= '۹' ? (char)('0'+c-'۰') : c is >= '٠' and <= '٩' ? (char)('0'+c-'٠') : c));
    public static string PersianLabel(CivilDate date,bool fa,bool weekday=true,bool? persianDigits=null)
    {
        var p=ToPersian(date);
        string label=$"{p.Day} {(fa?MonthsFa:MonthsEn)[p.Month-1]} {p.Year}";
        return Digits((weekday?(fa?WeekFa[(int)date.DayOfWeek]:date.DayOfWeek.ToString())+", ":"")+label,persianDigits??fa);
    }
    public static string GregorianLabel(CivilDate date) => date.ToString("dddd, MMMM d, yyyy",CultureInfo.InvariantCulture);
    public static CivilDate MonthStart(CivilDate date,bool solar)
    {
        if (!solar) return new(date.Year,date.Month,1);
        var p=ToPersian(date); return ToGregorian(p with {Day=1});
    }
    public static CivilDate ShiftMonth(CivilDate first,int delta,bool solar)
        => solar ? CivilDate.FromDateTime(Calendar.AddMonths(first.ToDateTime(),delta)) : first.AddMonths(delta);
    public static IEnumerable<CivilDate?> Grid(CivilDate first,bool solar)
    {
        int start=((int)first.DayOfWeek+(solar?1:0))%7;
        int length=solar?MonthLength(ToPersian(first).Year,ToPersian(first).Month):DateTime.DaysInMonth(first.Year,first.Month);
        for(int i=0;i<42;i++) yield return i<start||i>=start+length?null:first.AddDays(i-start);
    }
    public static bool InRange(CivilDate d) => d>=Min&&d<=Max;
    public static bool TryParse(string text,bool solar,out CivilDate date)
    {
        date=default;
        var a=Latin(text).Trim().Replace('-','/').Split('/');
        if(a.Length!=3||!a.All(s=>int.TryParse(s,NumberStyles.None,CultureInfo.InvariantCulture,out _))) return false;
        try {
            int y=int.Parse(a[0],CultureInfo.InvariantCulture),m=int.Parse(a[1],CultureInfo.InvariantCulture),d=int.Parse(a[2],CultureInfo.InvariantCulture);
            date=solar?ToGregorian(new(y,m,d)):new(y,m,d);
            return InRange(date);
        } catch(ArgumentOutOfRangeException) { return false; }
    }
}
