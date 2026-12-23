using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using System.Globalization;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ChronoDual.Core;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace ChronoDual;
public partial class App : Application
{
    private Mutex? mutex;
    private Forms.NotifyIcon? tray;
    private Drawing.Icon? icon;
    private DispatcherTimer? timer;
    private PopupWindow? popup;
    private CivilDate lastDay;
    private bool lastLight, lastHighContrast;
    private PopupState? viewState;
    private long dismissedAt;
    private long hiddenAt;
    private bool immediateClose;
    private string? iconKey;
    private string? menuLanguage;
    private DateTime nextThemeCheckUtc;
    internal bool IsExiting {get;private set;}
    internal void RequestExit(){if(IsExiting)return;IsExiting=true;Shutdown();}
    internal static readonly string DataFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ChronoDual");
    internal static string PrefPath=>Path.Combine(DataFolder,"settings.json");
    internal static string EventPath=>Path.Combine(DataFolder,"events.json");
    internal Preferences Pref {get; private set;}=new();
    internal bool IsFa=>Pref.Language=="fa";
    internal bool Light=>Pref.Theme=="light"||(Pref.Theme=="system"&&SystemLight());
    private static bool SystemLight()
    {
        try { return (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) as int? ?? 1)!=0; }
        catch {return true;}
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        mutex=new Mutex(true,@"Local\ChronoDual.Native",out bool created);
        if(!created){MessageBox.Show("ChronoDual is already running. Check the notification area.","ChronoDual");Shutdown();return;}
        try { if(File.Exists(PrefPath)) Pref=EventStore.ReadPreferences(PrefPath); }
        catch(Exception ex){MessageBox.Show("Settings could not be loaded. Defaults will be used.\n"+ex.Message);}
        immediateClose=e.Args.Contains("--no-reuse");
        Pref.Startup=StartupEnabled();
        tray=new Forms.NotifyIcon{Visible=false};
        tray.MouseClick+=TrayClick;
        lastDay=CivilDate.FromDateTime(DateTime.Today);
        lastHighContrast=SystemParameters.HighContrast;
        RefreshTray();
        tray.Visible=true;
        timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(30)};
        timer.Tick+=TimerTick;
        timer.Start();
        if(!e.Args.Contains("--background")) Open();
    }
    private void TrayClick(object? sender,Forms.MouseEventArgs e)
    {
        if(e.Button==Forms.MouseButtons.Left) Dispatcher.BeginInvoke(new Action(Toggle));
    }
    private void TimerTick(object? sender,EventArgs e)=>RefreshState();
    private void RefreshState(bool opening=false)
    {
        var day=CivilDate.FromDateTime(DateTime.Today);
        var highContrast=SystemParameters.HighContrast;
        if(day!=lastDay){
            var previous=lastDay;lastDay=day;RefreshTray(false);
            if(popup!=null)popup.DayChanged(previous);
            else if(viewState!=null&&viewState.Selected==previous)
                viewState=new PopupState(day,CalendarEngine.MonthStart(day,Pref.SolarPrimary),viewState.Page,viewState.EventsExpanded);
        }
        if(highContrast!=lastHighContrast){lastHighContrast=highContrast;RefreshTray(false);}
        var window=popup;
        if(window==null)return; // No window, no clock or theme polling.
        if(!window.IsVisible){
            var hiddenFor=hiddenAt==0?TimeSpan.Zero:TimeSpan.FromSeconds((Stopwatch.GetTimestamp()-hiddenAt)/(double)Stopwatch.Frequency);
            if(!opening&&PopupRetention.ShouldRelease(true,false,window.IsModal,immediateClose,hiddenFor))
                window.Release();
            return;
        }
        var now=DateTime.UtcNow;
        if(now>=nextThemeCheckUtc&&!window.IsModal){
            nextThemeCheckUtc=now.AddSeconds(15);
            var light=Light;
            if(light!=lastLight||highContrast!=window.HighContrast){lastLight=light;window.ApplyTheme();}
        }
        window.Tick();
    }
    internal void Open()=>OpenPage(null);
    private void OpenPage(string? page)
    {
        if(IsExiting)return;
        RefreshState(opening:true);
        if(popup!=null){
            var cached=popup;
            if(cached.IsModal)return;
            var light=Light;
            if(light!=lastLight||SystemParameters.HighContrast!=cached.HighContrast){lastLight=light;cached.ApplyTheme();}
            nextThemeCheckUtc=DateTime.UtcNow.AddSeconds(15);
            if(page!=null)cached.ShowSettings();
            if(!cached.IsVisible){
                hiddenAt=0;
                cached.PrepareToShow();
                if(timer!=null)timer.Interval=TimeSpan.FromSeconds(1);
                cached.ShowNearPointer();
            }
            cached.Activate();
            return;
        }
        var state=viewState;
        if(page!=null){
            var day=state?.Selected??CivilDate.FromDateTime(DateTime.Today);
            state=new PopupState(day,state?.Month??CalendarEngine.MonthStart(day,Pref.SolarPrimary),page,state?.EventsExpanded??false,state?.Draft);
        }
        lastLight=Light;nextThemeCheckUtc=DateTime.UtcNow.AddSeconds(15);
        var window=new PopupWindow(this,state);
        popup=window;
        MainWindow=window;
        window.Closed+=PopupClosed;
        if(timer!=null)timer.Interval=TimeSpan.FromSeconds(1);
        window.ShowNearPointer();
        if(popup==window)window.Activate();
    }
    internal void PopupHidden(PopupWindow window,bool deactivated)
    {
        if(!ReferenceEquals(popup,window))return;
        hiddenAt=Stopwatch.GetTimestamp();
        if(deactivated)dismissedAt=hiddenAt;
        if(timer!=null)timer.Interval=TimeSpan.FromSeconds(30);
        // Keep exactly one window for short reopen bursts. Release immediately in A/B mode.
        if(immediateClose)Dispatcher.BeginInvoke(new Action(()=>{if(ReferenceEquals(popup,window)&&!window.IsVisible&&!window.IsModal)window.Release();}));
    }
    private void PopupClosed(object? sender,EventArgs e)
    {
        if(sender is not PopupWindow window)return;
        window.Closed-=PopupClosed;
        if(!ReferenceEquals(popup,window))return;
        viewState=window.Snapshot();
        hiddenAt=0;
        popup=null;
        if(ReferenceEquals(MainWindow,window))MainWindow=null;
        if(timer!=null)timer.Interval=TimeSpan.FromSeconds(30);
    }
    private void Toggle()
    {
        if(IsExiting)return;
        if(popup!=null&&popup.IsVisible){if(!popup.IsModal)popup.Dismiss();return;}
        // The click that deactivated a popup must not reopen it immediately.
        if(dismissedAt!=0&&(System.Diagnostics.Stopwatch.GetTimestamp()-dismissedAt)*1000.0/System.Diagnostics.Stopwatch.Frequency<250)return;
        Open();
    }
    internal void RefreshTray(bool rebuildMenu=true)
    {
        if(tray is null)return;
        var date=CivilDate.FromDateTime(DateTime.Today);
        var p=CalendarEngine.ToPersian(date);
        string number=p.Day.ToString(CultureInfo.InvariantCulture);
        if(Pref.PersianDigits)number=CalendarEngine.Digits(number,true);
        var key=number+"|"+SystemParameters.HighContrast;
        if(key!=iconKey){
            var next=MakeIcon(number);
            try{tray.Icon=next;}catch{next.Dispose();throw;}
            icon?.Dispose();icon=next;iconKey=key;
        }
        var text=CalendarEngine.PersianLabel(date,IsFa,false,Pref.PersianDigits)+" | "+date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
        var tooltip=text.Length>63?text.Substring(0,63):text;
        if(tray.Text!=tooltip)tray.Text=tooltip;
        if(!rebuildMenu||menuLanguage==Pref.Language)return;
        var menu=new Forms.ContextMenuStrip{RightToLeft=IsFa?Forms.RightToLeft.Yes:Forms.RightToLeft.No};
        menu.Items.Add(IsFa?"باز کردن تقویم":"Open calendar",null,(_,_)=>Dispatcher.BeginInvoke(new Action(Open)));
        menu.Items.Add(IsFa?"تنظیمات":"Settings",null,(_,_)=>Dispatcher.BeginInvoke(new Action(()=>OpenPage("settings"))));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(IsFa?"خروج":"Exit",null,(_,_)=>Dispatcher.BeginInvoke(new Action(RequestExit)));
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;old?.Dispose();menuLanguage=Pref.Language;
    }
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);
    private static Drawing.Icon MakeIcon(string number)
    {
        using var bitmap=new Drawing.Bitmap(32,32,Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g=Drawing.Graphics.FromImage(bitmap);
        g.SmoothingMode=Drawing.Drawing2D.SmoothingMode.AntiAlias;g.TextRenderingHint=Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        bool contrast=SystemParameters.HighContrast;
        using var brush=new Drawing.SolidBrush(contrast?Drawing.SystemColors.Highlight:Drawing.Color.FromArgb(0,95,184));
        using var shape=new Drawing.Drawing2D.GraphicsPath();
        shape.AddArc(1,1,8,8,180,90);shape.AddArc(23,1,8,8,270,90);
        shape.AddArc(23,23,8,8,0,90);shape.AddArc(1,23,8,8,90,90);shape.CloseFigure();
        g.FillPath(brush,shape);
        using var font=new Drawing.Font("Segoe UI",number.Length==1?27:21,Drawing.FontStyle.Bold,Drawing.GraphicsUnit.Pixel);
        using var fmt=new Drawing.StringFormat{Alignment=Drawing.StringAlignment.Center,LineAlignment=Drawing.StringAlignment.Center};
        using var ink=new Drawing.SolidBrush(contrast?Drawing.SystemColors.HighlightText:Drawing.Color.White);
        g.DrawString(number,font,ink,new Drawing.RectangleF(0,0,32,32),fmt);
        var handle=bitmap.GetHicon();try{using var borrowed=Drawing.Icon.FromHandle(handle);return (Drawing.Icon)borrowed.Clone();}finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
    }
    private static string ExecutablePath()
    { using var process=System.Diagnostics.Process.GetCurrentProcess(); return process.MainModule?.FileName??throw new IOException("Executable path unavailable."); }
    private const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    internal static bool StartupEnabled()
    {
        try {using var key=Registry.CurrentUser.OpenSubKey(RunKey); return key?.GetValue("ChronoDual") is string value&&!string.IsNullOrWhiteSpace(value);}
        catch{return false;}
    }
    internal static void SetStartup(bool enabled)
    {
        using var key=Registry.CurrentUser.CreateSubKey(RunKey,true)??throw new IOException("Cannot open startup registry key.");
        if(enabled){var exe=ExecutablePath();if(string.Equals(Path.GetFileNameWithoutExtension(exe),"dotnet",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Run the apphost EXE first.");key.SetValue("ChronoDual",$"\"{exe}\" --background",RegistryValueKind.String);}
        else key.DeleteValue("ChronoDual",false);
    }
    internal void SaveSettings(Preferences next)
    {
        bool changed=next.Startup!=Pref.Startup||next.Startup;
        string? previous=null;
        if(changed){using var key=Registry.CurrentUser.OpenSubKey(RunKey);previous=key?.GetValue("ChronoDual") as string;SetStartup(next.Startup);}
        try{EventStore.SavePreferences(PrefPath,next);}catch{
            if(changed){using var key=Registry.CurrentUser.CreateSubKey(RunKey,true);if(previous==null)key?.DeleteValue("ChronoDual",false);else key?.SetValue("ChronoDual",previous,RegistryValueKind.String);}
            throw;
        }
        Pref=next;lastLight=Light;RefreshTray();
    }
    protected override void OnExit(ExitEventArgs e)
    {
        IsExiting=true;
        if(timer!=null){timer.Stop();timer.Tick-=TimerTick;timer=null;}
        if(tray!=null){tray.MouseClick-=TrayClick;tray.Visible=false;var menu=tray.ContextMenuStrip;tray.ContextMenuStrip=null;menu?.Dispose();tray.Dispose();tray=null;}
        icon?.Dispose();icon=null;mutex?.Dispose();mutex=null;popup=null;viewState=null;
        base.OnExit(e);
    }
}

// Only scalar view state survives dismissal, never a Window or a control.
internal sealed class PopupState
{
    internal CivilDate Selected {get;}
    internal CivilDate Month {get;}
    internal string Page {get;}
    internal bool EventsExpanded {get;}
    internal EventDraft? Draft {get;}
    internal PopupState(CivilDate selected,CivilDate month,string page,bool expanded,EventDraft? draft=null)
    {Selected=selected;Month=month;Page=page;EventsExpanded=expanded;Draft=draft;}
}

internal sealed class EventDraft
{
    internal string DateKey {get;}
    internal string Text {get;}
    internal int Category {get;}
    internal int Index {get;}
    internal EventDraft(string dateKey,string text,int category,int index)
    {DateKey=dateKey;Text=text;Category=category;Index=index;}
}
