using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using static Prefs;

sealed partial class SetupWindow {
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    readonly StackPanel connections=new();
    readonly Forms.NotifyIcon tray=new();
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly DispatcherTimer pulse=new(){Interval=TimeSpan.FromMilliseconds(400)};
    readonly Dictionary<int,Button> places=new();
    readonly EventWaitHandle wake;
    System.Drawing.Icon? restIcon,litIcon;
    TextBlock? pageName,headline;
    Loop? orb;
    Action<bool>? railLight;
    bool? touring;
    bool working;
    int page;
    bool quit;
    WindowState? beforeFull;
    static bool Dark=>Prefs.Current.Theme==2||Prefs.Current.Theme==0&&
        Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is 0;
    static string Dashboard=>T("Dashboard","لوحة التحكم");
    static string Settings=>T("Settings","الإعدادات");
    static string History=>T("Activity","النشاط");
    static string PauseAll=>T("Pause all","إيقاف مؤقت للكل");
    static string StopAll=>T("Stop all","إيقاف الكل");
    static string CheckUpdate=>T("Check for updates","فحص التحديثات");
    static string QuickName=>T("Quick task","مهمة سريعة");
    static string LocalName=>T("Local agents","مساعدون محليون");
    public SetupWindow(bool quiet){
        var id=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
        wake=new(false,EventResetMode.AutoReset,@"Local\Omvia.Home."+id,out bool first);
        if(!first){wake.Set();Loaded+=(_,_)=>Close();return;}
        var area=SystemParameters.WorkArea;
        Title="Omvia";MinWidth=Math.Min(520,area.Width);MinHeight=Math.Min(320,area.Height);
        Width=Math.Min(1060,area.Width);Height=Math.Min(740,area.Height);
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        scroll.Content=body;
        restIcon=TrayIcon(false);litIcon=TrayIcon(true);
        tray.Icon=restIcon;
        tray.Text="Omvia 3.0.0 Beta 3";tray.DoubleClick+=(_,_)=>OpenPage(3);
        ApplyTheme();
        RefreshTray();tray.Visible=true;
        KeyDown+=(_,e)=>{
            if(e.Key==Key.F11){e.Handled=true;if(!e.IsRepeat)ToggleFullScreen();}
            // Esc stays unhandled so the emergency stop still sees it.
            else if(e.Key==Key.Escape&&beforeFull!=null)ToggleFullScreen();
        };
        Loaded+=(_,_)=>{
            if(quiet&&Prefs.Current.Ready)Hide();
            _=Run("status");
            try{Activity.Read();}catch(Exception e){CrashLog.Write("retention",e);}
        };
        pulse.Tick+=(_,_)=>{
            if(wake.WaitOne(0))OpenPage(Prefs.Current.Ready?3:0);
            bool now=Signals.Active();
            if(now!=working){working=now;ShowWork();}
        };
        pulse.Start();
        var prune=new DispatcherTimer{Interval=TimeSpan.FromHours(1)};
        prune.Tick+=(_,_)=>{try{Activity.Read();}catch(Exception e){CrashLog.Write("retention",e);}};
        prune.Start();
        Closed+=(_,_)=>prune.Stop();
        Closing+=(_,e)=>{
            if(quit)return;
            if(Prefs.Current.Ready||busy){e.Cancel=true;Hide();}
        };
        Closed+=(_,_)=>{
            pulse.Stop();wake.Dispose();tray.Visible=false;tray.ContextMenuStrip?.Dispose();tray.Dispose();
            restIcon?.Dispose();litIcon?.Dispose();
        };
    }
    static System.Drawing.Icon TrayIcon(bool active){
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Brand.Mark(active,32)));
        using var stream=new MemoryStream();
        encoder.Save(stream);stream.Position=0;
        using var bitmap=new System.Drawing.Bitmap(stream);
        nint handle=bitmap.GetHicon();
        try{return (System.Drawing.Icon)System.Drawing.Icon.FromHandle(handle).Clone();}
        finally{DestroyIcon(handle);}
    }
    // The pearl means one thing everywhere: a request is open right now.
    void ShowWork(){
        railLight?.Invoke(working);
        if(orb!=null)orb.Active=working;
        if(headline!=null)headline.Text=working?T("Working now","يعمل الآن"):T("Ready when you are","جاهز عندما تكون مستعدًا");
        tray.Icon=working?litIcon:restIcon;
    }
    void ApplyTheme(){
        var p=Prefs.Current;
        Brand.Dress(this,Dark);Brand.Refresh();
        var direction=p.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        if(FlowDirection!=direction)
            feedback.Text=T("Checking local connections…","جارٍ فحص الاتصالات المحلية…");
        FlowDirection=direction;
        body.Children.Clear();connections.Children.Clear();
        Connections(connections);
        touring=null;
        Render(p.Ready?Math.Max(page,3):page<3?page:0);
    }
    void OpenPage(int n){
        Show();if(WindowState==WindowState.Minimized)SystemCommands.RestoreWindow(this);
        Activate();Render(n);
    }
    void ToggleFullScreen(){
        var old=beforeFull;beforeFull=old==null?WindowState:null;
        // Windows only recalculates taskbar coverage when maximizing from normal.
        WindowState=WindowState.Normal;
        WindowStyle=old==null?WindowStyle.None:WindowStyle.SingleBorderWindow;
        ResizeMode=old==null?ResizeMode.NoResize:ResizeMode.CanResize;
        WindowState=old??WindowState.Maximized;
    }
    void RefreshTray(){
        var menu=new Forms.ContextMenuStrip{RightToLeft=Prefs.Current.Arabic?Forms.RightToLeft.Yes:Forms.RightToLeft.No};
        void Add(string s,Action click)=>menu.Items.Add(s,null,(_,_)=>click());
        Add(Dashboard,()=>{OpenPage(3);Signals.Broadcast("show");});
        for(int i=0;i<3;i++)if(actions[i].Tag as string=="disconnect")
            Add("✓  "+displayNames[i],()=>OpenPage(3));
        Add(QuickName,QuickTask);
        Add(StudioName,OpenStudio);
        Add(LocalName,OpenLocal);
        Add(Settings,()=>OpenPage(4));Add(History,()=>OpenPage(5));
        Add(CheckUpdate,()=>OpenPage(6));
        menu.Items.Add(new Forms.ToolStripSeparator());
        Add(PauseAll,()=>Signal("pause"));Add(StopAll,()=>Signal("stop"));
        Add(T("Exit tray","إنهاء أيقونة شريط المهام"),()=>{if(!busy){quit=true;Close();}else OpenPage(3);});
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;old?.Dispose();
    }

    // Follows the window width only while the part is on screen.
    static void WhenNarrow(Window host,FrameworkElement part,Action<bool> fit){
        void Apply()=>fit(host.ActualWidth is >0 and <780);
        SizeChangedEventHandler changed=(_,_)=>Apply();
        part.Loaded+=(_,_)=>{host.SizeChanged-=changed;host.SizeChanged+=changed;Apply();};
        part.Unloaded+=(_,_)=>host.SizeChanged-=changed;
        Apply();
    }
    // The artwork was drawn on ink, so its surfaces are charcoal in the light theme too. A dark window already is.
    static void OnInk(Border part){
        Brand.Paint(part,true);
        part.SetResourceReference(Border.BorderBrushProperty,"Rim");
        part.SetResourceReference(Border.BackgroundProperty,Dark?"Pane":"Smoke");
    }
    static (Border Frame,StackPanel Top,StackPanel Bottom,Action<bool> Light) Rail(Window host){
        var word=new Lockup(168){Margin=new Thickness(6,4,0,24)};
        var mark=new Loop(44){Margin=new Thickness(2,4,0,24),HorizontalAlignment=HorizontalAlignment.Left};
        var top=new StackPanel();top.Children.Add(word);top.Children.Add(mark);
        var bottom=new StackPanel{Margin=new Thickness(0,20,0,0)};
        DockPanel.SetDock(top,Dock.Top);DockPanel.SetDock(bottom,Dock.Bottom);
        var column=new DockPanel{LastChildFill=false};
        column.Children.Add(top);column.Children.Add(bottom);
        // Short windows can still reach every item.
        var view=new ScrollViewer{Content=column,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,Focusable=false};
        column.SetBinding(MinHeightProperty,new Binding("ViewportHeight"){Source=view});
        var rail=new Border{Padding=new Thickness(8,18,7,12),BorderThickness=new Thickness(0,0,1,0),Child=view};
        OnInk(rail);
        WhenNarrow(host,rail,narrow=>{
            rail.Width=narrow?64:224;
            word.Visibility=narrow?Visibility.Collapsed:Visibility.Visible;
            mark.Visibility=narrow?Visibility.Visible:Visibility.Collapsed;
        });
        return (rail,top,bottom,on=>word.Active=mark.Active=on);
    }
    static Button Nav(Panel rail,string name,string icon,Action click){
        var item=new Button{Content=name,Tag=Geometry.Parse(icon),ToolTip=name};
        item.SetResourceReference(StyleProperty,"Nav");
        item.Click+=(_,_)=>click();rail.Children.Add(item);return item;
    }
    static void Here(Button item,bool on)=>AutomationProperties.SetItemStatus(item,on?T("Current","الحالي"):"");

    // One frame for the welcome tour, one for daily use. Feedback and page content move between them.
    void Frame(bool tour){
        touring=tour;places.Clear();railLight=null;
        (feedback.Parent as Panel)?.Children.Remove(feedback);
        (scroll.Parent as Panel)?.Children.Remove(scroll);
        var shell=new DockPanel();
        if(tour){
            var scene=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            scene.Children.Add(new Loop(250));
            var word=new Image{Source=Art.Wordmark,Width=190,Margin=new Thickness(0,14,0,0),FlowDirection=FlowDirection.LeftToRight};
            AutomationProperties.SetName(word,"Omvia");
            scene.Children.Add(word);
            var stage=new Border{BorderThickness=new Thickness(0,0,1,0),Width=380,Child=scene};
            OnInk(stage);
            WhenNarrow(this,stage,narrow=>stage.Visibility=narrow?Visibility.Collapsed:Visibility.Visible);
            DockPanel.SetDock(stage,Dock.Left);shell.Children.Add(stage);
        }else{
            var (rail,top,bottom,light)=Rail(this);railLight=light;
            places[3]=Nav(top,Dashboard,"M3,9 L10,3 L17,9 M5,8 V17 H15 V8",()=>Render(3));
            Nav(top,QuickName,"M11,2 L4,11 H9 L8,18 L15,9 H10 Z",QuickTask);
            Nav(top,StudioName,"M3,4 H17 V16 H3 Z M8,4 V16",OpenStudio);
            Nav(top,LocalName,"M4,4 H9 V9 H4 Z M11,11 H16 V16 H11 Z M9,6.5 H13.5 V11 M6.5,9 V13.5 H11",OpenLocal);
            places[4]=Nav(bottom,Settings,"M3,6 H10 M14,6 H17 M12,4 V8 M3,14 H6 M10,14 H17 M8,12 V16",()=>Render(4));
            places[5]=Nav(bottom,History,"M2,10 H6 L8,5 L12,15 L14,10 H18",()=>Render(5));
            places[6]=Nav(bottom,CheckUpdate,"M10,3 V12.5 M6,8.5 L10,12.5 L14,8.5 M4,16.5 H16",()=>Render(6));
            DockPanel.SetDock(rail,Dock.Left);shell.Children.Add(rail);
        }
        // Stop keeps the same place on every page.
        var foot=new DockPanel{Margin=new Thickness(24,8,16,8)};
        var stop=Make(StopAll,()=>Signal("stop"),"Stop");stop.Margin=new Thickness(8,0,0,0);
        var pause=ActionButton(PauseAll,()=>Signal("pause"));pause.Margin=new Thickness(16,0,0,0);
        DockPanel.SetDock(stop,Dock.Right);DockPanel.SetDock(pause,Dock.Right);
        foot.Children.Add(stop);foot.Children.Add(pause);foot.Children.Add(feedback);
        var edge=Foot(foot);
        DockPanel.SetDock(edge,Dock.Bottom);shell.Children.Add(edge);

        var bar=new DockPanel{Margin=new Thickness(36,18,36,6),MaxWidth=760};
        var language=Make(Prefs.Current.Arabic?"English":"العربية",()=>Save(Prefs.Current with{Arabic=!Prefs.Current.Arabic}),"Ghost");
        language.Margin=new Thickness(4,0,0,0);
        DockPanel.SetDock(language,Dock.Right);bar.Children.Add(language);
        var full=Make(T("Full screen · F11","ملء الشاشة · F11"),ToggleFullScreen,"Ghost");full.Margin=new Thickness(0);
        DockPanel.SetDock(full,Dock.Right);bar.Children.Add(full);
        pageName=Label("",28,true);bar.Children.Add(pageName);
        DockPanel.SetDock(bar,Dock.Top);shell.Children.Add(bar);
        shell.Children.Add(scroll);
        Content=shell;
    }
    Panel into=null!;
    StackPanel Group(string title){
        var group=new StackPanel();
        group.Children.Add(Label(title,17,true));
        body.Children.Add(Surface(group));return group;
    }
    void Line(string s,double size=14,bool bold=false){
        var t=Label(s,size,bold);t.Margin=new Thickness(0,6,0,5);into.Children.Add(t);
    }
    void Buttons(params (string title,Action click)[] options){
        var bar=new WrapPanel{Margin=new Thickness(0,12,0,3)};
        foreach(var option in options)bar.Children.Add(ActionButton(option.title,option.click,bar.Children.Count==0));
        into.Children.Add(bar);
    }
    void Save(Prefs p,string? note=null){
        try{Prefs.Save(p);Activity.Read();ApplyTheme();RefreshTray();_=Run("status",note:note);}
        catch(Exception){feedback.Text=T("Could not save. Check folder access.","تعذر الحفظ. تحقق من صلاحيات المجلد.");}
    }
    void Steps(int n){
        var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,6)};
        for(int i=0;i<3;i++){
            var dash=new Border{Width=30,Height=4,CornerRadius=new CornerRadius(2),Margin=new Thickness(0,0,6,0)};
            dash.SetResourceReference(Border.BackgroundProperty,i<=n?"Accent":"Chip");row.Children.Add(dash);
        }
        body.Children.Add(row);
        Line($"{n+1} / 3   ·   "+T("Getting started","البدء"),13);
    }
    void Hero(){
        var words=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        headline=Live("",30,true);words.Children.Add(headline);
        var intro=Label(T("Describe one task and review every step before it runs. Or open the workspace to watch, guide and plan.",
            "صف مهمة واحدة وراجع كل خطوة قبل تنفيذها. أو افتح مساحة العمل للمراقبة والإرشاد والتخطيط."),15);
        intro.Margin=new Thickness(0,8,0,14);words.Children.Add(intro);
        var row=new WrapPanel();
        row.Children.Add(ActionButton(QuickName,QuickTask,true));
        row.Children.Add(ActionButton(StudioName,OpenStudio));
        words.Children.Add(row);
        orb=new Loop(176){Margin=new Thickness(18,0,0,0)};
        var split=new DockPanel();
        DockPanel.SetDock(orb,Dock.Right);split.Children.Add(orb);split.Children.Add(words);
        var hero=new Pane{CornerRadius=new CornerRadius(24),Padding=new Thickness(28,20,22,20),
            Margin=new Thickness(0,8,0,0),Child=split};
        OnInk(hero);
        var mark=orb;
        WhenNarrow(this,hero,narrow=>mark.Visibility=narrow?Visibility.Collapsed:Visibility.Visible);
        body.Children.Add(hero);
    }
    void Render(int n){
        if(touring!=(n<3))Frame(n<3);
        page=n;body.Children.Clear();into=body;orb=null;headline=null;scroll.ScrollToTop();
        foreach(var (place,item) in places)Here(item,place==n);
        pageName!.Text=n switch{3=>Dashboard,4=>Settings,5=>History,6=>CheckUpdate,7=>T("Repair a connection","إصلاح الاتصال"),_=>""};
        if(n<3)Steps(n);
        switch(n){
            case 0:
                Line(T("You decide what runs","أنت تقرر ما يُنفّذ"),32,true);
                Line(T("Omvia checks the selected window and control. A desktop action can move your pointer and type. App actions can work in two separate windows in the background.","يفحص Omvia النافذة والعنصر المحددين. يمكن لمهمة سطح المكتب تحريك المؤشر والكتابة، ويمكن العمل في نافذتين في الخلفية."),15);
                Line(T("Allow only requests you recognize. Review warnings carefully. Esc stops work but cannot undo it. Never share secrets.","اسمح فقط بالطلبات المعروفة. راجع التحذيرات بعناية. يوقف Esc العمل دون التراجع عنه. لا تشارك أسرارك."),15);
                Line(T("Activity stays on this device for seven days by default. Change this in Settings.","يبقى سجل النشاط محليًا لسبعة أيام افتراضيًا. يمكنك تغيير ذلك من الإعدادات."),15);
                Buttons((T("Find assistants","البحث عن المساعدين"),()=>Render(1)),("Safety rules",()=>Open("Security.txt")));
                break;
            case 1:
                body.Children.Add(connections);
                Buttons((T("Continue","متابعة"),()=>Render(2)),("Refresh",()=>_=Run("status")),(T("Back","رجوع"),()=>Render(0)));
                break;
            case 2:
                Line(T("Readiness","الجاهزية"),32,true);
                for(int i=0;i<3;i++)Line(displayNames[i]+"   ·   "+captions[i].Text,15);
                Line(T("Try a greeting on a temporary pad. Nothing is saved. You can also use Web chat without connecting.","جرّب كتابة تحية على لوحة مؤقتة دون حفظها. يمكنك أيضًا استخدام محادثة الويب دون ربط."),15);
                Buttons((Dashboard,()=>Save(Prefs.Current with{Ready=true})),("Try demo",()=>Open("engine/Omvia.exe")),(T("Back","رجوع"),()=>Render(1)));
                break;
            case 3:
                Hero();
                body.Children.Add(connections);
                var tools=new WrapPanel{Margin=new Thickness(0,8,0,0)};
                tools.Children.Add(ActionButton("Refresh",()=>_=Run("status")));
                tools.Children.Add(ActionButton(T("Show live panel","إظهار اللوحة المباشرة"),()=>Signal("show")));
                body.Children.Add(tools);
                break;
            case 4:Options();break;
            case 5:Timeline();break;
            case 6:Maintenance();break;
            case 7:
                Line(T("Check installation tests both local connections without sending input. If it passes, restart the client. Choose Connect to add this copy or replace a recognized development connection. To reset this copy’s registration, disconnect and connect again. Custom configurations stay untouched.","يفحص اختبار التثبيت الاتصالين دون إرسال إدخال. عند النجاح أعد تشغيل العميل. اختر ربط لإضافة هذه النسخة أو استبدال اتصال التطوير. لإعادة ضبط التسجيل افصله ثم اربطه مجددًا. لن تتغير الإعدادات المخصصة."));
                Line(T("If files are missing, verify the same version of Setup and run it again.","إذا كانت ملفات مفقودة، تحقق من مثبّت الإصدار نفسه وأعد تشغيله."));
                Buttons((T("Verify setup","تحقق من المثبّت"),()=>Render(6)),("Refresh",()=>_=Run("status")));
                body.Children.Add(connections);break;
        }
        into=body;
        Line("Omvia 3.0.0 Beta 3   ·   "+(Portable?"Portable   ·   ":"")+T("Cursor adapted from Freefall (MIT)","المؤشر مقتبس من Freefall (MIT)\u200E"),12);
        ((FrameworkElement)body.Children[^1]).Margin=new Thickness(0,26,0,0);
        ShowWork();
        Brand.Enter(body);
    }
    void Signal(string verb){
        if(verb is "stop" or "pause"){stopLocal?.Invoke();stopStudio?.Invoke();}
        if(Signals.Broadcast(verb)==0)feedback.Text=T("No active requests.","لا توجد طلبات نشطة.");
    }
}
