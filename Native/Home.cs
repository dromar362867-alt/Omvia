using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using static Prefs;

sealed partial class SetupWindow {
    static Brush paper=Brushes.White,chip=Brushes.LightGray,card=Brushes.White;
    readonly StackPanel connections=new();
    readonly Forms.NotifyIcon tray=new();
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    readonly DispatcherTimer pulse=new(){Interval=TimeSpan.FromMilliseconds(400)};
    readonly EventWaitHandle wake;
    int page;
    bool quit;
    WindowState? beforeFull;
    static Brush ColorOf(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    static string Dashboard=>T("Dashboard","لوحة التحكم");
    static string Settings=>T("Settings","الإعدادات");
    static string History=>T("Activity","النشاط");
    static string PauseAll=>T("Pause all","إيقاف مؤقت للكل");
    static string StopAll=>T("Stop all","إيقاف الكل");
    static string CheckUpdate=>T("Check for updates","فحص التحديثات");
    public SetupWindow(bool quiet){
        var id=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
        wake=new(false,EventResetMode.AutoReset,@"Local\Omvia.Home."+id,out bool first);
        if(!first){wake.Set();Loaded+=(_,_)=>Close();return;}
        Title="Omvia";MinWidth=Math.Min(520,SystemParameters.WorkArea.Width);MinHeight=Math.Min(320,SystemParameters.WorkArea.Height);Width=Math.Min(690,SystemParameters.WorkArea.Width);
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        MaxHeight=SystemParameters.WorkArea.Height;
        SizeToContent=SizeToContent.Height;
        FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");
        scroll.Content=body;Content=scroll;
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        tray.Text="Omvia 3.0.0 Beta 2";tray.DoubleClick+=(_,_)=>OpenPage(3);
        ApplyTheme();
        RefreshTray();tray.Visible=true;
        KeyDown+=(_,e)=>{
            if(e.Key==Key.F11){e.Handled=true;if(!e.IsRepeat)ToggleFullScreen();}
            // Esc stays unhandled so the emergency stop still sees it.
            else if(e.Key==Key.Escape&&beforeFull!=null)ToggleFullScreen();
        };
        Loaded+=(_,_)=>{
            // Keep the initial fitted size, then lift the cap that would clip a maximized window.
            SizeToContent=SizeToContent.Manual;MaxHeight=double.PositiveInfinity;
            if(quiet&&Prefs.Current.Ready)Hide();
            _=Run("status");
            try{Activity.Read();}catch(Exception e){CrashLog.Write("retention",e);}
        };
        pulse.Tick+=(_,_)=>{if(wake.WaitOne(0))OpenPage(Prefs.Current.Ready?3:0);};
        pulse.Start();
        var prune=new DispatcherTimer{Interval=TimeSpan.FromHours(1)};
        prune.Tick+=(_,_)=>{try{Activity.Read();}catch(Exception e){CrashLog.Write("retention",e);}};
        prune.Start();
        Closed+=(_,_)=>prune.Stop();
        Closing+=(_,e)=>{
            if(quit)return;
            if(Prefs.Current.Ready||busy){e.Cancel=true;Hide();}
        };
        Closed+=(_,_)=>{pulse.Stop();wake.Dispose();tray.Visible=false;tray.ContextMenuStrip?.Dispose();tray.Dispose();};
    }
    void ApplyTheme(){
        var p=Prefs.Current;
        bool dark=p.Theme==2||p.Theme==0&&Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1) is 0;
        ink=ColorOf(dark?"#F8FAFF":"#1D253D");slate=ColorOf(dark?"#D3DEEF":"#485873");
        paper=ColorOf(dark?"#192135":"#F5F8FF");chip=ColorOf(dark?"#38435B":"#DFE8F6");
        card=ColorOf(dark?p.Glass?"#B02D374F":"#2D374F":p.Glass?"#CCFFFFFF":"#FFFFFF");
        Background=p.Glass?new LinearGradientBrush(new GradientStopCollection{
            new(((SolidColorBrush)ColorOf(dark?"#1F3649":"#D6F0F7")).Color,0),
            new(((SolidColorBrush)paper).Color,.48),new(((SolidColorBrush)ColorOf(dark?"#352E42":"#F8E8E3")).Color,1)},55):paper;
        FlowDirection=p.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        body.Children.Clear();connections.Children.Clear();feedback.Foreground=slate;
        Connections(connections);
        Render(p.Ready?3:0);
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
            Add("✓  "+new[]{"Codex","Claude Code","Claude Desktop"}[i],()=>OpenPage(3));
        Add(StudioName,OpenStudio);
        Add(T("Local agents","مساعدون محليون"),OpenLocal);
        Add(Settings,()=>OpenPage(4));Add(History,()=>OpenPage(5));
        Add(CheckUpdate,()=>OpenPage(6));
        menu.Items.Add(new Forms.ToolStripSeparator());
        Add(PauseAll,()=>Signal("pause"));Add(StopAll,()=>Signal("stop"));
        Add(T("Exit tray","إنهاء أيقونة شريط المهام"),()=>{if(!busy){quit=true;Close();}else OpenPage(3);});
        var old=tray.ContextMenuStrip;tray.ContextMenuStrip=menu;old?.Dispose();
    }
    void Line(string s,double size=14,bool bold=false){
        var t=Label(s,size,bold);t.Margin=new Thickness(0,6,0,5);body.Children.Add(t);
    }
    void Buttons(params (string title,Action click)[] options){
        var bar=new WrapPanel{Margin=new Thickness(0,10,0,3)};
        foreach(var option in options)bar.Children.Add(ActionButton(option.title,option.click,bar.Children.Count==0));
        body.Children.Add(bar);
    }
    void Save(Prefs p){
        try{Prefs.Save(p);Activity.Read();ApplyTheme();RefreshTray();_=Run("status");}
        catch(Exception){MessageBox.Show(this,T("Could not save. Check folder access.","تعذر الحفظ. تحقق من صلاحيات المجلد."));}
    }
    void Render(int n){
        page=n;body.Children.Clear();scroll.ScrollToTop();
        var header=new DockPanel();
        var language=ActionButton(Prefs.Current.Arabic?"English":"العربية",()=>Save(Prefs.Current with{Arabic=!Prefs.Current.Arabic}));
        DockPanel.SetDock(language,Dock.Right);header.Children.Add(language);
        var full=ActionButton(T("Full screen · F11","ملء الشاشة · F11"),ToggleFullScreen);
        DockPanel.SetDock(full,Dock.Right);header.Children.Add(full);
        var logo=new Image{Width=n==0?74:42,Margin=new Thickness(0,0,12,0),FlowDirection=FlowDirection.LeftToRight,
            Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Omvia-symbol.png"))};
        if(n==0&&Animate)logo.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(850)));
        header.Children.Add(logo);header.Children.Add(Label("Omvia",26,true));body.Children.Add(header);
        if(n<3)Line($"{n+1} / 3   ·   "+T("Getting started","البدء"),13);
        else Buttons((Dashboard,()=>Render(3)),(Settings,()=>Render(4)),(History,()=>Render(5)),(CheckUpdate,()=>Render(6)));
        switch(n){
            case 0:
                Line(T("You decide what runs","أنت تقرر ما يُنفّذ"),25,true);
                Line(T("Omvia checks the selected window and control. A desktop action can move your pointer and type. App actions can work in two separate windows in the background.","يفحص Omvia النافذة والعنصر المحددين. يمكن لمهمة سطح المكتب تحريك المؤشر والكتابة، ويمكن العمل في نافذتين في الخلفية."));
                Line(T("Allow only requests you recognize. Review warnings carefully. Esc stops work but cannot undo it. Never share secrets.","اسمح فقط بالطلبات المعروفة. راجع التحذيرات بعناية. يوقف Esc العمل دون التراجع عنه. لا تشارك أسرارك."));
                Line(T("Activity stays on this device for seven days by default. Change this in Settings.","يبقى سجل النشاط محليًا لسبعة أيام افتراضيًا. يمكنك تغيير ذلك من الإعدادات."));
                Buttons((T("Find assistants","البحث عن المساعدين"),()=>Render(1)),("Safety rules",()=>Open("Security.txt")));
                break;
            case 1:
                body.Children.Add(connections);
                Buttons((T("Continue","متابعة"),()=>Render(2)),("Refresh",()=>_=Run("status")),(T("Back","رجوع"),()=>Render(0)));
                break;
            case 2:
                Line(T("Readiness","الجاهزية"),23,true);
                for(int i=0;i<3;i++)Line(new[]{"Codex","Claude Code","Claude Desktop"}[i]+"   ·   "+captions[i].Text);
                Line(T("Try a greeting on a temporary pad. Nothing is saved. You can also use Web chat without connecting.","جرّب كتابة تحية على لوحة مؤقتة دون حفظها. يمكنك أيضًا استخدام محادثة الويب دون ربط."));
                Buttons((Dashboard,()=>Save(Prefs.Current with{Ready=true})),("Try demo",()=>Open("engine/Omvia.exe")),(T("Back","رجوع"),()=>Render(1)));
                break;
            case 3:
                var launcher=new StackPanel();
                launcher.Children.Add(Label(T("Watch, guide or act","راقب أو أرشد أو نفّذ"),19,true));
                launcher.Children.Add(Label(T("Work locally or prepare one request for free chat. You choose what to share.","اعمل محليًا أو جهز طلبًا للمحادثة المجانية. أنت تحدد ما تشاركه."),14));
                var bar=new WrapPanel{Margin=new Thickness(0,9,0,0)};
                bar.Children.Add(ActionButton(StudioName,OpenStudio,true));
                bar.Children.Add(ActionButton(T("Local agents","مساعدون محليون"),OpenLocal));
                launcher.Children.Add(bar);
                body.Children.Add(new Border{Background=card,Padding=new Thickness(16),Margin=new Thickness(0,10,0,0),CornerRadius=new CornerRadius(18),Child=launcher});
                Buttons((T("Show live panel","إظهار اللوحة المباشرة"),()=>Signal("show")),(PauseAll,()=>Signal("pause")),(StopAll,()=>Signal("stop")),("Refresh",()=>_=Run("status")));
                body.Children.Add(connections);
                break;
            case 4:Options();break;
            case 5:Timeline();break;
            case 6:Maintenance();break;
            case 7:
                Line(T("Repair a connection","إصلاح الاتصال"),21,true);
                Line(T("Check installation tests both local connections without sending input. If it passes, restart the client. Choose Connect to add this copy or replace a recognized development connection. To reset this copy’s registration, disconnect and connect again. Custom configurations stay untouched.","يفحص اختبار التثبيت الاتصالين دون إرسال إدخال. عند النجاح أعد تشغيل العميل. اختر ربط لإضافة هذه النسخة أو استبدال اتصال التطوير. لإعادة ضبط التسجيل افصله ثم اربطه مجددًا. لن تتغير الإعدادات المخصصة."));
                Line(T("If files are missing, verify the same version of Setup and run it again.","إذا كانت ملفات مفقودة، تحقق من مثبّت الإصدار نفسه وأعد تشغيله."));
                Buttons((T("Verify setup","تحقق من المثبّت"),()=>Render(6)),("Refresh",()=>_=Run("status")));
                body.Children.Add(connections);break;
        }
        Line("Omvia 3.0.0 Beta 2   ·   "+(Portable?"Portable   ·   ":"")+T("Cursor adapted from Freefall (MIT)","المؤشر مقتبس من Freefall (MIT)"),12);
    }
    void Signal(string verb){
        if(verb is "stop" or "pause"){stopLocal?.Invoke();stopStudio?.Invoke();}
        if(Signals.Broadcast(verb)==0)feedback.Text=T("No active requests.","لا توجد طلبات نشطة.");
    }
}
