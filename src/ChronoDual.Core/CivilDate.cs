using System;
using System.Globalization;
namespace ChronoDual.Core;

/// <summary>A Gregorian civil day, with no time or time-zone semantics, shared by both runtimes.</summary>
public readonly struct CivilDate : IEquatable<CivilDate>, IComparable<CivilDate>
{
    private readonly DateTime value;
    public CivilDate(int year,int month,int day) { value=new DateTime(year,month,day); }
    private CivilDate(DateTime date) { value=DateTime.SpecifyKind(date.Date,DateTimeKind.Unspecified); }
    public static CivilDate FromDateTime(DateTime date)=>new CivilDate(date);
    public DateTime ToDateTime()=>value;
    public int Year=>value.Year;
    public int Month=>value.Month;
    public int Day=>value.Day;
    public DayOfWeek DayOfWeek=>value.DayOfWeek;
    public int DayNumber=>(int)(value.Ticks/TimeSpan.TicksPerDay);
    public CivilDate AddDays(int days)=>new CivilDate(value.AddDays(days));
    public CivilDate AddMonths(int months)=>new CivilDate(value.AddMonths(months));
    public static bool TryParseExact(string text,string format,IFormatProvider provider,DateTimeStyles styles,out CivilDate date)
    { bool ok=DateTime.TryParseExact(text,format,provider,styles,out var parsed);date=ok?FromDateTime(parsed):default;return ok; }
    public static CivilDate ParseExact(string text,string format,IFormatProvider provider)=>FromDateTime(DateTime.ParseExact(text,format,provider));
    public string ToString(string format,IFormatProvider provider)=>value.ToString(format,provider);
    public override string ToString()=>ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    public int CompareTo(CivilDate other)=>value.CompareTo(other.value);
    public bool Equals(CivilDate other)=>value==other.value;
    public override bool Equals(object? other)=>other is CivilDate d&&Equals(d);
    public override int GetHashCode()=>value.GetHashCode();
    public static bool operator ==(CivilDate a,CivilDate b)=>a.Equals(b);
    public static bool operator !=(CivilDate a,CivilDate b)=>!a.Equals(b);
    public static bool operator <(CivilDate a,CivilDate b)=>a.value<b.value;
    public static bool operator >(CivilDate a,CivilDate b)=>a.value>b.value;
    public static bool operator <=(CivilDate a,CivilDate b)=>a.value<=b.value;
    public static bool operator >=(CivilDate a,CivilDate b)=>a.value>=b.value;
}
