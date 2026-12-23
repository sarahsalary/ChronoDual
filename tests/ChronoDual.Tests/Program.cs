using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ChronoDual.Core;
using System.Text;
static void Check(bool test,string name){if(!test)throw new Exception("FAIL: "+name);}
static void Reject(string json){try{EventStore.Parse(json);}catch(Exception e) when(e is FormatException or System.Text.Json.JsonException){return;}throw new Exception("Invalid backup accepted");}
Check(CalendarEngine.ToGregorian(new(1403,1,1))==new CivilDate(2024,3,20),"Nowruz 1403");
Check(CalendarEngine.ToGregorian(new(1404,1,1))==new CivilDate(2025,3,21),"Nowruz 1404");
Check(CalendarEngine.ToGregorian(new(1399,12,30))==new CivilDate(2021,3,20),"Leap Esfand");
Check(!CalendarEngine.TryParse("1402/12/30",true,out _),"Non-leap Esfand");
Check(!CalendarEngine.TryParse("2025/2/29",false,out _),"Invalid Gregorian");
Check(CalendarEngine.TryParse("۱۴۰۴/۰۱/۰۱",true,out var parsed)&&parsed==new CivilDate(2025,3,21),"Persian digits");
Check(CalendarEngine.TryParse("٢٠٢٥/٠٣/٢١",false,out parsed)&&parsed==new CivilDate(2025,3,21),"Arabic digits");
Check(CivilDate.FromDateTime(new DateTime(2026,3,29,23,59,59))==new CivilDate(2026,3,29),"Civil-day normalization");
Check(new CivilDate(2024,3,1).DayNumber-new CivilDate(2024,2,28).DayNumber==2,"Leap day distance");
Check(new CivilDate(2026,1,1).ToDateTime().Kind==DateTimeKind.Unspecified,"No timezone");
// Cache policy: visible/modal windows never evicted; idle timeout and immediate A/B mode.
Check(!PopupRetention.ShouldRelease(false,false,false,true,TimeSpan.Zero),"No popup");
Check(!PopupRetention.ShouldRelease(true,true,false,true,TimeSpan.FromMinutes(10)),"Visible popup");
Check(!PopupRetention.ShouldRelease(true,false,true,true,TimeSpan.FromMinutes(10)),"Modal popup");
Check(!PopupRetention.ShouldRelease(true,false,false,false,TimeSpan.FromSeconds(119.99)),"Reuse window");
Check(PopupRetention.ShouldRelease(true,false,false,false,TimeSpan.FromSeconds(120)),"Idle boundary");
Check(PopupRetention.ShouldRelease(true,false,false,true,TimeSpan.Zero),"Immediate mode");
int count=0;
for(var d=CalendarEngine.Min;d<=CalendarEngine.Max;d=d.AddDays(1))
{
    var p=CalendarEngine.ToPersian(d);
    Check(CalendarEngine.ToGregorian(p)==d,"Roundtrip "+d);
    foreach(bool solar in new[]{true,false})
    {
        var first=CalendarEngine.MonthStart(d,solar);var grid=CalendarEngine.Grid(first,solar).ToArray();
        Check(grid.Length==42&&grid.Contains(d),"Grid inclusion");Check(grid.First(x=>x!=null)==first,"Grid start");
        Check(Array.IndexOf(grid,(CivilDate?)first)==((int)first.DayOfWeek+(solar?1:0))%7,"Grid alignment");
    }
    count++;
}
int fixtures=0;
foreach(var row in File.ReadLines(Path.Combine(AppContext.BaseDirectory,"web-reference.csv")).Skip(1))
{
    var a=row.Split(',');
    Check(CalendarEngine.TryParse(a[0],false,out var g)&&CalendarEngine.TryParse(a[1],true,out var j)&&g==j,"Web reference "+row);
    fixtures++;
}
Check(fixtures==5628,"Reference row count");
Check(count==73414,"Exhaustive date count");
Console.WriteLine($"PASS: {fixtures} reference dates from the original web engine.");
var events=EventStore.Parse("""{"2025-03-21":[{"text":"<script> & سلام؛ تست, newline\nbackslash\\","cat":"event"}]}""");
Check(EventStore.Parse(EventStore.Serialize(events))["2025-03-21"][0]==events["2025-03-21"][0],"JSON roundtrip");
foreach(var bad in new[]{"null","[]","{\"2025-02-29\":[]}","{\"2025-03-21\":[{\"text\":\"x\",\"cat\":\"bad\"}]}","{\"2025-03-21\":{},\"__proto__\":[]}"})Reject(bad);
Reject("{\"2025-03-21\":[] ,\"2025-03-21\":[]}");
events["2025-03-21"].Add(new(string.Concat(Enumerable.Repeat("آزمون ",100)),"important"));
events["2025-03-21"].Add(new(string.Concat(Enumerable.Repeat("😀",50)),"event"));
var ics=EventStore.ExportIcs(events);
Check(ics.Contains("DTSTART;VALUE=DATE:20250321")&&ics.Contains("DTEND;VALUE=DATE:20250322"),"ICS all day");
Check(ics.Contains("\\,")&&ics.Contains("\\n")&&ics.Contains("\\\\"),"ICS escaped");
Check(ics.Split(new[] { "\r\n" }, StringSplitOptions.None).All(line=>Encoding.UTF8.GetByteCount(line)<=75),"ICS folding");
Check(ics.Replace("\r\n ","").Contains(string.Concat(Enumerable.Repeat("😀",50))),"ICS surrogate pair folding");
var path=Path.Combine(Path.GetTempPath(),"ChronoDual-test-"+Guid.NewGuid().ToString("N"),"data.json");
try{EventStore.AtomicWrite(path,EventStore.Serialize(events));Check(EventStore.Parse(File.ReadAllText(path)).Count==1,"Atomic persistence");EventStore.AtomicWrite(path,"{}");Check(EventStore.Parse(File.ReadAllText(path)).Count==0,"Atomic replacement");}finally{Directory.Delete(Path.GetDirectoryName(path)!,true);}
Console.WriteLine($"PASS: {count:N0} dates; monthly grids, known dates, validation, JSON, ICS, storage.");

Console.WriteLine("PASS: popup retention policy.");
