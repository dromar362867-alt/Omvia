using System;
using static Prefs;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

sealed partial class SetupWindow {
    static Window Floating(Window owner,TextBox draft,TextBlock status,Action listen,Action interrupt,Action stop,Action teach,Action expand,Action<string>? quick=null){
        var area=SystemParameters.WorkArea;
        bool glass=Prefs.Current.Glass&&!SystemParameters.HighContrast;
        var window=new Window{Owner=owner,Title="Omvia",Topmost=true,ShowInTaskbar=false,
            WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,
            Width=Math.Min(500,area.Width),MaxHeight=area.Height,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.Manual,FontFamily=owner.FontFamily,
            FlowDirection=Prefs.Current.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight};
        void Restore()=>expand();

        var mic=Label(T("Mic: —","الميكروفون: —"),12);
        mic.Name="MicState";mic.TextWrapping=TextWrapping.NoWrap;
        AutomationProperties.SetLiveSetting(mic,AutomationLiveSetting.Polite);
        NameScope.SetNameScope(window,new NameScope());
        window.RegisterName(mic.Name,mic);
        var header=new DockPanel{Margin=new Thickness(2,0,2,8)};
        DockPanel.SetDock(mic,Dock.Right);header.Children.Add(mic);
        header.Children.Add(Label("Omvia",15,true));

        var editor=new TextBox{MaxLength=600,Height=64,AcceptsReturn=draft.AcceptsReturn,TextWrapping=TextWrapping.Wrap,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=14,Padding=new Thickness(4),
            Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=ink,CaretBrush=ink};
        AutomationProperties.SetName(editor,T("Draft request","مسودة الطلب"));
        editor.SetBinding(TextBox.TextProperty,new Binding("Text"){Source=draft,Mode=BindingMode.TwoWay,
            UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
        editor.SetBinding(UIElement.IsEnabledProperty,new Binding("IsEnabled"){Source=draft,Mode=BindingMode.OneWay});

        // Fixed height keeps the window inside the work area as status text changes.
        var state=Label("",12);
        state.Height=54;state.Margin=new Thickness(2,8,2,4);state.TextTrimming=TextTrimming.CharacterEllipsis;
        var statusText=new Binding("Text"){Source=status,Mode=BindingMode.OneWay};
        state.SetBinding(TextBlock.TextProperty,statusText);
        state.SetBinding(FrameworkElement.ToolTipProperty,statusText);
        AutomationProperties.SetLiveSetting(state,AutomationLiveSetting.Polite);

        var buttons=new WrapPanel();
        buttons.Children.Add(ActionButton(T("Listen","استماع"),listen,true));
        buttons.Children.Add(ActionButton(T("Interrupt","مقاطعة"),interrupt));
        buttons.Children.Add(ActionButton(T("Teach","تعليم"),teach));
        buttons.Children.Add(ActionButton(T("Workspace","مساحة العمل"),Restore));
        var stopAll=ActionButton(T("Stop all","إيقاف الكل"),stop);
        stopAll.ToolTip="Esc";buttons.Children.Add(stopAll);

        if(quick!=null){
            void AddQuick(string title,string verb)=>buttons.Children.Add(ActionButton(title,()=>quick(verb)));
            AddQuick(T("Controls","العناصر"),"screen");
            AddQuick(T("Next step","الخطوة التالية"),"next");
            AddQuick(T("Suggest steps","اقترح خطوات"),"suggest");
            AddQuick(T("Draw over app","ارسم فوق التطبيق"),"draw");
        }
        var content=new StackPanel{Margin=new Thickness(16,13,16,11)};
        content.Children.Add(header);
        content.Children.Add(new Border{CornerRadius=new CornerRadius(12),Background=card,Padding=new Thickness(5),Child=editor});
        content.Children.Add(state);content.Children.Add(buttons);

        var tint=(paper as SolidColorBrush)?.Color??SystemColors.WindowColor;
        Color Tint(byte alpha)=>Color.FromArgb(alpha,tint.R,tint.G,tint.B);
        // The shadow sits on a sibling so the effect does not rasterize the text.
        var surface=new Border{CornerRadius=new CornerRadius(22),BorderThickness=new Thickness(1),
            Background=glass?new LinearGradientBrush(Tint(238),Tint(214),90):new SolidColorBrush(Tint(255)),
            BorderBrush=glass?new LinearGradientBrush(Color.FromArgb(190,255,255,255),Color.FromArgb(45,255,255,255),90):
                SystemParameters.HighContrast?ink:chip,
            Effect=new DropShadowEffect{BlurRadius=18,ShadowDepth=3,Direction=270,Opacity=.22}};
        var shell=new Grid{Margin=new Thickness(18)};
        shell.Children.Add(surface);shell.Children.Add(content);
        shell.MouseLeftButtonDown+=(_,_)=>window.DragMove();
        window.Content=shell;

        window.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Escape){e.Handled=true;stop();}
            else if(e.Key==Key.System&&e.SystemKey==Key.F4){e.Handled=true;Restore();}
        };
        window.Loaded+=(_,_)=>{
            window.Left=area.Left+(area.Width-window.ActualWidth)/2;
            window.Top=Math.Max(area.Top,area.Bottom-window.ActualHeight);
            editor.Focus();
        };
        return window;
    }
}
