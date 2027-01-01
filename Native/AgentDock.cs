using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

sealed class AgentDock:Window {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetProp(nint h,string name,nint value);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint RemoveProp(nint h,string name);
    readonly StackPanel rows=new();
    readonly TextBlock heading=Ui.Text("",13.5);
    readonly Dictionary<GlassPanel,Action> stops=new();
    readonly Button fold;
    readonly TextBlock stopHint;
    bool compact;
    static readonly string location=Path.Combine(Prefs.Dir,"dock-position.txt");
    public AgentDock(){
        FlowDirection=Prefs.Current.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        Title="Omvia · Agents";
        ShowActivated=false;ShowInTaskbar=false;Topmost=true;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=Brushes.Transparent;
        FontFamily=Brand.Face;Brand.Paint(this,true);
        Width=Math.Min(520,SystemParameters.WorkArea.Width);
        SizeToContent=SizeToContent.Height;
        Left=SystemParameters.WorkArea.Right-Width-8;
        Top=SystemParameters.WorkArea.Top+12;
        try{
            var coords=File.ReadAllLines(location);
            if(coords.Length==2&&int.TryParse(coords[0],out var x)&&int.TryParse(coords[1],out var y)){
                Left=x;Top=y;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        var header=new DockPanel{Margin=new Thickness(1,0,0,3)};
        var close=GlassPanel.Small("Stop all","×");
        close.Click+=(_,_)=>StopAll();
        fold=GlassPanel.Small("Collapse panel","⌃");
        fold.Click+=(_,_)=>Fold(!compact);
        foreach(var b in new[]{close,fold}){
            DockPanel.SetDock(b,Dock.Right);
            header.Children.Add(b);
        }
        var grip=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.Transparent,
            Cursor=Cursors.SizeAll,ToolTip="Drag to move"};
        var dots=new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M1,2h0.1 M7,2h0.1 M1,7h0.1 M7,7h0.1 M1,12h0.1 M7,12h0.1"),
            Stroke=Brand.Mist,StrokeThickness=2.5,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,11,0)};
        grip.Children.Add(dots);
        // The dock exists only while an agent has a request open, so its loop is always lit.
        grip.Children.Add(new Loop(28){Margin=new Thickness(0,0,8,0),Active=true});
        heading.Foreground=Brand.Ivory;
        grip.Children.Add(heading);
        stopHint=Ui.Text(Prefs.T("Esc · Stop all","Esc · إيقاف الكل"),12);
        stopHint.Foreground=Brand.Coral;
        stopHint.Margin=new Thickness(16,0,0,0);
        stopHint.VerticalAlignment=VerticalAlignment.Center;
        grip.Children.Add(stopHint);

