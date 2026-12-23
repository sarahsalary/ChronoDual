using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Markup;
using ChronoDual.Core;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace ChronoDual;
internal sealed class PopupWindow : Window
{
    private readonly App app;
    private Dictionary<string,List<CalendarEvent>> events=new();
    private CivilDate selected=CivilDate.FromDateTime(DateTime.Today), month;
    private StackPanel body=null!;
    private TextBlock? clock;
    private string page="calendar";
    private bool modal, corrupt, eventsExpanded, dayDirty, opening, closing, anchoring, dismissing, releasing;
    internal bool IsModal=>modal;
    internal bool HighContrast {get;private set;}
    private ControlTemplate? buttonTemplate;
    private Forms.Screen? anchorScreen;
    private static readonly FontFamily LatinFont=new("Segoe UI Variable, Segoe UI");
    private static readonly FontFamily PersianFont=new("Vazirmatn, Segoe UI, Tahoma");
    private static readonly Lazy<BitmapImage> WindowIcon=new(()=>{
        var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.UriSource=new Uri("pack://application:,,,/Assets/icon.png");image.EndInit();if(image.CanFreeze)image.Freeze();return image;
    });
    private static readonly Brush BirthdayBrush=B("#A45ED4"), ReminderBrush=B("#B67914");
    private Style? focusStyle;
    private TextBox? eventEntry;
    private ComboBox? eventCategory;
    private ListBox? eventList;
    private EventDraft? draft;
    private CivilDate? pendingPreviousDay;
    private Brush bg=null!,surface=null!,fg=null!,muted=null!,line=null!,accent=null!,accentText=null!,holiday=null!;
    private FontFamily font=null!;
    private bool Fa=>app.IsFa;
    private bool Solar=>app.Pref.SolarPrimary;
    private string T(string fa,string en)=>Fa?fa:en;
    private string N(object n)=>CalendarEngine.Digits(Convert.ToString(n,CultureInfo.InvariantCulture)??"",app.Pref.PersianDigits);
    private static Brush B(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;}
    internal PopupWindow(App app,PopupState? state)
    {
        this.app=app;month=CalendarEngine.MonthStart(selected,Solar);
        if(state!=null){selected=state.Selected;month=state.Month;page=state.Page;eventsExpanded=state.EventsExpanded;draft=state.Draft;}
        Title="ChronoDual";Width=358;SizeToContent=SizeToContent.Height;MaxHeight=650;ResizeMode=ResizeMode.NoResize;
        WindowStyle=WindowStyle.None;ShowInTaskbar=false;Topmost=true;WindowStartupLocation=WindowStartupLocation.Manual;
        UseLayoutRounding=true;SnapsToDevicePixels=true;Focusable=false;
        Icon=WindowIcon.Value;
        try{if(File.Exists(App.EventPath)) events=EventStore.Parse(File.ReadAllText(App.EventPath));}
        catch{corrupt=true;}
        
        SizeChanged+=WindowSizeChanged;
        ApplyTheme();
    }
    internal PopupState Snapshot()
    {
        if(eventEntry!=null&&eventCategory!=null&&eventList!=null)
            draft=new EventDraft(EventStore.Key(selected),eventEntry.Text,eventCategory.SelectedIndex,eventList.SelectedIndex);
        return new PopupState(selected,month,page,eventsExpanded,draft);
    }
    internal void PrepareToShow()
    {
        // Refresh hidden changes before exposing the reused tree.
        if(dayDirty&&page=="calendar"){dayDirty=false;Render();}
        Tick();
    }
    internal void Dismiss()=>Dismiss(false);
    private void Dismiss(bool deactivated)
    {
        if(!IsVisible||modal||dismissing||closing||app.IsExiting)return;
        dismissing=true;
        try{Hide();}finally{dismissing=false;}
        app.PopupHidden(this,deactivated);
    }
    internal void Release()
    {
        if(closing||modal)return;
        releasing=true;
        try{Close();}finally{releasing=false;}
    }
    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if(!opening&&!closing&&!dismissing&&!modal&&IsVisible&&!app.IsExiting)Dismiss(true);
    }
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if(!releasing&&!app.IsExiting){
            e.Cancel=true;
            // Do not call Close recursively from the native Closing callback.
            if(!modal)Dispatcher.BeginInvoke(new Action(Dismiss));
            base.OnClosing(e);return;
        }
        closing=true;base.OnClosing(e);if(e.Cancel)closing=false;
    }
    protected override void OnClosed(EventArgs e)
    {
        closing=true;
        SizeChanged-=WindowSizeChanged;
        base.OnClosed(e); // app captures scalar state before dropping references
        Content=null;clock=null;body=null!;buttonTemplate=null;focusStyle=null;anchorScreen=null;
        events.Clear();eventEntry=null;eventCategory=null;eventList=null;draft=null;
    }
    private void WindowSizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(IsVisible&&!opening&&!closing)Anchor();
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if(!modal&&(e.Key==Key.Escape||(e.SystemKey==Key.F4&&Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)))){
            e.Handled=true;Dismiss();return;
        }
        base.OnPreviewKeyDown(e);
    }
    internal void ShowSettings(){if(page!="settings"){page="settings";Render();}}
    internal void ApplyTheme()
    {
        if(eventEntry!=null&&eventCategory!=null&&eventList!=null)draft=new EventDraft(EventStore.Key(selected),eventEntry.Text,eventCategory.SelectedIndex,eventList.SelectedIndex);
        bool light=app.Light;
        bg=B(light?"#F4F6F9":"#171A21");surface=B(light?"#FFFFFF":"#22262F");fg=B(light?"#182131":"#F3F5F9");
        muted=B(light?"#536174":"#AEBACB");line=B(light?"#D6DEE8":"#3B4350");accent=B(light?"#005FB8":"#78B8FA");
        accentText=B(light?"#FFFFFF":"#14253A");holiday=B(light?"#A52F44":"#FFA0AE");
        HighContrast=SystemParameters.HighContrast;
        if(HighContrast){bg=SystemColors.WindowBrush;surface=SystemColors.WindowBrush;fg=SystemColors.WindowTextBrush;muted=fg;line=fg;accent=SystemColors.HighlightBrush;accentText=SystemColors.HighlightTextBrush;holiday=fg;}
        font=Fa?PersianFont:LatinFont;
        buttonTemplate=null;focusStyle=null;
        Language=XmlLanguage.GetLanguage(Fa?"fa-IR":"en-US");
        Background=bg;Foreground=fg;FontFamily=font;FontSize=14;FlowDirection=Fa?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        Render();
    }
    private TextBlock Text(string text,double size=14,Brush? color=null,bool bold=false)
        =>new(){Text=text,FontSize=size,Foreground=color??fg,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,1,0,1)};
    private TextBlock English(string text,double size=13,Brush? color=null)
    {
        var t=Text(text,size,color);t.FlowDirection=FlowDirection.LeftToRight;t.FontFamily=LatinFont;t.Language=XmlLanguage.GetLanguage("en-US");NumberSubstitution.SetSubstitution(t,NumberSubstitutionMethod.European);t.TextAlignment=Fa?TextAlignment.Right:TextAlignment.Left;return t;
    }
    private Button Btn(string label,Action action,bool primary=false,string? tip=null)
    {
        var b=new Button{Content=label,Padding=new Thickness(8,3,8,3),Margin=new Thickness(1),MinHeight=28,Foreground=primary?accentText:fg,Background=primary?accent:surface,BorderBrush=line,BorderThickness=new Thickness(1),ToolTip=tip??label,FontFamily=font,Cursor=Cursors.Hand};
        if(buttonTemplate==null) {
        var template=new ControlTemplate(typeof(Button));
        var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));border.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});border.SetBinding(Border.BorderBrushProperty,new System.Windows.Data.Binding("BorderBrush"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});border.SetBinding(Border.BorderThicknessProperty,new System.Windows.Data.Binding("BorderThickness"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);presenter.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);presenter.SetBinding(FrameworkElement.MarginProperty,new System.Windows.Data.Binding("Padding"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});border.AppendChild(presenter);template.VisualTree=border;
        var hover=new Trigger{Property=IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(OpacityProperty,.84));template.Triggers.Add(hover);
        var disabled=new Trigger{Property=IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(OpacityProperty,.38));template.Triggers.Add(disabled);
        var pressed=new Trigger{Property=Button.IsPressedProperty,Value=true};pressed.Setters.Add(new Setter(OpacityProperty,.7));template.Triggers.Add(pressed);
        buttonTemplate=template; }
        if(focusStyle==null){
            // A visible, solid outline for keyboard focus instead of the default dotted adorner.
            var outline=new FrameworkElementFactory(typeof(Border));
            outline.SetValue(Border.BorderBrushProperty,accent);
            outline.SetValue(Border.BorderThicknessProperty,new Thickness(2));
            outline.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
            outline.SetValue(FrameworkElement.MarginProperty,new Thickness(-1));
            focusStyle=new Style(typeof(Control));
            focusStyle.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(Control)){VisualTree=outline}));
        }
        b.FocusVisualStyle=focusStyle;b.Template=buttonTemplate;
        AutomationProperties.SetName(b,tip??label);
        b.Click+=(_,_)=>action();return b;
    }
    private WrapPanel Row(params UIElement[] children)
    {var r=new WrapPanel{Orientation=Orientation.Horizontal};foreach(var c in children)r.Children.Add(c);return r;}
    private void Add(UIElement e)=>body.Children.Add(e);
    private void Rule()=>Add(new Border{Height=1,Background=line,Margin=new Thickness(0,5,0,5)});
    private void Render()
    {
        clock=null;eventEntry=null;eventCategory=null;eventList=null;
        if(page=="calendar")dayDirty=false;
        body=new StackPanel{Margin=new Thickness(12,9,12,10)};
        var header=new DockPanel{LastChildFill=true};
        var close=Btn("×",Dismiss,false,T("بستن","Close"));close.Background=Brushes.Transparent;close.BorderThickness=new Thickness(0);
        DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
        var tabs=Row(Btn(T("تقویم","Calendar"),()=>Go("calendar"),page=="calendar"),Btn(T("ابزارها","Tools"),()=>Go("tools"),page=="tools"),Btn(T("تنظیمات","Settings"),()=>Go("settings"),page=="settings"));
        header.Children.Add(tabs);Add(header);Rule();
        if(page=="calendar")RenderCalendar();else if(page=="settings")RenderSettings();else RenderTools();
        var scroll=new ScrollViewer{Content=body,Focusable=false,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,CanContentScroll=false};
        Content=new Border{BorderBrush=line,BorderThickness=new Thickness(1),Background=bg,Child=scroll};
    }
    private void Go(string p){if(page==p)return;page=p;dayDirty=false;Render();}
    private string Category(string c)=>c switch{"birthday"=>T("تولد","Birthday"),"important"=>T("مهم","Important"),"reminder"=>T("یادآور","Reminder"),_=>T("رویداد","Event")};
    private Brush CatColor(string c)=>HighContrast?fg:c switch{"birthday"=>BirthdayBrush,"important"=>holiday,"reminder"=>ReminderBrush,_=>accent};
    private Button ArrowButton(bool right,Action action,string tip)
    {
        var b=Btn("",action,false,tip);b.FlowDirection=FlowDirection.LeftToRight;b.Padding=new Thickness(5);b.Background=Brushes.Transparent;b.BorderBrush=line;
        var path=new System.Windows.Shapes.Path{
            Data=Geometry.Parse(right?"M 4,2 L 9,7 L 4,12":"M 9,2 L 4,7 L 9,12"),
            Stroke=fg,StrokeThickness=1.8,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Width=14,Height=14,Stretch=Stretch.None
        };
        b.Content=path;return b;
    }
    private void RenderCalendar()
    {
        var today=CivilDate.FromDateTime(DateTime.Today);
        var dates=new StackPanel{Margin=new Thickness(2,1,2,4)};
        dates.Children.Add(Text(CalendarEngine.PersianLabel(today,Fa,persianDigits:app.Pref.PersianDigits),19,fg,true));
        dates.Children.Add(English(CalendarEngine.GregorianLabel(today),12,muted));
        clock=English("",16,accent);clock.FontWeight=FontWeights.SemiBold;dates.Children.Add(clock);Add(dates);Tick();
        var nav=new Grid{Margin=new Thickness(0,3,0,2),FlowDirection=FlowDirection.LeftToRight};
        nav.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(34)});
        nav.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        nav.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(34)});
        bool reverse=Solar&&Fa;
        var left=ArrowButton(false,()=>Move(reverse?1:-1),reverse?T("ماه بعد","Next month"):T("ماه قبل","Previous month"));
        var right=ArrowButton(true,()=>Move(reverse?-1:1),reverse?T("ماه قبل","Previous month"):T("ماه بعد","Next month"));
        Grid.SetColumn(left,0);Grid.SetColumn(right,2);nav.Children.Add(left);nav.Children.Add(right);
        var p=CalendarEngine.ToPersian(month);string title=Solar?$"{(Fa?CalendarEngine.MonthsFa:CalendarEngine.MonthsEn)[p.Month-1]} {N(p.Year)}":month.ToString("MMMM yyyy",CultureInfo.InvariantCulture);
        var titleText=Solar?Text(title,16,fg,true):English(title,16,fg);
        titleText.FlowDirection=reverse?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        titleText.TextAlignment=TextAlignment.Center;titleText.VerticalAlignment=VerticalAlignment.Center;
        Grid.SetColumn(titleText,1);nav.Children.Add(titleText);Add(nav);
        var actions=Row(Btn(T("امروز","Today"),()=>Select(CivilDate.FromDateTime(DateTime.Today))),Btn(Solar?T("میلادی","Gregorian"):T("شمسی","Persian"),ToggleCalendar),Btn(T("رفتن به تاریخ","Go to date"),()=>Go("tools")));
        actions.HorizontalAlignment=HorizontalAlignment.Center;Add(actions);
        var cells=CalendarEngine.Grid(month,Solar).ToArray();
        int weeks=(Array.FindLastIndex(cells,c=>c.HasValue)+7)/7;
        var weekHeader=new System.Windows.Controls.Primitives.UniformGrid{Columns=7,Rows=1,FlowDirection=Solar&&Fa?FlowDirection.RightToLeft:FlowDirection.LeftToRight,Height=23,Margin=new Thickness(0,3,0,0)};
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=7,Rows=weeks,FlowDirection=weekHeader.FlowDirection,Margin=new Thickness(0,1,0,0)};
        string[] names=Solar?(Fa?["ش","ی","د","س","چ","پ","ج"]:["Sat","Sun","Mon","Tue","Wed","Thu","Fri"]):["Sun","Mon","Tue","Wed","Thu","Fri","Sat"];
        foreach(var name in names){var t=Solar&&Fa?Text(name,11,muted):English(name,11,muted);t.TextAlignment=TextAlignment.Center;weekHeader.Children.Add(t);}
        Add(weekHeader);
        foreach(var day in cells.Take(weeks*7))
        {
            if(day is null){grid.Children.Add(new Border());continue;}
            var d=day.Value;var j=CalendarEngine.ToPersian(d);
            var main=Text(Solar?N(j.Day):d.Day.ToString(CultureInfo.InvariantCulture),15,d.DayOfWeek==DayOfWeek.Friday?holiday:fg,true);main.FontFamily=Solar?PersianFont:LatinFont;main.FlowDirection=FlowDirection.LeftToRight;main.Language=XmlLanguage.GetLanguage("en-US");NumberSubstitution.SetSubstitution(main,NumberSubstitutionMethod.European);main.TextAlignment=TextAlignment.Center;main.Margin=new Thickness(0);
            var secondary=Text(Solar?$"{d.Month}/{d.Day}":$"{N(j.Month)}/{N(j.Day)}",12,muted);secondary.FontFamily=Solar?LatinFont:PersianFont;secondary.FlowDirection=FlowDirection.LeftToRight;secondary.Language=XmlLanguage.GetLanguage("en-US");NumberSubstitution.SetSubstitution(secondary,NumberSubstitutionMethod.European);secondary.TextAlignment=TextAlignment.Center;secondary.Margin=new Thickness(0);
            var stack=new StackPanel();stack.Children.Add(main);stack.Children.Add(secondary);
            UIElement content=stack;
            if(events.TryGetValue(EventStore.Key(d),out var list)&&list.Count>0){
                var marked=new Grid();marked.Children.Add(stack);
                marked.Children.Add(new System.Windows.Shapes.Ellipse{Width=5,Height=5,Fill=d==selected?accentText:CatColor(list[0].Cat),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,1,1,0)});content=marked;
            }
            var b=Btn("",()=>Select(d),false,CalendarEngine.PersianLabel(d,Fa,persianDigits:app.Pref.PersianDigits)+" | "+CalendarEngine.GregorianLabel(d));b.Content=content;b.Padding=new Thickness(0,1,0,1);b.Margin=new Thickness(1);b.Height=40; b.BorderThickness=new Thickness(0);b.Background=Brushes.Transparent;b.IsEnabled=CalendarEngine.InRange(d);
            if(d==selected){b.Background=accent;b.BorderBrush=accent;b.BorderThickness=new Thickness(1);main.Foreground=accentText;secondary.Foreground=accentText;}if(d==today){b.BorderBrush=accent;b.BorderThickness=new Thickness(1.5);}
            System.Windows.Automation.AutomationProperties.SetName(b,b.ToolTip!.ToString());
            grid.Children.Add(b);
        }
        Add(grid);Rule();
        if(selected!=today){Add(Text(CalendarEngine.PersianLabel(selected,Fa,persianDigits:app.Pref.PersianDigits),14,fg,true));Add(English(CalendarEngine.GregorianLabel(selected),11,muted));}
        var occasion=Occasions.Find(selected,Fa);if(occasion is not null)Add(Text(occasion,12,accent));
        if(corrupt)Add(Text(T("داده رویدادها خراب است. برای جلوگیری از حذف، ابتدا از ابزارها پشتیبان معتبر بازیابی کنید.","Event data is invalid. Restore a valid backup before editing."),12,holiday));
        string key=EventStore.Key(selected);
        var listEvents=events.TryGetValue(key,out var existing)?existing:new List<CalendarEvent>();
        var toggle=new Expander{Header=T("رویدادها","Events")+" ("+N(listEvents.Count)+")",IsExpanded=eventsExpanded,Foreground=fg,Margin=new Thickness(0,3,0,0)};
        // Do not create editor controls until the user actually expands the details.
        if(eventsExpanded)toggle.Content=CreateEventPanel(key,listEvents);
        toggle.Expanded+=(_,_)=>{eventsExpanded=true;if(toggle.Content==null)toggle.Content=CreateEventPanel(key,listEvents);};
        toggle.Collapsed+=(_,_)=>{
            eventsExpanded=false;
            if(eventEntry!=null&&eventCategory!=null&&eventList!=null)
                draft=new EventDraft(key,eventEntry.Text,eventCategory.SelectedIndex,eventList.SelectedIndex);
            toggle.Content=null;eventEntry=null;eventCategory=null;eventList=null;
        };
        Add(toggle);
    }
    private StackPanel CreateEventPanel(string key,List<CalendarEvent> listEvents)
    {
        var eventPanel=new StackPanel();
        var listBox=new ListBox{MaxHeight=100,Background=surface,Foreground=fg,BorderBrush=line,Margin=new Thickness(0,5,0,3)};

        foreach(var ev in listEvents) listBox.Items.Add(Text(Category(ev.Cat)+" · "+ev.Text,13,CatColor(ev.Cat)));
        if(listEvents.Count>0)eventPanel.Children.Add(listBox);else eventPanel.Children.Add(Text(T("رویدادی ثبت نشده است.","No events."),12,muted));
        var entry=new TextBox{MaxLength=2000,MinHeight=34,Padding=new Thickness(7),Background=surface,Foreground=fg,BorderBrush=line,Margin=new Thickness(0,3,0,0)};
        System.Windows.Automation.AutomationProperties.SetName(entry,T("متن رویداد","Event description"));
        eventPanel.Children.Add(entry);
        var cat=new ComboBox{ItemsSource=EventStore.Categories.Select(Category).ToArray(),SelectedIndex=0,MinWidth=95,Margin=new Thickness(2)};
        listBox.SelectionChanged+=(_,_)=>{if(listBox.SelectedIndex>=0){var ev=listEvents[listBox.SelectedIndex];entry.Text=ev.Text;cat.SelectedIndex=Array.IndexOf(EventStore.Categories,ev.Cat);}};
        eventEntry=entry;eventCategory=cat;eventList=listBox;
        if(draft!=null&&draft.DateKey==key){
            if(draft.Index>=0&&draft.Index<listEvents.Count)listBox.SelectedIndex=draft.Index;
            entry.Text=draft.Text;
            if(draft.Category>=0&&draft.Category<EventStore.Categories.Length)cat.SelectedIndex=draft.Category;
        }
        draft=null;
        Action save=()=>{if(corrupt||string.IsNullOrWhiteSpace(entry.Text)||cat.SelectedIndex<0)return;ChangeEvents(copy=>{if(!copy.TryGetValue(key,out var l))copy[key]=l=new();var ev=new CalendarEvent(entry.Text.Trim(),EventStore.Categories[cat.SelectedIndex]);if(listBox.SelectedIndex>=0)l[listBox.SelectedIndex]=ev;else l.Add(ev);});};
        var saveBtn=Btn(T("ذخیره","Save"),save,true);saveBtn.IsEnabled=!corrupt;
        var del=Btn(T("حذف","Delete"),()=>{int i=listBox.SelectedIndex;if(i<0||corrupt)return;if(Confirm(T("رویداد حذف شود؟","Delete selected event?")))ChangeEvents(copy=>{copy[key].RemoveAt(i);if(copy[key].Count==0)copy.Remove(key);});});del.IsEnabled=!corrupt;
        eventPanel.Children.Add(Row(cat,saveBtn,Btn(T("جدید","New"),()=>{listBox.SelectedIndex=-1;entry.Clear();entry.Focus();}),del));
        return eventPanel;
    }
    private void Select(CivilDate d){if(!CalendarEngine.InRange(d))return;draft=null;selected=d;month=CalendarEngine.MonthStart(d,Solar);Render();}
    private void Move(int delta){var next=CalendarEngine.ShiftMonth(month,delta,Solar);var end=CalendarEngine.ShiftMonth(next,1,Solar).AddDays(-1);if(end<CalendarEngine.Min||next>CalendarEngine.Max)return;month=next;Render();}
    private void ToggleCalendar(){var p=CopyPrefs();p.SolarPrimary=!p.SolarPrimary;SavePrefs(p);}
    private Preferences CopyPrefs()=>new(){Language=app.Pref.Language,Theme=app.Pref.Theme,SolarPrimary=Solar,PersianDigits=app.Pref.PersianDigits,Startup=app.Pref.Startup};
    private void SavePrefs(Preferences p){try{app.SaveSettings(p);month=CalendarEngine.MonthStart(selected,Solar);ApplyTheme();}catch(Exception ex){Notice(ex.Message);}}
    private void ChangeEvents(Action<Dictionary<string,List<CalendarEvent>>> edit)
    {try{var copy=events.ToDictionary(pair=>pair.Key,pair=>new List<CalendarEvent>(pair.Value),StringComparer.Ordinal);edit(copy);EventStore.AtomicWrite(App.EventPath,EventStore.Serialize(copy));events=copy;Render();}catch(Exception e){Notice(e.Message);}}
    private bool Confirm(string msg){modal=true;try{return MessageBox.Show(this,msg,"ChronoDual",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes;}finally{modal=false;}}
    private void Notice(string msg){modal=true;try{MessageBox.Show(this,msg,"ChronoDual");}finally{modal=false;}}
    private TextBox Input(string label,string initial=""){Add(Text(label,13,muted));var box=new TextBox{Text=initial,Padding=new Thickness(7),Background=surface,Foreground=fg,BorderBrush=line,MinHeight=34,FlowDirection=FlowDirection.LeftToRight};System.Windows.Automation.AutomationProperties.SetName(box,label);Add(box);return box;}
    private void RenderTools()
    {
        Add(Text(T("تبدیل و انتخاب تاریخ","Convert & jump"),18,fg,true));
        var mode=new ComboBox{ItemsSource=new[]{T("میلادی به شمسی","Gregorian to Persian"),T("شمسی به میلادی","Persian to Gregorian")},SelectedIndex=Solar?1:0,Margin=new Thickness(0,5,0,5)};Add(mode);
        var date=Input(T("تاریخ ورودی (سال/ماه/روز)","Input date (YYYY/MM/DD)"));var output=Text("",14,accent);
        Add(Row(Btn(T("تبدیل","Convert"),()=>{if(CalendarEngine.TryParse(date.Text,mode.SelectedIndex==1,out var d))output.Text=CalendarEngine.PersianLabel(d,Fa,persianDigits:app.Pref.PersianDigits)+"\n"+CalendarEngine.GregorianLabel(d);else output.Text=T("تاریخ نامعتبر یا خارج از محدوده است.","Invalid or out-of-range date.");},true),Btn(T("نمایش در تقویم","Show in calendar"),()=>{if(CalendarEngine.TryParse(date.Text,mode.SelectedIndex==1,out var d)){page="calendar";Select(d);}else output.Text=T("تاریخ نامعتبر است.","Invalid date.");})));Add(output);
        Rule();Add(Text(T("فاصله دو تاریخ میلادی","Date difference (Gregorian)"),16,fg,true));
        var from=Input(T("از","From"),EventStore.Key(selected));var to=Input(T("تا","To"),EventStore.Key(CivilDate.FromDateTime(DateTime.Today)));var diff=Text("",14,accent);
        Add(Btn(T("محاسبه","Calculate"),()=>{diff.Text=CalendarEngine.TryParse(from.Text,false,out var a)&&CalendarEngine.TryParse(to.Text,false,out var b)?N(Math.Abs(a.DayNumber-b.DayNumber))+" "+T("روز","days"):T("تاریخ نامعتبر است.","Invalid date.");}));Add(diff);
        Rule();
        var today=CivilDate.FromDateTime(DateTime.Today);var j=CalendarEngine.ToPersian(today);var nowruz=CalendarEngine.ToGregorian(new(j.Year+1,1,1));
        Add(Text(N(nowruz.DayNumber-today.DayNumber)+" "+T("روز تا نوروز","days until Nowruz"),14,accent));
        Rule();Add(Text(T("مدیریت داده‌ها","Data management"),16,fg,true));
        Add(Row(Btn(T("پشتیبان JSON","JSON backup"),()=>SaveFile(false)),Btn(T("بازیابی JSON","Restore JSON"),Restore),Btn(T("خروجی ICS","Export ICS"),()=>SaveFile(true))));
        Add(Btn(T("کپی تاریخ انتخابی","Copy selected date"),()=>{try{Clipboard.SetText(CalendarEngine.PersianLabel(selected,Fa,persianDigits:app.Pref.PersianDigits)+"\n"+CalendarEngine.GregorianLabel(selected));Notice(T("کپی شد.","Copied."));}catch(Exception e){Notice(e.Message);}}));
    }
    private void SaveFile(bool ics)
    {
        if(corrupt){Notice(T("ابتدا داده‌ها را بازیابی کنید.","Restore valid data first."));return;}
        modal=true;try{var dialog=new SaveFileDialog{FileName=ics?"chronodual-events.ics":"chronodual-backup.json",Filter=ics?"Calendar (*.ics)|*.ics":"JSON (*.json)|*.json"};if(dialog.ShowDialog(this)==true)EventStore.AtomicWrite(dialog.FileName,ics?EventStore.ExportIcs(events):EventStore.Serialize(events));}
        catch(Exception e){Notice(e.Message);}finally{modal=false;}
    }
    private void Restore()
    {
        modal=true;try{var dialog=new OpenFileDialog{Filter="JSON (*.json)|*.json"};if(dialog.ShowDialog(this)!=true)return;if(new FileInfo(dialog.FileName).Length>16*1024*1024)throw new IOException("Backup too large (16 MB).");var data=EventStore.Parse(File.ReadAllText(dialog.FileName));if(MessageBox.Show(this,T("رویدادهای فعلی جایگزین شوند؟","Replace all current events?"),"ChronoDual",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            if(corrupt&&File.Exists(App.EventPath))File.Copy(App.EventPath,App.EventPath+".corrupt-"+Guid.NewGuid().ToString("N"));
            EventStore.AtomicWrite(App.EventPath,EventStore.Serialize(data));events=data;corrupt=false;draft=null;Render();}
        catch(Exception e){Notice(e.Message);}finally{modal=false;}
    }
    private void RenderSettings()
    {
        Add(Text(T("تنظیمات نمایش","Appearance"),19,fg,true));
        Add(Text(T("زبان","Language"),13,muted));var language=new ComboBox{ItemsSource=new[]{"فارسی","English"},SelectedIndex=Fa?0:1,Margin=new Thickness(0,3,0,8)};Add(language);
        Add(Text(T("تم","Theme"),13,muted));var theme=new ComboBox{ItemsSource=new[]{T("مطابق ویندوز","System"),T("روشن","Light"),T("تاریک","Dark")},SelectedIndex=Array.IndexOf(new[]{"system","light","dark"},app.Pref.Theme),Margin=new Thickness(0,3,0,8)};Add(theme);
        var solar=new CheckBox{Content=T("تقویم شمسی به عنوان نمای اصلی","Persian primary calendar"),IsChecked=Solar,Foreground=fg,Margin=new Thickness(0,5,0,5)};Add(solar);
        var digits=new CheckBox{Content=T("ارقام فارسی (تاریخ شمسی و آیکون)","Persian digits (Persian dates and tray)"),IsChecked=app.Pref.PersianDigits,Foreground=fg,Margin=new Thickness(0,5,0,5)};Add(digits);
        var startup=new CheckBox{Content=T("اجرای خودکار هنگام ورود به ویندوز","Start automatically at sign-in"),IsChecked=app.Pref.Startup,Foreground=fg,Margin=new Thickness(0,5,0,5)};Add(startup);
        Add(Btn(T("ذخیره تنظیمات","Save settings"),()=>SavePrefs(new(){Language=language.SelectedIndex==0?"fa":"en",Theme=new[]{"system","light","dark"}[Math.Max(0,theme.SelectedIndex)],SolarPrimary=solar.IsChecked==true,PersianDigits=digits.IsChecked==true,Startup=startup.IsChecked==true}),true));
        Rule();Add(Text(T("داده‌ها فقط در این دستگاه ذخیره می‌شوند. آیکون از طریق تنظیمات نوار وظیفه قابل نمایش است.","Data stays on this device. The icon can be shown via Windows taskbar settings."),13,muted));
        Add(Row(Btn(T("درباره","About"),()=>Notice("ChronoDual "+(typeof(App).Assembly.GetName().Version?.ToString(3)??"0.2.2")+"\nSarah Salary\nMIT\n"+T("تقویم دوگانه آفلاین","Offline dual calendar"))),Btn(T("خروج از برنامه","Exit application"),()=>app.RequestExit())));
    }
    internal void Tick()
    {
        if(!modal&&pendingPreviousDay is CivilDate previous){pendingPreviousDay=null;DayChanged(previous);return;}
        if(!modal&&dayDirty&&page=="calendar"){dayDirty=false;Render();return;}
        if(clock!=null){var value=DateTime.Now.ToString("HH:mm:ss",CultureInfo.InvariantCulture);if(clock.Text!=value)clock.Text=value;}
    }
    internal void DayChanged(CivilDate previous)
    {
        if(modal){pendingPreviousDay??=previous;return;}
        if(selected==previous){draft=null;eventEntry=null;eventCategory=null;eventList=null;selected=CivilDate.FromDateTime(DateTime.Today);month=CalendarEngine.MonthStart(selected,Solar);}
        if(!modal&&IsVisible&&page=="calendar")Render();else dayDirty=true;
    }
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // DWM may decline the request (e.g. VM/high contrast); square border is fallback.
        if(!SystemParameters.HighContrast){
            int round=2;
            try{DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,33,ref round,sizeof(int));}
            catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        }
    }
    [DllImport("user32.dll",SetLastError=true)] private static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    internal void ShowNearPointer()
    {
        opening=true;
        try{
            anchorScreen=Forms.Screen.FromPoint(Forms.Cursor.Position);
            var work=anchorScreen.WorkingArea;
            var hwnd=new WindowInteropHelper(this).EnsureHandle();
            // Move the hidden HWND to the target monitor before measuring in DIPs.
            SetWindowPos(hwnd,IntPtr.Zero,work.Left+8,work.Top+8,0,0,0x0015);
            LimitToWorkArea();
            Show();LimitToWorkArea();UpdateLayout();Anchor();
        }finally{opening=false;}
    }
    private void LimitToWorkArea()
    {
        if(anchorScreen==null)return;
        var work=anchorScreen.WorkingArea;var dpi=VisualTreeHelper.GetDpi(this);
        Width=Math.Min(358,Math.Max(1,work.Width/dpi.DpiScaleX-16));
        MaxHeight=Math.Min(650,Math.Max(1,work.Height/dpi.DpiScaleY-16));
    }
    private void Anchor()
    {
        if(anchorScreen==null||anchoring||closing)return;
        anchoring=true;
        try{
        var work=anchorScreen.WorkingArea;var bounds=anchorScreen.Bounds;
        var dpi=VisualTreeHelper.GetDpi(this);
        int w=(int)Math.Ceiling(ActualWidth*dpi.DpiScaleX),h=(int)Math.Ceiling(ActualHeight*dpi.DpiScaleY);
        int x=work.Right-w-8,y=work.Bottom-h-8;
        if(work.Top>bounds.Top)y=work.Top+8;
        if(work.Left>bounds.Left)x=work.Left+8;
        x=Math.Max(work.Left,x);y=Math.Max(work.Top,y);
        SetWindowPos(new WindowInteropHelper(this).Handle,IntPtr.Zero,x,y,0,0,0x0015);
        }finally{anchoring=false;}
    }
}
