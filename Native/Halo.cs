using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Controls;
using System.Windows.Shapes;

// Adapted from Freefall v0.6.0, FreefallClient/UI/BuddyViews.swift.
// Copyright (c) 2026 Freefall contributors. See Freefall-LICENSE.txt.
static class DropMark {
    public static Color Ink(string agent)=>(Color)ColorConverter.ConvertFromString(agent is "Codex" or "Local 1"?Prefs.Current.Codex:Prefs.Current.Claude);
    public static FrameworkElement Create(string agent,double size,bool breathe=false){
        bool cyan=agent is "Codex" or "Local 1";
        var canvas=new Canvas{Width=28,Height=28,IsHitTestVisible=false};
        var brush=new LinearGradientBrush{
            StartPoint=new Point(.25,.09),EndPoint=new Point(.74,.96),
            GradientStops={
                new GradientStop(cyan?Color.FromRgb(142,250,249):Color.FromRgb(255,189,95),0),
                new GradientStop(Ink(agent),.57),
                new GradientStop(cyan?Color.FromRgb(18,158,188):Color.FromRgb(242,86,24),1)
            }
        };
        var body=new Path{Data=Geometry.Parse("M3,3 L18.43,7.34 A9,9 0 1 1 7.34,18.43 Z"),
            Fill=brush,Stroke=Brushes.White,StrokeThickness=1.55,StrokeLineJoin=PenLineJoin.Miter};
        var glint=new Ellipse{Width=9,Height=6,Fill=new SolidColorBrush(Color.FromArgb(116,255,255,255)),
            RenderTransformOrigin=new Point(.5,.5),RenderTransform=new RotateTransform(-45)};
        Canvas.SetLeft(glint,8);Canvas.SetTop(glint,9.5);
        canvas.Children.Add(body);canvas.Children.Add(glint);
        canvas.Effect=new DropShadowEffect{Color=Color.FromRgb(15,26,51),BlurRadius=4,ShadowDepth=2,Direction=270,Opacity=.44};
        if(breathe&&Prefs.Animate){
            var scale=new ScaleTransform(1,1,3,3);
            var breath=new DoubleAnimation(1,1.035,TimeSpan.FromSeconds(1.45)){
                EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever};
            scale.BeginAnimation(ScaleTransform.ScaleXProperty,breath);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty,breath);
            canvas.RenderTransform=scale;
        }
        return new Viewbox{Width=size,Height=size,Child=canvas};
    }
}

class Halo:Window {
    public const int Hotspot=48;
    readonly Ellipse ripple=new(){StrokeThickness=1.6,Opacity=0};
    readonly ScaleTransform press=new(1,1,3,3);
    public Halo(string name){
        Title="Omvia pointer";
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;ShowInTaskbar=false;ShowActivated=false;Topmost=true;
        Width=Height=96;Left=Top=-3000;
        var canvas=new Canvas();
        var drop=DropMark.Create(name,28,true);
        drop.RenderTransform=press;
        Canvas.SetLeft(drop,Hotspot-3);Canvas.SetTop(drop,Hotspot-3);
        ripple.Stroke=new SolidColorBrush(DropMark.Ink(name));
        canvas.Children.Add(ripple);canvas.Children.Add(drop);
        Content=canvas;
        SourceInitialized+=(_,_)=>Win.Transparent(this);
    }
    public void Annotate(bool field){
        var canvas=(Canvas)Content;
        var ink=new SolidColorBrush(Color.FromRgb(160,248,248));
        var corners=new Path{Stroke=ink,StrokeThickness=2,
            Data=Geometry.Parse("M23,35 V25 H33 M63,25 H73 V35 M23,61 V71 H33 M63,71 H73 V61"),
            Effect=new DropShadowEffect{BlurRadius=3,ShadowDepth=1}};
        canvas.Children.Add(corners);
        var caption=new Border{Background=new SolidColorBrush(Color.FromArgb(225,14,30,48)),
            CornerRadius=new CornerRadius(8),Padding=new Thickness(7,1,7,1),
            Child=Ui.Text(field?Prefs.T("Field","حقل"):Prefs.T("Here","هنا"),12,ink)};
        caption.Measure(new Size(96,22));
        Canvas.SetLeft(caption,(96-caption.DesiredSize.Width)/2);Canvas.SetTop(caption,2);
        canvas.Children.Add(caption);
    }
    public void SetPaused(bool value){Opacity=value?.88:1;}
    public void Paint(Win.Pt pt,double pulse=-1){
        if(!IsVisible)Show();
        for(int pass=0;pass<2;pass++){
            var dpi=VisualTreeHelper.GetDpi(this);
            int offset=(int)Math.Round(Hotspot*dpi.DpiScaleX);
            if(!Win.SetWindowPos(Win.Handle(this),-1,pt.X-offset,pt.Y-offset,0,0,17))
                throw new Exception("Overlay unavailable");
            if(VisualTreeHelper.GetDpi(this).DpiScaleX==dpi.DpiScaleX)break;
        }
        if(!Prefs.Animate)pulse=-1;
        ripple.Opacity=pulse<0?0:.75*(1-pulse);
        if(pulse>=0){
            double r=9+28*pulse;
            ripple.Width=ripple.Height=2*r;
            Canvas.SetLeft(ripple,Hotspot-r);Canvas.SetTop(ripple,Hotspot-r);
        }
        press.ScaleX=press.ScaleY=pulse<0?1:1-.15*Math.Sin(Math.Min(1,pulse*2)*Math.PI);
    }
}
static class Ui {
    public static readonly SolidColorBrush Dark=new(Color.FromRgb(12,19,34));
    public static TextBlock Text(string text,double size,Brush? ink=null)=>new(){Text=text,FontSize=size,Foreground=ink??Brushes.White,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center};
}
