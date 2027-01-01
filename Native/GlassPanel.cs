using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Controls;
using ShapePath=System.Windows.Shapes.Path;

sealed partial class GlassPanel:Window {
    public readonly Button Allow,Deny,Pause,Resume,Stop;
    public readonly TextBlock Status=Ui.Text("",16),Detail=Ui.Text("",14.5);
    readonly TextBlock divider=Ui.Text("·",19);
    readonly Border glass;
    readonly ScrollViewer details=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    Win.Pt? avoid;
    readonly DockPanel row=new();
    readonly string agent;
    long pausedAt;
    static Brush Tint(byte a,byte r,byte g,byte b)=>new SolidColorBrush(Color.FromArgb(a,r,g,b));
    static Button Control(string label,double width,Brush background,Brush ink,string? symbol=null){
        var template=new ControlTemplate(typeof(Button));
        var border=new FrameworkElementFactory(typeof(Border),"Face");
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));
        border.SetValue(Border.BackgroundProperty,background);
        if(label!="Deny"){
            border.SetValue(Border.BorderBrushProperty,label=="Stop"?Tint(255,154,92,74):Tint(72,197,201,176));
            border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        }
        var host=new FrameworkElementFactory(typeof(ContentPresenter));
        host.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        host.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        if(label=="Deny")border.AppendChild(host);
        else{
            var shine=new FrameworkElementFactory(typeof(Border),"Shine");
            shine.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));
            shine.SetValue(Border.BorderThicknessProperty,new Thickness(1));
            shine.SetResourceReference(Border.BorderBrushProperty,"Gleam");
            shine.AppendChild(host);border.AppendChild(shine);
        }
        template.VisualTree=border;
        void When(DependencyProperty state,bool value,double opacity)=>template.Triggers.Add(new Trigger{Property=state,Value=value,
            Setters={new Setter(OpacityProperty,opacity,"Face")}});
        When(IsMouseOverProperty,true,.86);
        When(System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty,true,.7);
        When(IsEnabledProperty,false,.45);
        var button=new Button{Width=width,Height=34,Template=template,FontSize=15,
            FontWeight=label=="Deny"?FontWeights.Normal:FontWeights.SemiBold,Foreground=ink,
            Margin=new Thickness(10,0,0,0),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=label};
        label=Local(label);
        button.ToolTip=label;
        button.Content=symbol==null?label:new ShapePath{Data=Geometry.Parse(symbol),Fill=ink,Stroke=ink,
            StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round};
        AutomationProperties.SetName(button,label);
        button.SetResourceReference(FocusVisualStyleProperty,"FocusRing");
        return button;
    }
    public GlassPanel(string name){
        agent=name;
        FlowDirection=Prefs.Current.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        Title="Omvia";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        Background=Brushes.Transparent;AllowsTransparency=true;Topmost=true;
        FontFamily=Brand.Face;Brand.Paint(this,true);
        var area=SystemParameters.WorkArea;
        Width=Math.Min(620,area.Width-44);SizeToContent=SizeToContent.Height;
        Left=area.Left+(area.Width-Width)/2;Top=area.Top+20;
        Allow=Control("Allow once",110,Brand.Ivory,Brand.Ink);
        Deny=Control("Deny",57,Brushes.Transparent,Brand.Ivory);
        Pause=Control("Pause",34,Tint(46,197,201,176),Brand.Ivory,"M1 1H3V12H1Z M8 1H10V12H8Z");
        Resume=Control("Resume",34,Brand.Ivory,Brand.Ink,"M1 0 L11 6 L1 12 Z");
        Stop=Control("Stop",34,Tint(255,51,32,27),Brand.Coral,"M2 0H8Q10 0 10 2V8Q10 10 8 10H2Q0 10 0 8V2Q0 0 2 0Z");
        // A mouse heading for Pause can itself trigger takeover. Never let that same click resume.
        Resume.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(Environment.TickCount64-pausedAt<500)e.Handled=true;
        };
        Stop.Visibility=Pause.Visibility=Resume.Visibility=Visibility.Collapsed;
        var mark=DropMark.Create(DropMark.Olive,26);
        mark.Margin=new Thickness(0,0,14,0);
        row.Children.Add(mark);
        foreach(var b in new[]{Allow,Deny,Stop,Resume,Pause,guide,expand}){
            DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
        }
        var line=new DockPanel();
        var label=Ui.Text(agent,17);label.FontWeight=FontWeights.SemiBold;
        line.Children.Add(label);
        divider.Margin=new Thickness(10,0,10,0);
        divider.Foreground=Brand.Mist;
        divider.FontWeight=FontWeights.Light;
        line.Children.Add(divider);
        Status.FontWeight=FontWeights.Normal;
        Status.TextTrimming=TextTrimming.CharacterEllipsis;
        line.Children.Add(Status);
        Detail.FontWeight=FontWeights.Normal;
        Detail.TextWrapping=TextWrapping.Wrap;
        Detail.Margin=new Thickness(2,5,6,4);
        details.Content=Detail;
        details.MaxHeight=Math.Min(100,area.Height*.16);
        list.MaxHeight=Math.Min(178,area.Height*.25);
        row.Children.Add(line);
        SizeChanged+=(_,_)=>Place();
        glass=new Border{Padding=new Thickness(24,14,18,14),MinHeight=84,
            CornerRadius=new CornerRadius(26),BorderThickness=new Thickness(1),
            BorderBrush=Tint(104,197,201,176),Child=Layout()};
        Width+=32;
        Left-=16;
        Top-=12;
        Content=Surface(glass);
    }
    internal static Grid Surface(UIElement content,Thickness padding){
        var border=new Border{Child=content,Padding=padding,CornerRadius=new CornerRadius(26),
            BorderThickness=new Thickness(1),BorderBrush=Tint(104,197,201,176)};
        return Surface(border);
    }
    static Grid Surface(Border panel){
        var surface=new Grid{Margin=new Thickness(16,12,16,21)};
        surface.Children.Add(Brand.Smoke(panel.CornerRadius));
        // Smoke already carries the rim under glass.
        if(Brand.Glass)panel.BorderBrush=Brushes.Transparent;
        surface.Children.Add(panel);
        return surface;
    }
    public void KeepClearOf(Win.Pt target){
        avoid=target;
        Place();
    }
    void Place(){
        if(avoid is not Win.Pt target||!IsVisible||ActualHeight<=0)return;
        if(placing)return;
        placing=true;
        try{Win.PlaceOn(this,target,true);}
        catch{Command?.Invoke("stop");}
        finally{placing=false;}
    }
    bool placing;
    public void Running(bool paused){
        caution.Visibility=Visibility.Collapsed;
        waiting=paused;live=true;UpdateCursor(!paused);DrawSteps();
        if(paused)pausedAt=Environment.TickCount64;
        Allow.Visibility=Deny.Visibility=Visibility.Collapsed;
        Stop.Visibility=Visibility.Visible;
        Pause.Visibility=paused?Visibility.Collapsed:Visibility.Visible;
        Resume.Visibility=paused?Visibility.Visible:Visibility.Collapsed;
        details.Visibility=Visibility.Collapsed;
        divider.Text="│";divider.FontSize=13;divider.Opacity=.62;
        glass.MinHeight=56;
        glass.Padding=new Thickness(24,10,18,10);
        if(paused){
            Status.Text=Prefs.T("Paused  ·  You have control","متوقف مؤقتًا · التحكم لك");
            AutomationProperties.SetName(Status,"Paused");
        }else Status.ClearValue(AutomationProperties.NameProperty);
    }
    public void Finish(string message,bool ok){
        UpdateCursor(false);
        caution.Visibility=Visibility.Collapsed;
        foreach(var b in new[]{Resume,Pause,Stop,Allow,Deny})b.Visibility=Visibility.Collapsed;
        Status.ClearValue(AutomationProperties.NameProperty);
        Status.Text=ok?Prefs.T("Finished","انتهى"):Prefs.T("Stopped","توقف");
        Detail.Text=message;
        details.Visibility=ok?Visibility.Collapsed:Visibility.Visible;
    }

}
