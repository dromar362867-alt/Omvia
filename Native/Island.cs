using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

// Sizes in DIPs. The anchor and monitor bounds use the same physical coordinates as Win32.
sealed class Island : Window {
    [DllImport("gdi32.dll")] static extern nint CreateRoundRectRgn(int x,int y,int right,int bottom,int w,int h);
    [DllImport("user32.dll")] static extern int SetWindowRgn(nint hwnd,nint region,bool redraw);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint value);
    public Action<bool,bool,bool,bool> Display=delegate{};
    public Action<int> Meter=delegate{};
    public Action Wake=delegate{};
    public Action Repositioned=delegate{};
    public Win.Pt? Anchor;
    bool dragging;
    // A captioned acrylic HWND has a system minimum width. Animate its native region
    // instead, so the invisible sides accept no input and the logo stays centered.
    static readonly DependencyProperty SpanProperty=DependencyProperty.Register("Span",typeof(double),typeof(Island),
        new PropertyMetadata(456d,(d,_)=>((Island)d).Place()));
    public double Span=>(double)GetValue(SpanProperty);
    public FrameworkElement? Bar;
    bool circle;
    public Win.Pt Center {
        get{var b=Win.Bounds(Win.Handle(this));return new((b.Left+b.Right)/2,(b.Top+b.Bottom)/2);}
    }
    public void Morph(double width,Action? completed=null){
        if(!Prefs.Animate||!IsLoaded){BeginAnimation(SpanProperty,null);SetValue(SpanProperty,width);completed?.Invoke();return;}
        var tween=new DoubleAnimation(Span,width,TimeSpan.FromMilliseconds(260)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
        Timeline.SetDesiredFrameRate(tween,45);
        if(completed!=null)tween.Completed+=(_,_)=>{if(IsVisible)completed();};
        BeginAnimation(SpanProperty,tween);
    }
    public void Place(bool snap=false){
        if(!IsLoaded||dragging)return;
        var hwnd=Win.Handle(this);
        var bounds=Win.Bounds(hwnd);
        int w=bounds.Right-bounds.Left,h=bounds.Bottom-bounds.Top;
        if(w<=0||h<=0)return;
        double scale=VisualTreeHelper.GetDpi(this).DpiScaleX;
        int inset=Math.Max(0,(w-(int)Math.Round(Span*scale))/2);
        if(Bar!=null)Bar.Width=Math.Max(48,Span-12);
        int gap=(int)(12*scale),limit=gap*2;
        var work=Win.WorkAt(Anchor??Center);
        int middle=(work.Left+work.Right)/2;
        var origin=Anchor??new Win.Pt(middle,work.Top+gap);
        int x=origin.X-w/2,y=origin.Y;
        if(snap){
            if(Math.Abs(origin.X-middle)<=limit)x=middle-w/2;
            else if(x+inset<=work.Left+gap+limit)x=work.Left+gap-inset;
            else if(x+w-inset>=work.Right-gap-limit)x=work.Right-gap-w+inset;
            if(y<=work.Top+gap+limit)y=work.Top+gap;
            else if(y+h>=work.Bottom-gap-limit)y=work.Bottom-gap-h;
            else if(Math.Abs(y+h/2-(work.Top+work.Bottom)/2)<limit)y=(work.Top+work.Bottom-h)/2;
        }
        x=Math.Clamp(x,work.Left-inset,Math.Max(work.Left-inset,work.Right-w+inset));
        y=Math.Clamp(y,work.Top,Math.Max(work.Top,work.Bottom-h));
        if(snap||Anchor==null)Anchor=new(x+w/2,y);
        if(bounds.Left!=x||bounds.Top!=y)Win.SetWindowPos(hwnd,0,x,y,0,0,0x15);
        int d=Math.Min(Math.Min(h,w),(int)(60*scale));
        if(circle!=(inset>0)){
            circle=inset>0;
            Brand.IslandBackdrop(this,!circle);
            if(!circle)SetWindowRgn(hwnd,0,true);
        }
        if(!circle)return;
        var region=CreateRoundRectRgn(inset,0,w-inset+1,h+1,d,d);
        if(region!=0&&SetWindowRgn(hwnd,region,true)==0)DeleteObject(region);
    }
    public void Grip(Button grip){
        Point? start=null;
        grip.PreviewMouseLeftButtonDown+=(_,e)=>start=e.GetPosition(this);
        grip.PreviewMouseLeftButtonUp+=(_,_)=>start=null;
        grip.PreviewMouseMove+=(_,e)=>{
            if(start is not Point at||dragging||e.LeftButton!=MouseButtonState.Pressed||
                (e.GetPosition(this)-at).Length<5)return;
            start=null;e.Handled=true;grip.ReleaseMouseCapture();
            dragging=true;
            try{DragMove();}
            finally{
                dragging=false;
                if(IsVisible){
                    var b=Win.Bounds(Win.Handle(this));Anchor=new((b.Left+b.Right)/2,b.Top);
                    Place(true);Repositioned();
                }
            }
        };
        // SizeToContent raises SizeChanged before the native frame is resized.
        // Reclip after WM_SIZE so the next row and its Stop control are never cut off.
        SizeChanged+=(_,_)=>Dispatcher.BeginInvoke(()=>{if(IsVisible)Place();},DispatcherPriority.Loaded);
        DpiChanged+=(_,_)=>Dispatcher.BeginInvoke(()=>{if(IsVisible)Place();},DispatcherPriority.Loaded);
    }
}
