using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using static Prefs;

sealed partial class SetupWindow {
    Window? teaching;
    // Strokes live only in this window. Nothing is captured, saved or sent to other apps.
    void OpenTeaching(Window owner){
        if(teaching!=null){teaching.WindowState=WindowState.Normal;teaching.Activate();return;}
        var host=teaching=new Window{Owner=owner,Title=T("Omvia · Teaching board","أومفيا · لوحة الشرح"),
            Width=Math.Min(900,SystemParameters.WorkArea.Width),Height=Math.Min(650,SystemParameters.WorkArea.Height),
            MinWidth=420,MinHeight=320,Background=Background,FontFamily=FontFamily,FlowDirection=FlowDirection,
            WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var board=new InkCanvas{Background=paper,ClipToBounds=true,DefaultDrawingAttributes=new DrawingAttributes{
            Color=((SolidColorBrush)ink).Color,Width=4,Height=4,FitToCurve=true}};
        AutomationProperties.SetName(board,T("Teaching board","لوحة الشرح"));
        // InkCanvas accepts clipboard content by default.
        CommandManager.AddPreviewCanExecuteHandler(board,(_,e)=>{
            if(e.Command==ApplicationCommands.Paste){e.CanExecute=false;e.Handled=true;}
        });
        var dot=new Ellipse{Width=32,Height=32,Fill=Brushes.Red,Stroke=ink,StrokeThickness=3,Visibility=Visibility.Collapsed};
        var overlay=new Canvas{IsHitTestVisible=false,ClipToBounds=true};overlay.Children.Add(dot);
        // Keep drawing coordinates unmirrored in Arabic.
        var surface=new Grid{FlowDirection=FlowDirection.LeftToRight};
        surface.Children.Add(board);surface.Children.Add(overlay);

        var status=Label("",13);status.Margin=new Thickness(2,8,0,0);
        Button pen=null!,pointer=null!;
        void Mode(bool draw){
            // The inverted mode is the stylus eraser end, which must not edit in pointer mode.
            board.EditingMode=board.EditingModeInverted=draw?InkCanvasEditingMode.Ink:InkCanvasEditingMode.None;
            dot.Visibility=Visibility.Collapsed;
            pen.Background=draw?ink:chip;pen.Foreground=draw?paper:ink;
            pointer.Background=draw?chip:ink;pointer.Foreground=draw?ink:paper;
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

        var layout=new DockPanel{Margin=new Thickness(20,12,20,12)};
        var heading=Label(T("Teaching board","لوحة الشرح"),23,true);
        DockPanel.SetDock(heading,Dock.Top);DockPanel.SetDock(tools,Dock.Top);DockPanel.SetDock(status,Dock.Bottom);
        layout.Children.Add(heading);layout.Children.Add(tools);layout.Children.Add(status);
        layout.Children.Add(new Border{Background=card,CornerRadius=new CornerRadius(18),Padding=new Thickness(12),Child=surface});
        host.Content=layout;
        host.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;host.Close();}};
        host.Closed+=(_,_)=>teaching=null;
        Mode(true);host.Show();
    }
}
