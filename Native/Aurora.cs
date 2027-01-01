using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

// Keep the middle of the display free of overlay surfaces and input hooks.
sealed class Aurora : IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct Info { public int size; public Win.Box screen,work; public uint flags; }
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(Win.Pt p,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(nint monitor,ref Info info);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint h);
    readonly List<Window> edges=new();
    readonly Color[] colors;
    public Aurora(){
        colors=new[]{Color.FromRgb(137,155,93),Color.FromRgb(214,223,175),
            Color.FromRgb(248,246,219),Color.FromRgb(162,181,116)};
    }
    // Unroll the monitor perimeter clockwise, starting at the side nearest the island.
    // The two fronts meet on the opposite side. No window covers the center.
    public void Observe(Win.Pt origin,nint island){
        Show(origin,island);
        if(!Prefs.Animate)return;
        var info=new Info{size=Marshal.SizeOf<Info>()};
        if(!GetMonitorInfo(MonitorFromPoint(origin,2),ref info))throw new InvalidOperationException();
        var s=info.screen;
        double w=s.Right-s.Left,h=s.Bottom-s.Top,p=2*(w+h);
        double x=Math.Clamp(origin.X-s.Left,0,w),y=Math.Clamp(origin.Y-s.Top,0,h);
        double nearest=Math.Min(Math.Min(x,w-x),Math.Min(y,h-y));
        double start=nearest==y?x:nearest==w-x?w+y:nearest==h-y?w+h+w-x:p-y;
        double[] offset={0,w,w+h,w+h+w};
        for(int side=0;side<4;side++){

            bool horizontal=side%2==0;
            double length=horizontal?w:h;
            double anchor=start-offset[side];
            if(anchor>length/2+p/2)anchor-=p;
            if(anchor<length/2-p/2)anchor+=p;
            if(side>=2)anchor=length-anchor;

            // A feathered front, delayed by the shortest perimeter distance in either direction.
            // The gradient is applied outside the existing inward fade, preserving its soft edge.
            var front=new LinearGradientBrush{StartPoint=new Point(0,0),
                EndPoint=horizontal?new Point(1,0):new Point(0,1)};
            for(int k=0;k<=32;k++){
                double at=k/32d;
                double delta=Math.Abs(at*length-anchor);
                double distance=Math.Clamp(Math.Min(delta,p-delta)/(p/2),0,1);
                var stop=new GradientStop(Colors.Transparent,at);
                front.GradientStops.Add(stop);
                var reveal=new ColorAnimation(Colors.Transparent,Colors.White,TimeSpan.FromMilliseconds(180)){
                    BeginTime=TimeSpan.FromMilliseconds(1040*(1-Math.Pow(1-distance,.72))),
                    EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
                Timeline.SetDesiredFrameRate(reveal,30);
                stop.BeginAnimation(GradientStop.ColorProperty,reveal);
            }
            edges[side].OpacityMask=front;
        }
    }
    public void Intensity(bool busy){
        foreach(var edge in edges){
            double value=busy?1:.68;
            if(Prefs.Animate)edge.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(value,TimeSpan.FromMilliseconds(280)));
            else edge.Opacity=value;
        }
    }
    public Aurora(string name){
        // Physical pointer requests are exclusive, so their edge light is always olive.
        var own=DropMark.Tint(name);
        colors=new[]{own,Color.FromRgb(197,201,176),own,Color.FromRgb(248,248,245)};
    }
    public void Show(Win.Pt point,nint target){
        if(edges.Count>0)return;
        var info=new Info{size=Marshal.SizeOf<Info>()};
        if(!GetMonitorInfo(MonitorFromPoint(point,2),ref info))throw new Exception("Display unavailable");
        var s=info.screen;
        int w=s.Right-s.Left,h=s.Bottom-s.Top,d=Math.Max(28,(int)(GetDpiForWindow(target)*.38));
        Edge(s.Left,s.Top,w,d,0);
        Edge(s.Right-d,s.Top,d,h,1);
        Edge(s.Left,s.Bottom-d,w,d,2);
        Edge(s.Left,s.Top,d,h,3);
    }
    void Edge(int x,int y,int width,int height,int side){
        var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),
            EndPoint=side%2==0?new Point(1,0):new Point(0,1),SpreadMethod=GradientSpreadMethod.Repeat};
        for(int i=0;i<=4;i++){
            var stop=new GradientStop(colors[(i+side)%4],i/4.0);
            gradient.GradientStops.Add(stop);
            if(i>0&&i<4&&Prefs.Animate){
                var shift=new DoubleAnimation(i/4.0-.085,i/4.0+.085,TimeSpan.FromSeconds(2.2+side*.22+i*.23)){
                    AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
                Timeline.SetDesiredFrameRate(shift,30);
                stop.BeginAnimation(GradientStop.OffsetProperty,shift);
            }
        }
        Point[] across={new(0,1),new(0,0),new(0,0),new(1,0)};
        Point[] from={new(0,0),new(1,0),new(0,1),new(0,0)};
        var fade=new LinearGradientBrush{StartPoint=from[side],EndPoint=across[side]};
        foreach(var (offset,alpha) in new (double,byte)[]{(0,255),(.075,238),(.14,145),(.38,63),(.72,18),(1,0)})
            fade.GradientStops.Add(new GradientStop(Color.FromArgb(alpha,255,255,255),offset));
        var window=new Window{Title="Omvia Aurora",Topmost=true,WindowStyle=WindowStyle.None,
            ShowActivated=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
            Background=Brushes.Transparent,Left=-4000,Top=-4000,Width=1,Height=1,
            Content=new Rectangle{Fill=gradient,OpacityMask=fade,IsHitTestVisible=false}};
        window.SourceInitialized+=(_,_)=>Win.Transparent(window);
        edges.Add(window);
        window.Show();
        if(!Win.SetWindowPos(Win.Handle(window),-1,x,y,width,height,16))
            throw new Exception("Could not place the activity indicator");
    }
    public void Dim(bool paused){
        foreach(var edge in edges)edge.Opacity=paused?.34:1;
    }
    public void Dispose(){
        foreach(var edge in edges)edge.Close();
        edges.Clear();
    }
}
