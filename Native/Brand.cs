using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

// Palette, native chrome and motion shared by every Omvia surface. Control templates live in Theme.xaml.
static class Brand {
    [StructLayout(LayoutKind.Sequential)] record struct Margins(int Left,int Right,int Top,int Bottom);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint window,int attribute,ref int value,int size);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(nint window,ref Margins margins);
    public static readonly FontFamily Face=new("Segoe UI Variable Text, Segoe UI"),Display=new("Segoe UI Variable Display, Segoe UI");
    public static readonly Brush Ink=Hex("#10110F"),Ivory=Hex("#F8F8F5"),Sage=Hex("#C5C9B0"),Mist=Hex("#BEBFBA"),
        Amber=Hex("#EBCB8F"),Coral=Hex("#F2AD99");
    static ResourceDictionary? styles;
    static Brush Hex(string value){
        var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        brush.Freeze();return brush;
    }
    // Any element can carry its own palette, so ink rails and overlays keep the artwork on ink in the light theme.
    public static void Paint(FrameworkElement root,bool dark){
        styles??=new ResourceDictionary{Source=new Uri("pack://application:,,,/Theme.xaml")};
        if(!root.Resources.MergedDictionaries.Contains(styles))root.Resources.MergedDictionaries.Add(styles);
        void Set(string key,string day,string night,Brush contrast)=>
            root.Resources[key]=SystemParameters.HighContrast?contrast:Hex(dark?night:day);
        Brush text=SystemColors.WindowTextBrush,field=SystemColors.WindowBrush;
        // Scene tints the whole window, Pane is a sheet on it, Rim its edge and Gleam the lit edge of a button.
        // Smoke is charcoal for artwork in a light window, Float the same for panels without a blur behind them.
        // These are the opaque values. Popups, Stop and text being approved keep theirs under glass.
        root.Resources["Dark"]=dark;
        Set("Scene","#F3F3F3","#1A1A1A",field);
        Set("Pane","#FFFFFF","#242424",field);
        Set("Smoke","#1C1C1C","#1C1C1C",field);
        Set("Float","#1C1C1C","#1C1C1C",Ink);
        Set("Rim","#DADADA","#3A3A3A",text);
        root.Resources["Gleam"]=Brushes.Transparent;
        Set("Ink","#10110F","#F8F8F5",text);
        Set("Slate","#444444","#D4D4D4",text);
        Set("Card","#FFFFFF","#242424",field);
        Set("Well","#FCFCFC","#161616",field);
        Set("Chip","#E8E8E8","#323232",field);
        Set("Line","#DADADA","#3A3A3A",text);
        Set("Edge","#7A7A7A","#8A8A8A",text);
        Set("Accent","#5C634A","#C5C9B0",SystemColors.HighlightBrush);
        Set("Solid","#10110F","#F8F8F5",SystemColors.HighlightBrush);
        Set("OnSolid","#F8F8F5","#10110F",SystemColors.HighlightTextBrush);
        Set("StopInk","#8A2C18","#F2AD99",text);
        Set("StopFill","#FBEDE8","#33201B",field);
        Set("StopEdge","#B9654E","#9A5C4A",text);
        if(!Glass)return;
        // Neutral tints over the Windows acrylic, which does the blurring. Scene mutes strong colors behind the window.
        // Dark sheets and chips are charcoal rather than white, so stacking them never brightens what is behind text.
        void Thin(string key,string day,string night)=>root.Resources[key]=Hex(dark?night:day);
        Thin("Scene","#99F7F7F7","#99151515");
        Thin("Pane","#99FFFFFF","#66262626");
        Thin("Smoke","#CC1C1C1C","#CC1C1C1C");
        Thin("Float","#E81C1C1C","#E81C1C1C");
        Thin("Rim","#29000000","#2EFFFFFF");
        Thin("Gleam","#66FFFFFF","#14FFFFFF");
        Thin("Well","#B3FFFFFF","#59000000");
        Thin("Chip","#99E4E4E4","#99343434");
        Thin("Line","#1F000000","#24FFFFFF");
    }
    // Acrylic behind a whole window needs Windows 11 22H2. A refusal turns glass off for the session.
    static bool acrylic=OperatingSystem.IsWindowsVersionAtLeast(10,0,22621),clear=Clear();
    static (bool,bool) seen=(Glass,SystemParameters.HighContrast);
    static bool Clear()=>Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","EnableTransparency",1) is not 0;
    public static bool Glass=>acrylic&&clear&&Prefs.Current.Glass&&!SystemParameters.HighContrast;
    // Charcoal for approval panels that float over other apps. Nearly opaque on purpose: nothing blurs what is behind
    // a layered window, and a request must read clearly over anything. Its shadow never rasterizes the text above it.
    public static Border Smoke(CornerRadius corner){
        var back=new Border{CornerRadius=corner,BorderThickness=new Thickness(1),
            Effect=new DropShadowEffect{BlurRadius=20,ShadowDepth=5,Direction=270,Opacity=.45}};
        back.SetResourceReference(Border.BackgroundProperty,"Float");
        back.SetResourceReference(Border.BorderBrushProperty,"Rim");
        return back;
    }
    public static void Dress(Window window,bool dark){
        Paint(window,dark);
        window.SetResourceReference(Control.BackgroundProperty,"Scene");
        window.SetResourceReference(Control.ForegroundProperty,"Ink");
        window.FontFamily=Face;
        window.Icon=Mark(false);
        if(Win.Handle(window)!=0)Frost(window);
        else window.SourceInitialized+=(_,_)=>{
            Frost(window);
            HwndSource.FromHwnd(Win.Handle(window)).AddHook(Hook);
        };
    }
    // Windows draws the live blur itself. Omvia never reads a pixel of what is behind it.
    public static void IslandBackdrop(Window window,bool active){
        if(active){Frost(window);return;}
        nint h=Win.Handle(window);
        int off=1;
        DwmSetWindowAttribute(h,38,ref off,4);
        Margins none=default;DwmExtendFrameIntoClientArea(h,ref none);
        HwndSource.FromHwnd(h).CompositionTarget.BackgroundColor=Color.FromRgb(32,32,32);
    }
    static void Frost(Window window){
        nint handle=Win.Handle(window);
        bool dark=window.Resources["Dark"] is true,glass=Glass,contrast=SystemParameters.HighContrast;
        // 3 is Desktop Acrylic, 1 is none. Older versions refuse what they do not know and keep their default.
        int material=glass?3:1;
        var sheet=glass?new Margins(-1,-1,-1,-1):default;
        int result=DwmSetWindowAttribute(handle,38,ref material,4);
        if(result==0)result=DwmExtendFrameIntoClientArea(handle,ref sheet);
        if(glass&&result!=0){acrylic=false;Refresh();Repaint(window);Frost(window);return;}
        HwndSource.FromHwnd(handle).CompositionTarget.BackgroundColor=glass?Colors.Transparent:SystemColors.WindowColor;
        // The title bar stays native. Colors are BGR and -1 is the system default, which lets the acrylic through.
        int on=dark&&!contrast?1:0,paper=glass||contrast?-1:dark?0x1A1A1A:0xF3F3F3,ink=contrast?-1:dark?0xF5F8F8:0x0F1110;
        DwmSetWindowAttribute(handle,20,ref on,4);
        DwmSetWindowAttribute(handle,35,ref paper,4);
        DwmSetWindowAttribute(handle,36,ref ink,4);
    }
    static nint Hook(nint handle,int message,nint wide,nint extra,ref bool handled){
        // Transparency or High Contrast may have been switched in Windows.
        if(message is 0x1A or 0x31A)Application.Current?.Dispatcher.BeginInvoke(()=>{clear=Clear();Refresh();});
        return 0;
    }
    // Repaints every open window after glass or High Contrast is switched.
    public static void Refresh(){
        var now=(Glass,SystemParameters.HighContrast);
        if(now==seen||Application.Current==null)return;
        seen=now;
        foreach(Window window in Application.Current.Windows){
            Repaint(window);
            if(!window.AllowsTransparency&&window.Resources["Dark"] is bool&&Win.Handle(window)!=0)Frost(window);
        }
    }
    static void Repaint(DependencyObject part){
        if(part is FrameworkElement element&&element.Resources["Dark"] is bool dark)Paint(element,dark);
        foreach(var child in LogicalTreeHelper.GetChildren(part))if(child is DependencyObject next)Repaint(next);
    }
    public static BitmapSource Mark(bool active,int size=64){
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen()){
            dc.DrawRoundedRectangle(Ink,null,new Rect(0,0,size,size),size*.24,size*.24);
            dc.DrawImage(active?Art.Active:Art.Idle,new Rect(size*.05,size*.05,size*.9,size*.9));
        }
        var image=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);
        image.Render(visual);image.Freeze();return image;
    }
    public static void Fade(UIElement element,double to,int milliseconds=380){
        if(!Prefs.Animate){element.BeginAnimation(UIElement.OpacityProperty,null);element.Opacity=to;return;}
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(to,TimeSpan.FromMilliseconds(milliseconds)){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    public static void Breathe(UIElement element){
        if(!Prefs.Animate){Fade(element,.4);return;}
        var breath=new DoubleAnimation(.12,.55,TimeSpan.FromSeconds(1.7)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,
            EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
        Timeline.SetDesiredFrameRate(breath,30);
        element.BeginAnimation(UIElement.OpacityProperty,breath);
    }
    // One short rise when content is replaced. Never delays input.
    public static void Enter(FrameworkElement element,int milliseconds=220){
        if(!Prefs.Animate)return;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        var span=TimeSpan.FromMilliseconds(milliseconds);
        var rise=new TranslateTransform();
        element.RenderTransform=rise;
        rise.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(8,0,span){EasingFunction=ease});
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.25,1,span){EasingFunction=ease});
    }
    public static Ellipse Glow(double size){
        var light=new RadialGradientBrush(Color.FromArgb(150,255,243,214),Color.FromArgb(0,255,243,214));
        light.Freeze();
        return new Ellipse{Width=size,Height=size,Fill=light,Opacity=0};
    }
    // A quiet bead in the color chosen for that assistant in Settings.
    public static FrameworkElement Agent(string name,double size){
        var bead=new Grid{Width=size,Height=size,IsHitTestVisible=false};
        bead.Children.Add(new Ellipse{Stroke=Sage,StrokeThickness=1.2,Opacity=.75});
        bead.Children.Add(new Ellipse{Width=size*.36,Height=size*.36,Fill=new SolidColorBrush(DropMark.Ink(name))});
        return bead;
    }
}

