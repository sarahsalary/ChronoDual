using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace ChronoDual.Core;
public static class Occasions
{
    // Selected fixed dates migrated from the web edition, not an official annual holiday list.
    private static readonly Dictionary<(int,int),(string Fa,string En)> Items=new()
    {
        [(1,1)]=("آغاز نوروز","Nowruz"),[(1,2)]=("نوروز","Nowruz"),[(1,3)]=("نوروز","Nowruz"),[(1,4)]=("نوروز","Nowruz"),
        [(1,12)]=("روز جمهوری اسلامی","Islamic Republic Day"),[(1,13)]=("روز طبیعت","Nature Day"),
        [(2,12)]=("روز معلم","Teachers' Day"),[(3,14)]=("رحلت امام خمینی","Death of Imam Khomeini"),
        [(3,15)]=("قیام ۱۵ خرداد","15 Khordad commemoration"),[(5,17)]=("روز خبرنگار","Journalists' Day"),
        [(6,5)]=("بزرگداشت زکریای رازی","Razi commemoration"),[(7,16)]=("مهرگان","Mehregan"),
        [(9,30)]=("شب یلدا","Yalda Night"),[(11,22)]=("سالروز انقلاب اسلامی","Revolution anniversary"),
        [(12,5)]=("روز مهندس","Engineers' Day"),[(12,29)]=("ملی شدن صنعت نفت","Oil nationalization")
    };
    public static string? Find(CivilDate date,bool fa)
    {var p=CalendarEngine.ToPersian(date);return Items.TryGetValue((p.Month,p.Day),out var o)?(fa?o.Fa:o.En):null;}
}
