using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Text.Json;
namespace ChronoDual.Core;

public sealed record CalendarEvent(string Text,string Cat);
public sealed class Preferences
{
    public string Language {get;set;}="fa";
    public string Theme {get;set;}="system";
    public bool SolarPrimary {get;set;}=true;
    public bool PersianDigits {get;set;}=true;
    public bool Startup {get;set;}
}
public sealed class EventStore
{
    public static readonly string[] Categories=["event","birthday","important","reminder"];
    private static readonly JsonSerializerOptions JsonOptions=new(){WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
    public static string Key(CivilDate d)=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
    public static Dictionary<string,List<CalendarEvent>> Parse(string json)
    {
        using var doc=JsonDocument.Parse(json);
        if(doc.RootElement.ValueKind!=JsonValueKind.Object) throw new FormatException("Expected object");
        var result=new Dictionary<string,List<CalendarEvent>>(StringComparer.Ordinal);
        foreach(var prop in doc.RootElement.EnumerateObject())
        {
            if(!CivilDate.TryParseExact(prop.Name,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)||!CalendarEngine.InRange(d)||prop.Value.ValueKind!=JsonValueKind.Array)
                throw new FormatException("Invalid event date or array");
            var list=new List<CalendarEvent>();
            foreach(var item in prop.Value.EnumerateArray())
            {
                if(item.ValueKind!=JsonValueKind.Object||!item.TryGetProperty("text",out var t)||t.ValueKind!=JsonValueKind.String||!item.TryGetProperty("cat",out var c)||c.ValueKind!=JsonValueKind.String) throw new FormatException("Invalid event");
                var text=t.GetString()!; var cat=c.GetString()!;
                if(string.IsNullOrWhiteSpace(text)||text.Length>2000||!Categories.Contains(cat)) throw new FormatException("Invalid event contents");
                list.Add(new(text,cat));
            }
            if(result.ContainsKey(prop.Name)) throw new FormatException("Duplicate date");
            result.Add(prop.Name,list);
        }
        return result;
    }
    public static string Serialize(Dictionary<string,List<CalendarEvent>> data)=>JsonSerializer.Serialize(data,JsonOptions);
    public static Preferences ReadPreferences(string path)
    {
        var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path),JsonOptions)??new();
        if(p.Language!="fa"&&p.Language!="en") p.Language="fa";
        if(p.Theme!="system"&&p.Theme!="light"&&p.Theme!="dark") p.Theme="system";
        return p;
    }
    public static void AtomicWrite(string path,string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try { File.WriteAllText(temp,content,new UTF8Encoding(false)); if(File.Exists(path)) File.Replace(temp,path,null); else File.Move(temp,path); }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }
    public static void SavePreferences(string path,Preferences p)=>AtomicWrite(path,JsonSerializer.Serialize(p,JsonOptions));
    public static string ExportIcs(Dictionary<string,List<CalendarEvent>> events)
    {
        var lines=new List<string>{"BEGIN:VCALENDAR","VERSION:2.0","PRODID:-//ChronoDual//Calendar//EN","CALSCALE:GREGORIAN"};
        string stamp=DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'",CultureInfo.InvariantCulture);
        foreach(var pair in events.OrderBy(x=>x.Key,StringComparer.Ordinal))
        {
            var key=pair.Key; var list=pair.Value;
            var date=CivilDate.ParseExact(key,"yyyy-MM-dd",CultureInfo.InvariantCulture);
            for(int i=0;i<list.Count;i++)
            {
                var e=list[i]; string id=StableHash($"{key}|{i}|{e.Text}|{e.Cat}");
                lines.AddRange(["BEGIN:VEVENT",$"UID:{id}@chronodual.local",$"DTSTAMP:{stamp}","DTSTART;VALUE=DATE:"+date.ToString("yyyyMMdd",CultureInfo.InvariantCulture),"DTEND;VALUE=DATE:"+date.AddDays(1).ToString("yyyyMMdd",CultureInfo.InvariantCulture),"SUMMARY:"+Escape(e.Text),"END:VEVENT"]);
            }
        }
        lines.Add("END:VCALENDAR");
        return string.Join("\r\n",lines.Select(Fold))+"\r\n";
    }
    private static string StableHash(string value)
    { using var sha=System.Security.Cryptography.SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-",""); }
    private static string Escape(string s)=>s.Replace("\\","\\\\").Replace("\r\n","\\n").Replace("\r","\\n").Replace("\n","\\n").Replace(",","\\,").Replace(";","\\;");
    private static string Fold(string s)
    {
        var b=new StringBuilder(); int bytes=0;
        for(int i=0;i<s.Length;) { int len=char.IsHighSurrogate(s[i])&&i+1<s.Length&&char.IsLowSurrogate(s[i+1])?2:1; int n=Encoding.UTF8.GetByteCount(s.Substring(i,len)); if(bytes+n>75){b.Append("\r\n ");bytes=1;} b.Append(s,i,len);bytes+=n;i+=len; }
        return b.ToString();
    }
}