// One flat sheet of glass.
sealed class Pane:Border {
    public Pane(){
        CornerRadius=new CornerRadius(20);BorderThickness=new Thickness(1);
        SetResourceReference(BackgroundProperty,"Pane");
        SetResourceReference(BorderBrushProperty,"Rim");
    }
}

// The ribbon is an empty loop at rest. The ivory core appears only while something is active.
sealed class Loop:Viewbox {
    readonly Image rest=Layer(Art.Idle),lit=Layer(Art.Active);
    readonly Ellipse glow=Brand.Glow(300);
    bool active;
    static Image Layer(BitmapSource art){
        var image=new Image{Source=art,Width=830,Height=830,Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        return image;
    }
    public Loop(double size=double.NaN,bool orbit=false){
        Width=Height=size;
        FlowDirection=FlowDirection.LeftToRight;IsHitTestVisible=false;
        lit.Opacity=0;
        if(orbit){
            // Only the ribbon rotates. Reveal the approved pearl through a stationary aperture.
            lit.Clip=new EllipseGeometry(new Point(416,412),140,140);
            var turn=new RotateTransform();
            rest.RenderTransformOrigin=new Point(.5,.5);rest.RenderTransform=turn;
            rest.CacheMode=new BitmapCache(.25);
            IsVisibleChanged+=(_,_)=>{
                turn.BeginAnimation(RotateTransform.AngleProperty,null);
                if(!IsVisible||!Prefs.Animate)return;
                var rotation=new DoubleAnimation(0,360,TimeSpan.FromSeconds(32)){RepeatBehavior=RepeatBehavior.Forever};
                Timeline.SetDesiredFrameRate(rotation,30);
                turn.BeginAnimation(RotateTransform.AngleProperty,rotation);
            };
        }
        Canvas.SetLeft(glow,266);Canvas.SetTop(glow,261);
        var stage=new Canvas{Width=830,Height=830};
        stage.Children.Add(rest);stage.Children.Add(glow);stage.Children.Add(lit);
        Child=stage;
        Loaded+=(_,_)=>{if(active)Brand.Breathe(glow);};
        Unloaded+=(_,_)=>glow.BeginAnimation(OpacityProperty,null);
    }
    public bool Active {
        get=>active;
        set{
            if(active==value)return;
            active=value;
            if(lit.Clip==null)Brand.Fade(rest,value?0:1);
            else if(Prefs.Animate){
                lit.RenderTransformOrigin=new Point(.5,.5);
                var scale=new ScaleTransform();lit.RenderTransform=scale;
                var arrive=new DoubleAnimation(value?.38:1,value?1:.38,TimeSpan.FromMilliseconds(value?440:300)){
                    EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,arrive);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,arrive);
            }else lit.RenderTransform=Transform.Identity;
            Brand.Fade(lit,value?1:0);
            if(value)Brand.Breathe(glow);else Brand.Fade(glow,0);
        }
    }
}