        grip.MouseLeftButtonDown+=(_,e)=>{
            if(e.ButtonState!=MouseButtonState.Pressed)return;
            DragMove();
            Clamp();
            try{Directory.CreateDirectory(Prefs.Dir);File.WriteAllLines(location,new[]{Math.Round(Left).ToString(),Math.Round(Top).ToString()});}
            catch(IOException){}catch(UnauthorizedAccessException){}
        };
        header.Children.Add(grip);
        var body=new StackPanel();
        body.Children.Add(header);
        body.Children.Add(new ScrollViewer{Content=rows,MaxHeight=Math.Max(110,SystemParameters.WorkArea.Height-100),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        // Share the desktop panel's tint, silhouette and soft shadow. A single
        // glass surface lets both rows read as one floating control.
        Content=GlassPanel.Surface(body,new Thickness(17,9,16,7));
        SourceInitialized+=(_,_)=>HwndSource.FromHwnd(Win.Handle(this)).AddHook(
            (nint h,int msg,nint wp,nint lp,ref bool handled)=>{
                if(msg!=0x21||stops.Keys.Any(p=>p.Editing))return 0;
                handled=true;
                return 3;
            });
        SizeChanged+=(_,_)=>Clamp();
        Closing+=(_,e)=>{if(stops.Count!=0){e.Cancel=true;StopAll();}};
    }
    void Clamp(){
        var left=SystemParameters.VirtualScreenLeft;
        var top=SystemParameters.VirtualScreenTop;
        Left=Math.Clamp(Left,left,left+Math.Max(0,SystemParameters.VirtualScreenWidth-Width));
        Top=Math.Clamp(Top,top,top+Math.Max(0,SystemParameters.VirtualScreenHeight-ActualHeight-40));
    }
    void StopAll(){Signals.StopTeams();foreach(var stop in stops.Values.ToArray())stop();}
    public void Fold(bool value){
        compact=value;
        stopHint.Visibility=value||!stops.Keys.Any(p=>p.Coordinated)?Visibility.Collapsed:Visibility.Visible;
        fold.Content=value?"⌄":"⌃";
        fold.ToolTip=value?Prefs.T("Expand panel","توسيع اللوحة"):Prefs.T("Collapse panel","طي اللوحة");
        AutomationProperties.SetName(fold,(string)fold.ToolTip);
        rows.Visibility=value?Visibility.Collapsed:Visibility.Visible;
        Width=Math.Min(value?338:520,SystemParameters.WorkArea.Width);
        heading.Text=Prefs.Current.Arabic?$"Omvia  ·  {stops.Count} مساعد":stops.Count==1?"Omvia  ·  1 agent":$"Omvia  ·  {stops.Count} agents";
    }
    public void Progress(){
        if(compact)heading.Text=string.Join("   ·   ",stops.Keys.Select(p=>p.Summary));
    }
    public void SyncCursors(){
        bool pair=stops.Keys.Count(x=>x.Moving)>1;
        foreach(var row in stops.Keys)row.PairCursor(pair&&row.Moving);
    }
    public void Add(GlassPanel panel,FrameworkElement item,Action stop){
        stops.Add(panel,stop);
        rows.Children.Add(item);
        Fold(false);
        if(!IsVisible)Show();
        SetProp(Win.Handle(this),AutomationProperties.GetAutomationId(item),1);
    }
    public void Remove(GlassPanel panel,FrameworkElement item){
        RemoveProp(Win.Handle(this),AutomationProperties.GetAutomationId(item));
        stops.Remove(panel);SyncCursors();
        rows.Children.Remove(item);
        Fold(compact);
        if(stops.Count==0)Hide();
    }
}

sealed partial class GlassPanel {
    static AgentDock? dock;
    GroupBox? entry;
    readonly Border cursorMark=new(){Width=24,Height=24,Margin=new Thickness(0,0,10,0)};
    public bool Paired {get;private set;}
    public bool Moving {get;private set;}
    void UpdateCursor(bool running){
        if(!Attached)return;
        Moving=running;dock!.SyncCursors();
    }
    public void PairCursor(bool pair){
        if(Paired==pair&&cursorMark.Child!=null)return;
        Paired=pair;
        cursorMark.Child=DropMark.Create(DropMark.Tint(agent,pair),24);
    }
    readonly Button watch=Small("Watch app","↗");
    int teamLane;
    public bool Coordinated=>teamLane!=0;
    public string Summary=>$"{agent}{(teamLane==0?"":" "+teamLane)} {current+1}/{steps.Length}  {clock.Text}";
    public bool Attached=>entry?.Parent!=null;
    internal static Button Small(string name,string glyph){
        bool stop=name=="Stop all";
        var b=Control(name,30,stop?Tint(255,51,32,27):Tint(name=="Watch app"?(byte)40:(byte)16,197,201,176),stop?Brand.Coral:Brand.Ivory);
        b.FontSize=16;b.Height=30;b.Focusable=true;
        b.Margin=new Thickness(4,0,0,0);b.Content=glyph;
        return b;
    }
    public void AppMode(int source,string app,int lane=0,int budget=0,int done=0){
        appSlot=source;teamLane=lane;
        expanded=false;
        // Reuse the same controls, checklist and event handlers without
        // showing a separate top-level GlassPanel for each worker.
        var body=(StackPanel)glass.Child;
        glass.Child=null;
        body.Children.Remove(row);
        body.Children.Remove(clock);
        row.Children.Clear();
        var controls=new DockPanel();
        foreach(var b in new[]{Allow,Deny,Stop,Resume,Pause,guide,watch,expand}){
            b.Focusable=true;b.Height=30;
            b.Margin=new Thickness(4,0,0,0);
            b.FontSize=12;
            b.Width=b==Allow?86:b==Deny?39:b==expand?52:30;
            b.ToolTip=AutomationProperties.GetName(b);
            DockPanel.SetDock(b,Dock.Right);
            if(b!=guide||agent!="Pasted"&&lane==0)controls.Children.Add(b);
        }
        watch.Content=new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M1,7 Q8,-3 15,7 Q8,17 1,7 Z M10.2,7 A2.2,2.2 0 1 1 5.8,7 A2.2,2.2 0 1 1 10.2,7"),
            Stroke=Brand.Ivory,StrokeThickness=1.4,StrokeLineJoin=PenLineJoin.Round,
            Stretch=Stretch.Uniform,Width=17,Height=14};
        watch.ToolTip=Prefs.T("Watch "+app+" live","مشاهدة "+app);
        expand.ToolTip=Prefs.T("Show steps","عرض الخطوات");
        var identity=new DockPanel();
        PairCursor(false);
        identity.Children.Add(cursorMark);
        var names=new StackPanel();
        var display=app.ToLowerInvariant() switch{"chrome"=>"Chrome","msedge"=>"Edge",_=>app};
        var title=new DockPanel();
        var name=lane==0?agent:$"{agent} {lane}";
        title.Children.Add(Ui.Text(name,14.5));
        title.Children.Add(new Border{Width=1,Height=13,Background=Tint(115,197,201,176),
            Margin=new Thickness(7,0,7,0),VerticalAlignment=VerticalAlignment.Center});
        var label=Ui.Text(display,14);
        label.FontWeight=FontWeights.Normal;
        label.TextTrimming=TextTrimming.CharacterEllipsis;
        label.ToolTip=app;
        title.Children.Add(label);
        names.Children.Add(title);
        var state=Ui.Text("",12.5,Brand.Mist);
        state.FontWeight=FontWeights.Normal;
        state.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Text"){Source=Status});
        state.TextTrimming=TextTrimming.CharacterEllipsis;
        names.Children.Add(state);
        if(lane!=0)names.Children.Add(Ui.Text(Prefs.T($"{done}/{budget} actions used",$"{done}/{budget} إجراءات مستخدمة"),12));
        names.Children.Add(clock);
        identity.Children.Add(names);
        controls.Children.Add(identity);
        body.Children.Insert(0,controls);
        Detail.FontSize=13;
        Detail.Foreground=Brand.Ivory;
        Detail.Margin=new Thickness(34,5,2,0);
        details.MaxHeight=124;
        hint.FontSize=12;
        var template=new ControlTemplate(typeof(GroupBox)){
            VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))};
        entry=new GroupBox{Template=template,
            Content=new Border{Padding=new Thickness(0,10,0,10),BorderThickness=new Thickness(0,1,0,0),
                BorderBrush=Tint(48,197,201,176),Child=body}};
        AutomationProperties.SetAutomationId(entry,"Worker-"+source);
        AutomationProperties.SetName(entry,name+" · "+app);
    }
    public void Attach(Action show,Action stop){
        watch.Click+=(_,_)=>{
            try{show();}
            catch(Exception){watch.ToolTip="Window changed or closed";watch.IsEnabled=false;}
        };
        dock??=new AgentDock();
        dock.Add(this,entry!,stop);
    }
    public void Detach(){
        if(Attached){dock!.Remove(this,entry!);if(!dock.IsVisible){dock.Close();dock=null;}}
    }
}
