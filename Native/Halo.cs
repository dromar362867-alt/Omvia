using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Shapes;

// Adapted from Freefall v0.6.0, FreefallClient/UI/BuddyViews.swift.
// Copyright (c) 2026 Freefall contributors. See Freefall-LICENSE.txt.
static class DropMark {
    // Account badges continue to respect the separate user-selected identity colours.
    public static Color Ink(string agent)=>(Color)ColorConverter.ConvertFromString(agent is "Codex" or "Local 1"?Prefs.Current.Codex:Prefs.Current.Claude);
    public static Color Tint(string agent,bool paired=false)=>paired?agent switch{
        "Codex" or "GPT" or "ChatGPT" or "Local 1"=>Color.FromRgb(74,159,255),
        "Claude" or "Claude Desktop" or "Local 2"=>Color.FromRgb(255,145,61),
        _=>Olive
    }:Olive;
    public static readonly Color Olive=Color.FromRgb(155,177,104);
    static Color Mix(Color c,byte other,double amount){
        byte M(byte v)=>(byte)Math.Round(v+(other-v)*amount);
        return Color.FromRgb(M(c.R),M(c.G),M(c.B));
    }
    public static RadialGradientBrush Light(Color c){
        var glow=new RadialGradientBrush();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(176,c.R,c.G,c.B),0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(78,c.R,c.G,c.B),.38));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,c.R,c.G,c.B),1));
        glow.Freeze();return glow;
    }
    public static FrameworkElement Create(Color c,double size,bool breathe=false){
        var canvas=new Canvas{Width=32,Height=32,IsHitTestVisible=false,FlowDirection=FlowDirection.LeftToRight};
        var glow=new Ellipse{Width=72,Height=72,Fill=Light(c)};
        Canvas.SetLeft(glow,-19);Canvas.SetTop(glow,-19);
        canvas.Children.Add(glow);
        var surface=new LinearGradientBrush{StartPoint=new Point(.25,0),EndPoint=new Point(.78,1),
            GradientStops={new GradientStop(Mix(c,255,.68),0),new GradientStop(c,.46),new GradientStop(Mix(c,0,.43),1)}};
        // The tip remains fixed at (3,3), even during a press. A curved fold catches the light.
        var body=new Path{Data=Geometry.Parse("M3,3 L24,9 C32,11.5 31,22 24,27 C17,32 10,28 8,22 Z"),
            Fill=surface,Stroke=Brand.Ivory,StrokeThickness=1.45,StrokeLineJoin=PenLineJoin.Round,
            Effect=new DropShadowEffect{Color=Colors.Black,BlurRadius=4,ShadowDepth=1,Opacity=.7}};
        canvas.Children.Add(body);
        canvas.Children.Add(new Path{Data=Geometry.Parse("M9,23 C15,25 26,20 28,13 C30,22 19,34 9,23"),
            Fill=new SolidColorBrush(Color.FromArgb(90,255,255,245))});
        var pearl=new Ellipse{Width=5.5,Height=5.5,Fill=Brand.Ivory};
        Canvas.SetLeft(pearl,14.5);Canvas.SetTop(pearl,14.5);canvas.Children.Add(pearl);
        if(breathe&&Prefs.Animate){
            var fade=new DoubleAnimation(.66,1,TimeSpan.FromSeconds(1.55)){
                AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
            Timeline.SetDesiredFrameRate(fade,24);glow.BeginAnimation(UIElement.OpacityProperty,fade);
        }
        return new Viewbox{Width=size,Height=size,Child=canvas,IsHitTestVisible=false,FlowDirection=FlowDirection.LeftToRight};
    }
}

// A short, bounded history of Omvia's own display coordinates, never a pointer hook.
sealed class AuraTrail:FrameworkElement {
    const int Lifetime=285;
    readonly Queue<(Win.Pt point,long time)> samples=new();
    Win.Pt head;
    double scale;
    Brush light=DropMark.Light(DropMark.Olive);
    public void Tint(Color color)=>light=DropMark.Light(color);
    public void Clear(){
        CompositionTarget.Rendering-=Frame;
        samples.Clear();InvalidateVisual();
    }
    public void Move(Win.Pt pt,double dpi){
        long now=Environment.TickCount64;
        if(samples.Count!=0&&(dpi!=scale||Math.Abs(pt.X-head.X)+Math.Abs(pt.Y-head.Y)>400*dpi))Clear();
        if(samples.Count!=0&&pt==head)return;
        head=pt;scale=dpi;
        if(samples.Count==0)CompositionTarget.Rendering+=Frame;
        if(samples.Count==64)samples.Dequeue();
        samples.Enqueue((pt,now));InvalidateVisual();
    }
    void Frame(object? sender,EventArgs e){
        long cutoff=Environment.TickCount64-Lifetime;
        while(samples.TryPeek(out var first)&&first.time<=cutoff)samples.Dequeue();
        if(samples.Count==0||!IsVisible)Clear();else InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        if(samples.Count<2)return;
        // Interpolate at a fixed distance so high frame rates never make the trail brighter.
        long now=Environment.TickCount64;
        Point previous=default;
        double age=0,remaining=0;
        bool first=true;
        foreach(var sample in samples){
            var point=new Point((sample.point.X-head.X)/scale,(sample.point.Y-head.Y)/scale);
            double strength=Math.Clamp(1-(now-sample.time)/(double)Lifetime,0,1);
            if(!first){
                var segment=point-previous;
                double length=segment.Length;
                for(;remaining<length;remaining+=3){
                    double t=remaining/length;
                    var offset=previous+segment*t;
                    double a=(age+(strength-age)*t)*Math.Clamp(1-((Vector)offset).Length/128,0,1);
                    if(a<.02)continue;
                    double radius=8+13*a;
                    dc.PushOpacity(.23*a);
                    dc.DrawEllipse(light,null,new Point(Halo.Hotspot+13+offset.X,Halo.Hotspot+13+offset.Y),radius,radius);
                    dc.Pop();
                }
                remaining-=length;
            }
            first=false;previous=point;age=strength;
        }
    }
}

