using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using static Win;

// Capture only the test stage containing the real WPF panels.
static class VisualCheck {
    [DllImport("user32.dll")]static extern nint GetDC(nint w);
    [DllImport("user32.dll")]static extern int ReleaseDC(nint w,nint dc);
    [DllImport("gdi32.dll")]static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")]static extern nint CreateCompatibleBitmap(nint dc,int w,int h);
    [DllImport("gdi32.dll")]static extern nint SelectObject(nint dc,nint obj);
    [DllImport("gdi32.dll")]static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")]static extern bool DeleteDC(nint dc);
    [DllImport("gdi32.dll")]static extern bool BitBlt(nint dst,int x,int y,int w,int h,nint src,int sx,int sy,uint flags);
    static void Capture(Window stage){
        var b=Bounds(Handle(stage));
        int w=b.Right-b.Left,h=b.Bottom-b.Top;
        for(int y=b.Top+4;y<b.Bottom;y+=10)
            for(int x=b.Left+4;x<b.Right;x+=10)
                if(Pid(WindowFromPoint(new Pt(x,y)))!=Environment.ProcessId)throw new Exception("Test stage covered");
        var screen=GetDC(0);var dc=CreateCompatibleDC(screen);
        var image=CreateCompatibleBitmap(screen,w,h);var old=SelectObject(dc,image);
        try{
            if(!BitBlt(dc,0,0,w,h,screen,b.Left,b.Top,0x40CC0020))throw new Exception("Capture failed");
            var src=Imaging.CreateBitmapSourceFromHBitmap(image,0,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(src));
            using var file=File.Create("Checklist preview.png");enc.Save(file);
        }finally{
            SelectObject(dc,old);DeleteObject(image);DeleteDC(dc);ReleaseDC(0,screen);
        }
    }
    public static void DockPreview(){
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.Startup+=async (_,_)=>{
            var codex=new GlassPanel("Codex");
            var claude=new GlassPanel("Claude");
            codex.AppMode(1,"chrome");claude.AppMode(2,"msedge");
            codex.Plan(new[]{"Check window","Invoke Refresh"},0,true);
            claude.Plan(new[]{"Check window","Invoke Preview"},0,true);
            codex.Status.Text="Invoke button?";
            codex.Detail.Text="Refresh\nhttps://example.org  \u00b7  Research notes";
            codex.Attach(()=>{},()=>{});
            claude.Attach(()=>{},()=>{});
            claude.Advance(1);
            claude.Running(false);
            claude.Status.Text="Checking";
            await Task.Delay(250);
            var dock=Window.GetWindow(codex.Allow);
            void Render(string fileName){
                dock.UpdateLayout();
                var w=dock.ActualWidth+36;
                var h=dock.ActualHeight+36;
                var image=new RenderTargetBitmap((int)Math.Ceiling(w*2),(int)Math.Ceiling(h*2),192,192,PixelFormats.Pbgra32);
                var stage=new DrawingVisual();
                using(var dc=stage.RenderOpen()){
                    var sky=new LinearGradientBrush{StartPoint=new Point(.15,0),EndPoint=new Point(.72,1),
                        GradientStops={new GradientStop(Color.FromRgb(143,164,197),0),
                        new GradientStop(Color.FromRgb(193,179,191),.46),new GradientStop(Color.FromRgb(50,79,125),1)}};
                    dc.DrawRectangle(sky,null,new Rect(0,0,w,h));
                    dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(237,235,242)),null,
                        new Rect(w*.73,26,w*.4,h),16,16);
                    dc.DrawRectangle(new VisualBrush(dock),null,new Rect(18,18,dock.ActualWidth,dock.ActualHeight));
                }
                image.Render(stage);
                var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(image));
                using var file=File.Create(fileName);enc.Save(file);
            }
            Render("Agent panel.png");
            if(claude.Paired||DropMark.Tint("Claude")!=DropMark.Olive||DropMark.Tint("Codex")!=DropMark.Olive)
                throw new Exception("Solo cursor must be olive");
            codex.Running(false);
            if(!codex.Paired||!claude.Paired||DropMark.Tint("Codex",true)!=Color.FromRgb(74,159,255)||
                DropMark.Tint("Claude",true)!=Color.FromRgb(255,145,61))throw new Exception("Paired cursor colours");
            await Task.Delay(100);
            Render("Agent pair.png");
            codex.ToggleList();
            claude.Running(true);
            if(codex.Paired||claude.Paired)throw new Exception("Pause must restore solo colour");
            await Task.Delay(150);
            Render("Checks/bin/Agent checklist.png");
            codex.Detach();claude.Detach();
            app.Shutdown();
        };
        app.Run();
    }
    public static void Run(){
        var app=new Application();
        app.Startup+=async (_,_)=>{
            var bg=new Canvas();
            bg.Background=new LinearGradientBrush{StartPoint=new Point(.3,0),EndPoint=new Point(.8,1),
                GradientStops={new GradientStop(Color.FromRgb(143,164,197),0),new GradientStop(Color.FromRgb(193,179,191),.32),
                 new GradientStop(Color.FromRgb(79,104,157),.65),new GradientStop(Color.FromRgb(37,61,103),1)}};
            var page=new Border{Width=320,Height=700,Background=new SolidColorBrush(Color.FromRgb(237,235,242)),CornerRadius=new CornerRadius(18)};
            Canvas.SetLeft(page,540);Canvas.SetTop(page,30);bg.Children.Add(page);
            var stage=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=bg,Width=744,Height=600,
                WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true,Title="Omvia visual check"};
            stage.Show();
            var panels=new[]{new GlassPanel("Codex"),new GlassPanel("Claude")};
            int i=0;
            foreach(var p in panels){
                p.ShowActivated=false;p.Owner=stage;
                p.Left=stage.Left+50;p.Top=stage.Top+16+i*280;
                p.Status.Text="Typing in Notepad";
                p.Plan(new[]{"Find the blank Notepad tab","Click the editor",i==0?"Type “Hello from Codex!”":"Type “Hello from Claude!”","Verify the text"},2,true);
                p.Show();p.Running(i==1);
                if(i==1)p.OpenEditor();
                i++;
            }
            await Task.Delay(700);
            Capture(stage);
            foreach(var p in panels)p.Close();
            var approval=new GlassPanel("Codex"){Owner=stage,ShowActivated=false};
            var text=new string('W',120);
            approval.Status.Text="Type in Notepad?";
            approval.Detail.Text=new string('X',512)+"\n"+text;
            approval.Plan(new[]{"Find the blank Notepad tab","Click the editor","Type "+text,"Verify the text"},0,true);
            approval.Show();
            await Task.Delay(150);
            approval.UpdateLayout();
            var frame=new Rect(approval.Left,approval.Top,approval.ActualWidth,approval.ActualHeight);
            if(!SystemParameters.WorkArea.Contains(frame))throw new Exception("Approval panel extends beyond work area");
            var bounds=approval.Allow.TransformToAncestor(approval).TransformBounds(new Rect(approval.Allow.RenderSize));
            if(!approval.Allow.IsVisible||!approval.Allow.IsEnabled||bounds.Width<1||bounds.Height<1||
               !new Rect(approval.RenderSize).Contains(bounds))throw new Exception("Allow button unavailable");
            DependencyObject? node=approval.Detail;
            while(node!=null&&node is not ScrollViewer)node=VisualTreeHelper.GetParent(node);
            if(node is not ScrollViewer viewer||viewer.ViewportHeight<=0||viewer.ActualHeight>101||viewer.ScrollableHeight<=0)
                throw new Exception("Long approval details cannot scroll within the panel");
            approval.Close();
            Console.WriteLine("Long approval fits work area with visible Allow and scrollable details.");
            stage.Close();
        };
        app.Run();
    }
}
