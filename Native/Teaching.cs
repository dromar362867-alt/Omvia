using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using static Prefs;

sealed partial class SetupWindow {
    Window? teaching;
    // Strokes live only in this window. Nothing is captured, saved or sent to other apps.
    void OpenTeaching(Window owner){
        if(teaching!=null){teaching.WindowState=WindowState.Normal;teaching.Activate();return;}
        var host=teaching=new Window{Owner=owner,Title=T("Omvia · Teaching board","أومفيا · لوحة الشرح"),
            Width=Math.Min(900,SystemParameters.WorkArea.Width),Height=Math.Min(650,SystemParameters.WorkArea.Height),
            MinWidth=420,MinHeight=320,FlowDirection=FlowDirection,
            WindowStartupLocation=WindowStartupLocation.CenterOwner};
        Brand.Dress(host,Dark);
        var board=new InkCanvas{ClipToBounds=true,DefaultDrawingAttributes=new DrawingAttributes{
            Color=((SolidColorBrush)host.FindResource("Ink")).Color,Width=4,Height=4,FitToCurve=true}};
        board.SetResourceReference(InkCanvas.BackgroundProperty,"Well");
        AutomationProperties.SetName(board,T("Teaching board","لوحة الشرح"));
        // InkCanvas accepts clipboard content by default.
        CommandManager.AddPreviewCanExecuteHandler(board,(_,e)=>{
            if(e.Command==ApplicationCommands.Paste){e.CanExecute=false;e.Handled=true;}
        });
        var dot=new Ellipse{Width=32,Height=32,Fill=Brushes.Red,StrokeThickness=3,Visibility=Visibility.Collapsed};
        dot.SetResourceReference(Shape.StrokeProperty,"Ink");
        var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};overlay.Children.Add(dot);
        // Keep drawing coordinates unmirrored in Arabic.
        var surface=new Grid{FlowDirection=FlowDirection.LeftToRight};
        surface.Children.Add(board);surface.Children.Add(overlay);

        var status=Live("",13);status.Margin=new Thickness(2,10,0,0);
        Button pen=null!,pointer=null!;
        void Mode(bool draw){
            // The inverted mode is the stylus eraser end, which must not edit in pointer mode.
            board.EditingMode=board.EditingModeInverted=draw?InkCanvasEditingMode.Ink:InkCanvasEditingMode.None;
            dot.Visibility=Visibility.Collapsed;
            Pick(pen,draw);Pick(pointer,!draw);
            status.Text=draw?T("Pen on · Nothing is saved · Esc to close","القلم مفعّل · لا يُحفظ شيء · Esc للإغلاق"):
                T("Pointer on · Drawing is off · Esc to close","المؤشر مفعّل · الرسم متوقف · Esc للإغلاق");
        }
        board.PreviewMouseMove+=(_,e)=>{
            if(board.EditingMode!=InkCanvasEditingMode.None)return;
            var p=e.GetPosition(overlay);
            Canvas.SetLeft(dot,p.X-dot.Width/2);Canvas.SetTop(dot,p.Y-dot.Height/2);
            dot.Visibility=Visibility.Visible;
        };
        board.MouseLeave+=(_,_)=>dot.Visibility=Visibility.Collapsed;

        var tools=new WrapPanel{Margin=new Thickness(0,8,0,8)};
        tools.Children.Add(pointer=ActionButton(T("Pointer","مؤشر"),()=>Mode(false)));
        tools.Children.Add(pen=ActionButton(T("Pen","قلم"),()=>Mode(true)));
        tools.Children.Add(ActionButton(T("Undo","تراجع"),()=>{if(board.Strokes.Count>0)board.Strokes.RemoveAt(board.Strokes.Count-1);}));
        tools.Children.Add(ActionButton(T("Clear","مسح"),()=>board.Strokes.Clear()));

