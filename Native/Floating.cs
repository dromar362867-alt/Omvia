using System;
using static Prefs;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using System.Windows.Media.Animation;

sealed partial class SetupWindow {
    // Quick Mode. It edits the workspace draft and shows its proposal, so switching views loses nothing.
    static Island Floating(Window owner,TextBox draft,TextBlock status,Action listen,Action interrupt,Action stop,Action teach,Action expand,Action<string>? quick=null,
        ComboBox? windows=null,TextBlock? proposal=null,Action<bool>? optIn=null,Action? resume=null,Action? suspend=null,Win.Pt? anchor=null){
        var area=SystemParameters.WorkArea;
        // Keeps its native frame, because Windows paints a flat color instead of acrylic behind a captionless window.
        var window=new Island{Anchor=anchor,Owner=owner,Title="Omvia",Topmost=true,ShowInTaskbar=false,
            WindowStyle=WindowStyle.SingleBorderWindow,ResizeMode=ResizeMode.NoResize,
            Width=Math.Min(456,area.Width),MaxHeight=area.Height,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.Manual,
            FlowDirection=Prefs.Current.Arabic?FlowDirection.RightToLeft:FlowDirection.LeftToRight};
        // The content covers the whole frame, title bar included.
        WindowChrome.SetWindowChrome(window,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),
            GlassFrameThickness=WindowChrome.GlassFrameCompleteThickness,UseAeroCaptionButtons=false});
        Brand.Dress(window,true);
        window.SourceInitialized+=(_,_)=>{
            Win.HideCaptionButtons(window);
            // The height was first measured with a title bar.
            window.InvalidateMeasure();
        };
        if(!Brand.Glass){window.BorderThickness=new Thickness(1);window.SetResourceReference(Control.BorderBrushProperty,"Rim");}

        var mic=Live(T("Mic: —","الميكروفون: —"),12);
        mic.Name="MicState";mic.TextWrapping=TextWrapping.NoWrap;
        var core=new Loop(38,true);
        NameScope.SetNameScope(window,new NameScope());
        window.RegisterName(mic.Name,mic);
        window.RegisterName("Core",core);
        var content=new StackPanel{Margin=new Thickness(18,0,18,12)};
        var header=new DockPanel{Height=60,Margin=new Thickness(6,0,6,0)};
        var logo=Make("",()=>{},"Ghost");
        logo.Content=core;logo.Width=logo.Height=48;logo.Padding=logo.Margin=new Thickness(0);
        AutomationProperties.SetName(logo,T("Island options","خيارات الجزيرة"));
        logo.ToolTip=T("Options · Drag to move · Ctrl+M to minimize","الخيارات · اسحب للنقل · Ctrl+M للتصغير");
        window.Bar=header;header.HorizontalAlignment=HorizontalAlignment.Center;window.Grip(logo);
        DockPanel.SetDock(logo,Dock.Left);header.Children.Add(logo);
        var talk=Make("",listen,"Ghost");
        var glyph=new System.Windows.Shapes.Path{Data=Geometry.Parse("M9 5 A3 3 0 0 1 15 5 L15 11 A3 3 0 0 1 9 11 Z M5 10 V11 A7 7 0 0 0 19 11 V10 M12 18 V22 M9 22 H15"),
            StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Width=24,Height=24,RenderTransformOrigin=new Point(.5,.5)};
        glyph.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,"Ink");
        // The listening button becomes a rolling five-sample level meter. No audio is retained.
        var meter=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        var bars=new ScaleTransform[5];
        var levels=new double[]{.22,.42,.64,.42,.22};
        for(int k=0;k<bars.Length;k++){
            var bar=new Border{Width=3,Height=24,CornerRadius=new CornerRadius(2),Margin=new Thickness(1,0,1,0),
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=bars[k]=new ScaleTransform(1,levels[k])};
            bar.SetResourceReference(Border.BackgroundProperty,"OnSolid");
            meter.Children.Add(bar);
        }
        talk.Content=glyph;talk.Width=talk.Height=44;talk.Margin=new Thickness(0,0,3,0);talk.Padding=new Thickness(0);
        talk.ToolTip=T("Toggle microphone","تشغيل الميكروفون أو إيقافه");
        AutomationProperties.SetName(talk,(string)talk.ToolTip);
        DockPanel.SetDock(talk,Dock.Right);header.Children.Add(talk);
        bool opening=false,idle=false,details=false,listening=false,busy=false,watching=false,consent=false;
        var standby=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
        var sheet=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Focusable=false};
        void Restart(){standby.Stop();if(window.IsVisible&&!idle)standby.Start();}
        var check=new CheckBox{Content=T("Watch when I open this island","راقب عند فتح الجزيرة"),Margin=new Thickness(2,6,0,5)};
        var hint=Label(T("This window only, for this session. Reads supported control names locally. No screenshots. Stop clears permission.",
            "هذه النافذة فقط لهذه الجلسة. تُقرأ أسماء العناصر محليًا بلا صور. الإيقاف يلغي الإذن."),12);
        hint.Margin=new Thickness(2,0,0,6);
        check.Click+=(_,_)=>optIn?.Invoke(check.IsChecked==true);
        var badge=Live("",13);badge.TextTrimming=TextTrimming.CharacterEllipsis;badge.TextWrapping=TextWrapping.NoWrap;
        var activity=new DockPanel{Margin=new Thickness(18,0,12,8)};
        var halt=Make(T("Stop","إيقاف"),stop,"Stop");halt.Margin=new Thickness(6,0,0,0);
        DockPanel.SetDock(halt,Dock.Right);activity.Children.Add(halt);
        var minimize=Make(T("Minimize","تصغير"),()=>{},"Ghost");minimize.Margin=new Thickness(0);
        DockPanel.SetDock(minimize,Dock.Right);activity.Children.Add(minimize);
        badge.VerticalAlignment=VerticalAlignment.Center;activity.Children.Add(badge);
        var root=new DockPanel();
        DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        DockPanel.SetDock(activity,Dock.Top);root.Children.Add(activity);
        root.Children.Add(sheet);window.Content=root;
        Button Act(string title,string verb,string style){
            var button=Make(title,()=>quick!(verb),style);
            button.SetBinding(IsEnabledProperty,new Binding("IsEnabled"){Source=draft,Mode=BindingMode.OneWay});
            return button;
        }

        Aurora? wave=null;
        ComboBox? picker=null;
        if(windows!=null&&quick!=null){
            picker=new ComboBox{IsSynchronizedWithCurrentItem=false};
            AutomationProperties.SetName(picker,T("Choose a window","اختر نافذة"));
            picker.SetBinding(ItemsControl.ItemsSourceProperty,new Binding("ItemsSource"){Source=windows,Mode=BindingMode.OneWay});
            picker.SetBinding(System.Windows.Controls.Primitives.Selector.SelectedItemProperty,new Binding("SelectedItem"){Source=windows,Mode=BindingMode.TwoWay});
            picker.SetBinding(IsEnabledProperty,new Binding("IsEnabled"){Source=windows,Mode=BindingMode.OneWay});
            var refresh=Act(T("Refresh windows","تحديث النوافذ"),"refresh","Ghost");refresh.Margin=new Thickness(6,0,0,0);
            var where=new DockPanel{Margin=new Thickness(0,0,0,8)};
            DockPanel.SetDock(refresh,Dock.Right);where.Children.Add(refresh);where.Children.Add(picker);
            content.Children.Add(where);
            if(optIn!=null){
                content.Children.Add(check);content.Children.Add(hint);
                check.IsEnabled=picker.SelectedItem!=null;
                picker.SelectionChanged+=(_,_)=>check.IsEnabled=picker.SelectedItem!=null&&!busy;
            }
        }

        var editor=new TextBox{MaxLength=600,Height=40,FontSize=16,Padding=new Thickness(6,8,4,5),
            Background=Brushes.Transparent,BorderThickness=new Thickness(0),VerticalAlignment=VerticalAlignment.Center,
            Tag=T("Ask Omvia…","اسأل أومفيا…")};
        AutomationProperties.SetName(editor,T("Draft request","مسودة الطلب"));
        editor.SetBinding(TextBox.TextProperty,new Binding("Text"){Source=draft,Mode=BindingMode.TwoWay,
            UpdateSourceTrigger=UpdateSourceTrigger.PropertyChanged});
        editor.SetBinding(IsEnabledProperty,new Binding("IsEnabled"){Source=draft,Mode=BindingMode.OneWay});
        header.Children.Add(editor);
        var stopAll=Make(T("Stop all","إيقاف الكل"),stop,"Stop");
        stopAll.ToolTip="Esc";stopAll.Margin=new Thickness(8,4,0,4);stopAll.VerticalAlignment=VerticalAlignment.Top;
        var micRow=new DockPanel();DockPanel.SetDock(mic,Dock.Right);micRow.Children.Add(mic);
        var fold=Make(T("Collapse to logo","طي إلى الشعار"),()=>{},"Ghost");
        micRow.Children.Add(fold);content.Children.Add(micRow);

        if(quick!=null){
            // Enter only asks for a local proposal. It never approves or runs one.
            editor.PreviewKeyDown+=(_,e)=>{
                if(e.Key!=Key.Enter||e.IsRepeat||Keyboard.Modifiers!=ModifierKeys.None)return;
                e.Handled=true;Details(true);quick("quick");
            };
            var go=new WrapPanel{Margin=new Thickness(0,8,0,0)};
            go.Children.Add(Act(T("Watch & suggest","راقب واقترح"),"quick","Primary"));
            if(proposal!=null){
                var shown=new Binding("Visibility"){Source=proposal,Mode=BindingMode.OneWay};
                var steps=Label("",14);steps.SetResourceReference(TextBlock.ForegroundProperty,"Ink");
                steps.SetBinding(TextBlock.TextProperty,new Binding("Text"){Source=proposal,Mode=BindingMode.OneWay});
                var plan=new Border{CornerRadius=new CornerRadius(14),BorderThickness=new Thickness(1),Padding=new Thickness(14,10,14,10),Margin=new Thickness(0,10,0,0),
                    Child=new ScrollViewer{Content=steps,MaxHeight=132,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
                plan.SetResourceReference(Border.BackgroundProperty,"Chip");
                plan.SetResourceReference(Border.BorderBrushProperty,"Rim");
                plan.SetBinding(VisibilityProperty,shown);
                content.Children.Add(plan);
                var review=Act(T("Review plan","مراجعة الخطة"),"plan","Primary");
                review.SetBinding(VisibilityProperty,shown);go.Children.Add(review);
            }
            content.Children.Add(go);
        }

        var state=Live("",13);
        state.MaxHeight=78;state.Margin=new Thickness(2,8,2,4);state.TextTrimming=TextTrimming.CharacterEllipsis;
        var statusText=new Binding("Text"){Source=status,Mode=BindingMode.OneWay};
        state.SetBinding(TextBlock.TextProperty,statusText);
        state.SetBinding(ToolTipProperty,statusText);
        content.Children.Add(state);

        var buttons=new WrapPanel();
        foreach(var button in new[]{Make(T("Listen","استماع"),listen,"Ghost"),Make(T("Interrupt","مقاطعة"),interrupt,"Ghost"),
            Make(T("Teach","تعليم"),teach,"Ghost"),Make(T("Workspace","مساحة العمل"),expand,"Ghost")}){
            button.Margin=new Thickness(0,4,2,4);buttons.Children.Add(button);
        }
        var foot=new DockPanel();
        DockPanel.SetDock(stopAll,Dock.Right);foot.Children.Add(stopAll);foot.Children.Add(buttons);
        content.Children.Add(foot);
        if(quick!=null){
            var extra=new WrapPanel();
            extra.Children.Add(Act(T("Controls","العناصر"),"screen","Quiet"));
            extra.Children.Add(Act(T("Next step","الخطوة التالية"),"next","Quiet"));
            extra.Children.Add(Act(T("Suggest steps","اقترح خطوات"),"suggest","Quiet"));
            extra.Children.Add(Act(T("Draw over app","ارسم فوق التطبيق"),"draw","Quiet"));
            content.Children.Add(new Expander{Header=T("More","المزيد"),Content=extra});
        }

        void Wave(){
            if(!watching||!window.IsVisible||!window.IsLoaded){wave?.Dispose();wave=null;return;}
            if(wave==null){
                wave=new Aurora();
                try{wave.Observe(window.Center,Win.Handle(window));}
                catch{wave.Dispose();wave=null;optIn?.Invoke(false);return;}
            }
            wave.Intensity(busy||listening);
        }
        window.Repositioned=()=>{wave?.Dispose();wave=null;Wave();};
        void Layout(){
            bool active=busy||listening||watching;
            activity.Visibility=active&&!idle?Visibility.Visible:Visibility.Collapsed;
            sheet.Visibility=details&&!idle?Visibility.Visible:Visibility.Collapsed;
            talk.Visibility=editor.Visibility=idle?Visibility.Collapsed:Visibility.Visible;
            fold.Visibility=stopAll.Visibility=active?Visibility.Collapsed:Visibility.Visible;
            minimize.IsEnabled=!busy&&!listening;
            core.Active=active;
            check.IsChecked=consent;
            if(picker!=null)check.IsEnabled=picker.SelectedItem!=null&&!busy;
            badge.Text=(watching?T("Watching · ","مراقبة · ")+(picker?.SelectedItem as LocalTarget)?.App:"")+
                (watching&&(listening||busy)?"   ·   ":"")+(listening?mic.Text:busy?T("Working…","قيد التنفيذ…"):"");
            badge.ToolTip=watching?picker?.SelectedItem?.ToString():badge.Text;
            talk.Content=listening?meter:glyph;
            talk.Background=listening?Brand.Sage:Brushes.Transparent;
            talk.ToolTip=listening?T("Stop listening","إيقاف الاستماع"):T("Listen","استماع");
            AutomationProperties.SetName(talk,(string)talk.ToolTip);
            glyph.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty,listening?"OnSolid":"Ink");

            Wave();
        }
        void Details(bool open){
            if(open&&idle){Open();return;}
            details=open;Layout();Restart();
            if(open)Brand.Enter(content);
        }
        void Collapse(){
            if(busy||listening||idle||opening)return;
            standby.Stop();idle=true;details=false;suspend?.Invoke();
            watching=false;Layout();logo.Focus();window.Morph(60);
            logo.ToolTip=T("Open Omvia · Drag to move","افتح أومفيا · اسحب للنقل");
        }
        void Open(){
            idle=false;details=false;opening=true;
            logo.ToolTip=T("Options · Drag to move · Ctrl+M to minimize","الخيارات · اسحب للنقل · Ctrl+M للتصغير");
            Layout();Restart();
            talk.Visibility=editor.Visibility=Visibility.Collapsed;
            window.Morph(Math.Min(456,area.Width),()=>{
                opening=false;Layout();editor.Focus();
                Brand.Enter(editor,160);Brand.Enter(talk,160);
                resume?.Invoke();
            });
        }
        minimize.Click+=(_,_)=>Collapse();
        fold.Click+=(_,_)=>Collapse();
        window.Wake=()=>{if(idle)Open();else{Restart();editor.Focus();}};
        logo.Click+=(_,_)=>{if(opening)return;if(idle)Open();else Details(!details);};
        talk.Click+=(_,_)=>{if(!listening&&!busy)Details(true);};
        window.Meter=value=>{
            if(!listening||!Prefs.Animate)return;
            Array.Copy(levels,1,levels,0,levels.Length-1);
            levels[^1]=.18+.82*Math.Sqrt(Math.Clamp(value/80d,0,1));
            for(int k=0;k<bars.Length;k++)
                bars[k].BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(levels[k],TimeSpan.FromMilliseconds(90)));
        };
        window.Display=(running,audio,observing,allowed)=>{
            busy=running;listening=audio;watching=observing;consent=allowed;
            if((busy||listening||watching)&&idle){
                idle=false;window.Morph(Math.Min(456,area.Width));
            }
            Layout();Restart();
        };
        standby.Tick+=(_,_)=>{
            if(!busy&&!listening&&!details&&!window.IsMouseOver&&editor.Text.Length==0&&proposal?.Visibility!=Visibility.Visible)Collapse();
        };
        window.PreviewMouseDown+=(_,_)=>Restart();
        window.IsVisibleChanged+=(_,_)=>{if(!window.IsVisible){standby.Stop();Wave();}else Restart();};
        window.Closed+=(_,_)=>{standby.Stop();wave?.Dispose();wave=null;};
        Layout();
        window.PreviewKeyDown+=(_,e)=>{
            Restart();
            if(e.Key==Key.M&&Keyboard.Modifiers==ModifierKeys.Control){e.Handled=true;if(idle)Open();else Collapse();return;}
            if(e.Key==Key.F8&&idle){e.Handled=true;Open();return;}
            if(e.Key==Key.Down&&Keyboard.Modifiers==ModifierKeys.Alt&&!idle&&editor.IsKeyboardFocused){e.Handled=true;Details(true);picker?.Focus();return;}
            if(e.Key==Key.Escape){
                e.Handled=true;if(picker!=null)picker.IsDropDownOpen=false;
                stop();
            }
            else if(e.Key==Key.System&&e.SystemKey==Key.F4){e.Handled=true;expand();}
        };
        window.Loaded+=(_,_)=>{
            window.Place();Restart();editor.Focus();Brand.Enter(header);
            if(proposal?.Visibility==Visibility.Visible)Details(true);
            resume?.Invoke();
        };
        return window;
    }
}