// Proportions come from the approved sheet. Both pearls light together.
sealed class Lockup:Viewbox {
    readonly Loop loop=new(274);
    readonly Ellipse dot=Brand.Glow(110);
    public Lockup(double width){
        Width=width;FlowDirection=FlowDirection.LeftToRight;IsHitTestVisible=false;
        HorizontalAlignment=HorizontalAlignment.Left;
        var word=new Image{Source=Art.Wordmark,Width=732,Height=192,Stretch=Stretch.Fill};
        RenderOptions.SetBitmapScalingMode(word,BitmapScalingMode.HighQuality);
        Canvas.SetLeft(loop,2);Canvas.SetTop(loop,4);
        Canvas.SetLeft(word,317);Canvas.SetTop(word,27);
        Canvas.SetLeft(dot,814);Canvas.SetTop(dot,8);
        var stage=new Canvas{Width=1049,Height=282};
        stage.Children.Add(loop);stage.Children.Add(dot);stage.Children.Add(word);
        Child=stage;
    }
    public bool Active {
        get=>loop.Active;
        set{
            if(loop.Active==value)return;
            loop.Active=value;
            if(value)Brand.Breathe(dot);else Brand.Fade(dot,0);
        }
    }
}

// Status text that tells screen readers when it changes.
sealed class LiveText:TextBlock {
    static LiveText()=>TextProperty.OverrideMetadata(typeof(LiveText),new FrameworkPropertyMetadata(string.Empty,(element,_)=>
        UIElementAutomationPeer.FromElement((UIElement)element)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged)));
}