        var layout=new DockPanel{Margin=new Thickness(28,20,28,16)};
        var heading=Label(T("Teaching board","لوحة الشرح"),28,true);
        DockPanel.SetDock(heading,Dock.Top);DockPanel.SetDock(tools,Dock.Top);DockPanel.SetDock(status,Dock.Bottom);
        layout.Children.Add(heading);layout.Children.Add(tools);layout.Children.Add(status);
        var frame=Surface(surface);frame.Margin=new Thickness(0);frame.Padding=new Thickness(12);layout.Children.Add(frame);
        host.Content=layout;
        host.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;host.Close();}};
        host.Closed+=(_,_)=>teaching=null;
        Mode(true);host.Show();
    }

    // The chosen tool is shown by fill and weight, and announced to screen readers.
    static void Pick(Button tool,bool on){
        tool.SetResourceReference(StyleProperty,on?"Primary":"Quiet");
        AutomationProperties.SetItemStatus(tool,on?T("Selected","محدد"):"");
    }

    Window? drawing;
    // Visibility sampling is best effort. No coordinates are ever sent to the target.
    static bool Uncovered(nint top,Win.Box b){
        for(int i=0;i<81;i++){
            var p=new Win.Pt(b.Left+(b.Right-b.Left)*(i%9*2+1)/18,b.Top+(b.Bottom-b.Top)*(i/9*2+1)/18);
            if(Win.GetAncestor(Win.WindowFromPoint(p),2)!=top)return false;
        }
        return true;
    }
    // Modal ink above one watched window. Strokes vanish on close; the app below receives no input.
    void DrawOver(Window owner,Observation seen,Action stopped,ActionLease lease,CancellationToken cancellation){
        if(drawing!=null)return;

        nint target=seen.Window.Handle;
        Win.Box box;
        seen.Window.Check();
        box=Win.Bounds(target);
        if(!Uncovered(target,box))throw new InvalidOperationException();

        // Fully transparent pixels would let clicks through, so keep alpha at 1.
        var glass=new SolidColorBrush(Color.FromArgb(1,0,0,0));
        var host=drawing=new Window{Owner=owner,Title=T("Omvia · Draw","أومفيا · رسم"),WindowStyle=WindowStyle.None,
            AllowsTransparency=true,Background=glass,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Topmost=true,
            WindowStartupLocation=WindowStartupLocation.Manual,FontFamily=Brand.Face};
        bool ending=false,drifted=false;
        void End(bool drift=false){
            if(ending)return;
            drifted=drift;host.Close();
        }
        // Ink stays off until the first snapshot matches.
        var board=new InkCanvas{Background=glass,ClipToBounds=true,AllowDrop=false,IsEnabled=false,
            EditingMode=InkCanvasEditingMode.Ink,EditingModeInverted=InkCanvasEditingMode.Ink};
        AutomationProperties.SetName(board,T("Drawing over app","الرسم فوق التطبيق"));
        // No clipboard or selection commands.
        CommandManager.AddPreviewCanExecuteHandler(board,(_,e)=>{e.CanExecute=false;e.Handled=true;});

        var status=Label(T("Checking window…","جارٍ فحص النافذة…"),13);
        Button pen=null!,marker=null!;
        void Mode(bool highlight){
            board.DefaultDrawingAttributes=new DrawingAttributes{Color=highlight?Colors.Yellow:Colors.Red,
                IsHighlighter=highlight,Width=highlight?20:4,Height=highlight?20:4,FitToCurve=true};
            Pick(pen,!highlight);Pick(marker,highlight);
        }
        var tools=new WrapPanel();
        var stop=Make(T("Stop all","إيقاف الكل"),()=>{try{stopped();}finally{End();}},"Stop");
        tools.Children.Add(stop);
        tools.Children.Add(pen=ActionButton(T("Pen","قلم"),()=>Mode(false)));
        tools.Children.Add(marker=ActionButton(T("Highlighter","تمييز"),()=>Mode(true)));
        tools.Children.Add(ActionButton(T("Undo","تراجع"),()=>{if(board.Strokes.Count>0)board.Strokes.RemoveAt(board.Strokes.Count-1);}));
        tools.Children.Add(ActionButton(T("Clear","مسح"),()=>board.Strokes.Clear()));
        tools.Children.Add(ActionButton(T("Done","تم"),()=>End()));
        tools.Children.Add(status);
        var surface=new Grid{Background=glass};
        surface.Children.Add(board);
        var tray=new Border{CornerRadius=new CornerRadius(20),BorderThickness=new Thickness(1),Padding=new Thickness(14,8,8,8),
            Margin=new Thickness(16),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,
            FlowDirection=FlowDirection,Child=tools};
        // This window is layered, so nothing blurs the app below. Keep the tools on the nearly opaque charcoal.
        OnInk(tray);tray.SetResourceReference(Border.BackgroundProperty,"Float");surface.Children.Add(tray);
        host.Content=surface;Mode(false);

        void Place(){
            // A move to another monitor can resize the window, so place it twice.
            for(int i=0;i<2;i++)Win.SetWindowPos(Win.Handle(host),-1,box.Left,box.Top,box.Right-box.Left,box.Bottom-box.Top,0x10);
        }
        using var life=new CancellationTokenSource();
        var token=life.Token;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
        timer.Tick+=(_,_)=>{
            try{
                if(cancellation.IsCancellationRequested||lease.Stop.WaitOne(0)||lease.Pause.WaitOne(0)){End();return;}
                nint self=Win.Handle(host);
                if(Win.Pid(target)!=seen.Window.ProcessId||Win.Title(target)!=seen.Window.Caption||
                    !Win.IsWindowVisible(target)||Win.IsIconic(target)||Win.Bounds(target)!=box||Win.Bounds(self)!=box||
                    Win.GetForegroundWindow()!=self||!Uncovered(self,box))End(true);
            }catch(Exception){End(true);}
        };
        host.SourceInitialized+=(_,_)=>Place();
        host.ContentRendered+=async(_,_)=>{
            try{
                Place();host.Activate();timer.Start();
                while(true){
                    var now=await Task.Run(()=>ControlMap.Capture(seen.Window),token).WaitAsync(TimeSpan.FromSeconds(8),token);
                    token.ThrowIfCancellationRequested();
                    if(!seen.Same(now)){End(true);return;}
                    if(!board.IsEnabled){
                        board.IsEnabled=true;board.Focus();
                        status.Text=T("Nothing is saved · Esc to close","لا يُحفظ شيء · Esc للإغلاق");
                    }
                    await Task.Delay(1500,token);
                }
            }catch(OperationCanceledException){}
            catch(Exception){End(true);}
        };
        host.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;End();}};
        host.Deactivated+=(_,_)=>End();
        host.Closing+=(_,_)=>{ending=true;timer.Stop();life.Cancel();};
        host.Closed+=(_,_)=>{board.Strokes.Clear();drawing=null;};
        host.ShowDialog();
        if(drifted)throw new InvalidOperationException();
    }
}