class Halo:Window {
    public const int Hotspot=164;
    readonly Ellipse ripple=new(){StrokeThickness=1.6,Opacity=0};
    readonly ScaleTransform press=new(1,1,3,3);
    readonly Canvas canvas=new(){Width=96,Height=96};
    readonly AuraTrail trail=new();
    readonly Border marker=new(){RenderTransformOrigin=new Point(0,0)};
    readonly string agent;
    Color tint;
    bool paused;
    public Halo(string name){
        agent=name;
        Title="Omvia pointer";
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        Width=Height=2*Hotspot;Left=Top=-3000;
        var layer=new Grid{IsHitTestVisible=false};
        layer.Children.Add(trail);layer.Children.Add(canvas);
        marker.RenderTransform=press;
        Canvas.SetLeft(marker,45);Canvas.SetTop(marker,45);
        canvas.Children.Add(ripple);canvas.Children.Add(marker);
        SetPair(false);
        Content=layer;
        SourceInitialized+=(_,_)=>Win.Transparent(this);
        IsVisibleChanged+=(_,_)=>{if(!IsVisible)trail.Clear();};
        Closed+=(_,_)=>trail.Clear();
    }
    public void SetPair(bool paired){
        var color=DropMark.Tint(agent,paired);
        if(tint==color)return;
        tint=color;
        marker.Child=DropMark.Create(color,32,true);
        ripple.Stroke=new SolidColorBrush(color);
        trail.Tint(color);
    }
    public void Annotate(bool field){
        var ink=Brand.Ivory;
        var corners=new Path{Stroke=ink,StrokeThickness=2,
            Data=Geometry.Parse("M23,35 V25 H33 M63,25 H73 V35 M23,61 V71 H33 M63,71 H73 V61"),
            Effect=new DropShadowEffect{BlurRadius=3,ShadowDepth=1}};
        canvas.Children.Add(corners);
        var caption=new Border{Background=new SolidColorBrush(Color.FromArgb(236,16,17,15)),
            CornerRadius=new CornerRadius(8),Padding=new Thickness(7,1,7,1),
            Child=Ui.Text(field?Prefs.T("Field","حقل"):Prefs.T("Here","هنا"),12,ink)};
        caption.Measure(new Size(96,22));
        Canvas.SetLeft(caption,(96-caption.DesiredSize.Width)/2);Canvas.SetTop(caption,2);
        canvas.Children.Add(caption);
    }
    public void SetPaused(bool value){paused=value;if(value)trail.Clear();Opacity=value?.88:1;}
    public void Paint(Win.Pt pt,double pulse=-1){
        if(!IsVisible)Show();
        for(int pass=0;pass<2;pass++){
            var dpi=VisualTreeHelper.GetDpi(this);
            int offset=(int)Math.Round(Hotspot*dpi.DpiScaleX);
            if(!Win.SetWindowPos(Win.Handle(this),-1,pt.X-offset,pt.Y-offset,0,0,17))
                throw new Exception("Overlay unavailable");
            if(VisualTreeHelper.GetDpi(this).DpiScaleX==dpi.DpiScaleX)break;
        }
        if(!Prefs.Animate||paused){pulse=-1;trail.Clear();}
        else trail.Move(pt,VisualTreeHelper.GetDpi(this).DpiScaleX);
        ripple.Opacity=pulse<0?0:.75*(1-pulse);
        if(pulse>=0){
            double r=9+28*pulse;
            ripple.Width=ripple.Height=2*r;
            Canvas.SetLeft(ripple,48-r);Canvas.SetTop(ripple,48-r);
        }
        press.ScaleX=press.ScaleY=pulse<0?1:1-.15*Math.Sin(Math.Min(1,pulse*2)*Math.PI);
    }
}
static class Ui {
    public static readonly SolidColorBrush Dark=new(Color.FromRgb(16,17,15));
    public static TextBlock Text(string text,double size,Brush? ink=null)=>new(){Text=text,FontSize=size,Foreground=ink??Brand.Ivory,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center};
}
