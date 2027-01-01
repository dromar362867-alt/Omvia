using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media.Effects;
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
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(18));
        border.SetValue(Border.BackgroundProperty,background);
        if(label!="Deny"){
            border.SetValue(Border.BorderBrushProperty,Tint(64,255,255,255));
            border.SetValue(Border.BorderThicknessProperty,new Thickness(.8));
        }
        var host=new FrameworkElementFactory(typeof(ContentPresenter));
        host.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        host.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        border.AppendChild(host);template.VisualTree=border;
        var button=new Button{Width=width,Height=34,Template=template,FontSize=15,
            FontWeight=label=="Deny"?FontWeights.Normal:FontWeights.SemiBold,Foreground=ink,
            Margin=new Thickness(10,0,0,0),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=label};
        label=Local(label);
        button.ToolTip=label;
        button.Content=symbol==null?label:new ShapePath{Data=Geometry.Parse(symbol),Fill=ink,Stroke=ink,
            StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round};
        AutomationProperties.SetName(button,label);
        button.MouseEnter+=(_,_)=>button.Opacity=.80;
        button.MouseLeave+=(_,_)=>button.Opacity=1;
        return button;
    }
    public GlassPanel(string name){
        agent=name;
        FlowDirection=Prefs.Current.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight;
        Title="Omvia";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        Background=Brushes.Transparent;AllowsTransparency=true;Topmost=true;
        FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");
        var area=SystemParameters.WorkArea;
        Width=Math.Min(620,area.Width-44);SizeToContent=SizeToContent.Height;
        Left=area.Left+(area.Width-Width)/2;Top=area.Top+20;
        var light=Tint(225,251,250,250);
        var dark=Tint(255,44,44,54);
        Allow=Control("Allow once",110,light,dark);
        Deny=Control("Deny",57,Brushes.Transparent,Brushes.White);
        Pause=Control("Pause",34,Tint(68,255,255,255),Brushes.White,"M1 1H3V12H1Z M8 1H10V12H8Z");
        Resume=Control("Resume",34,light,dark,"M1 0 L11 6 L1 12 Z");
        Stop=Control("Stop",34,Tint(102,132,54,67),Tint(255,255,159,136),"M2 0H8Q10 0 10 2V8Q10 10 8 10H2Q0 10 0 8V2Q0 0 2 0Z");
        // A mouse heading for Pause can itself trigger takeover. Never let that same click resume.
        Resume.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(Environment.TickCount64-pausedAt<500)e.Handled=true;
        };
        Stop.Visibility=Pause.Visibility=Resume.Visibility=Visibility.Collapsed;
        var mark=DropMark.Create(name,26);
        mark.Margin=new Thickness(0,0,14,0);
        row.Children.Add(mark);
        foreach(var b in new[]{Allow,Deny,Stop,Resume,Pause,guide,expand}){
            DockPanel.SetDock(b,Dock.Right);row.Children.Add(b);
        }
        var line=new DockPanel();
        var label=Ui.Text(agent,17);label.FontWeight=FontWeights.SemiBold;
        line.Children.Add(label);
        divider.Margin=new Thickness(10,0,10,0);
        divider.Foreground=Tint(195,255,255,255);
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
            CornerRadius=new CornerRadius(28),BorderThickness=new Thickness(.95),
            BorderBrush=Tint(138,255,255,255),Child=Layout()};
        Width+=32;
        Left-=16;
        Top-=12;
        Content=Surface(glass);
    }
    internal static Grid Surface(UIElement content,Thickness padding){
        var border=new Border{Child=content,Padding=padding,CornerRadius=new CornerRadius(28),
            BorderThickness=new Thickness(.95),BorderBrush=Tint(138,255,255,255)};
        return Surface(border);
    }
    static Grid Surface(Border panel){
        var surface=new Grid{Margin=new Thickness(16,12,16,21)};
        surface.Children.Add(new Border{CornerRadius=panel.CornerRadius,Background=Tint(35,25,28,48),
            Effect=new DropShadowEffect{ShadowDepth=6,BlurRadius=15,Opacity=.6,Direction=270}});
        panel.Background=SystemParameters.HighContrast||!Prefs.Current.Glass?new SolidColorBrush(Color.FromRgb(43,48,69)):new LinearGradientBrush(
            Color.FromArgb(193,79,83,104),Color.FromArgb(218,49,54,77),72);
        surface.Children.Add(panel);
        return surface;
    }
    public void KeepClearOf(Win.Pt target){
        avoid=target;
        Place();
    }
    void Place(){
        if(avoid is not Win.Pt target||!IsVisible||ActualHeight<=0)return;
        // WPF layout uses DIPs while the desktop point is in physical pixels.
        var area=SystemParameters.WorkArea;
        var top=area.Top+8;
        var bottom=Math.Max(top,area.Bottom-ActualHeight-8);
        var local=PointFromScreen(new Point(target.X,target.Y));
        var y=local.Y+Top;
        bool hits=local.X>=-10&&local.X<=ActualWidth+10&&y>=top-12&&y<=top+ActualHeight+12;
        var next=hits?bottom:top;
        if(Math.Abs(Top-next)>0.5)Top=next;
    }
    public void Running(bool paused){
        caution.Visibility=Visibility.Collapsed;
        waiting=paused;live=true;DrawSteps();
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
        caution.Visibility=Visibility.Collapsed;
        foreach(var b in new[]{Resume,Pause,Stop,Allow,Deny})b.Visibility=Visibility.Collapsed;
        Status.ClearValue(AutomationProperties.NameProperty);
        Status.Text=ok?Prefs.T("Finished","انتهى"):Prefs.T("Stopped","توقف");
        Detail.Text=message;
        details.Visibility=ok?Visibility.Collapsed:Visibility.Visible;
    }

}
