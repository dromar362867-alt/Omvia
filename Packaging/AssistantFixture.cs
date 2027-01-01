using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Threading;

sealed partial class SetupWindow {
    static IEnumerable<T> ChildrenOf<T>(DependencyObject root){
        if(root is T item)yield return item;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
            foreach(var child in ChildrenOf<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
    }
    static void AssertUI(bool ok,string name){if(!ok)throw new Exception(name);}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetWindowText(nint h,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint FindWindow(string? type,string title);
    static void AwaitUI(Func<bool> ready,string reason){
        var clock=Stopwatch.StartNew();
        while(!ready()){
            if(clock.ElapsedMilliseconds>15000)throw new Exception(reason);
            Dispatcher.CurrentDispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
            Thread.Sleep(40);
        }
    }
    void TestCorrection(){
        // A real workspace interruption uses Stop all. Refuse to run alongside any active worker.
        foreach(string key in new[]{@"Local\Omvia.Team.Stop.4",@"Local\Omvia.2.0.stop",@"Local\Omvia.2.1.stop",@"Local\Omvia.2.2.stop"})
            if(EventWaitHandle.TryOpenExisting(key,out var signal)){signal.Dispose();throw new Exception("Worker active");}
        var path=Path.GetFullPath("Packaging/work/app/engine/OmviaPractice.exe");
        using var pad=Process.Start(new ProcessStartInfo(path){UseShellExecute=false})!;
        try{
            AwaitUI(()=>{pad.Refresh();return pad.MainWindowHandle!=0;},"Practice");
            var h=pad.MainWindowHandle;
            string title="Practice "+Guid.NewGuid().ToString("N");
            AssertUI(Win.Pid(h)==pad.Id&&pad.MainModule?.FileName==path&&SetWindowText(h,title),"Fixture identity");
            var visual=AutomationElement.FromHandle(h);
            var window=(WindowPattern)visual.GetCurrentPattern(WindowPattern.Pattern);
            if(window.Current.CanMaximize){
                window.SetWindowVisualState(WindowVisualState.Maximized);
                AwaitUI(()=>window.Current.WindowVisualState==WindowVisualState.Maximized,"Maximized Practice");
                Console.WriteLine("Practice maximized before Watch.");
            }
            Prefs.Current=new Prefs{RequireName=true};
            ApplyTheme();
            OpenStudio(()=>[h]);
            var w=studio!;
            w.UpdateLayout();
            void Click(string label)=>ChildrenOf<Button>(w).Single(b=>Equals(b.Content,label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var picker=ChildrenOf<ComboBox>(w).Single(b=>AutomationProperties.GetName(b)=="Choose a window");
            picker.SelectedIndex=0;
            AssertUI(picker.SelectedItem is LocalTarget t&&t.Handle==h&&t.Caption==title,"Target");
            Click("Watch");
            var editor=ChildrenOf<TextBox>(w).Single(x=>x.MaxLength==600);
            AwaitUI(()=>editor.IsEnabled,"Watch timeout");
            var fields=ChildrenOf<ComboBox>(w).Single(b=>AutomationProperties.GetName(b)=="Visible controls");
            fields.SelectedItem="Field · Title";
            AssertUI(fields.SelectedIndex>=0,"No synthetic field");
            var answer=ChildrenOf<TextBox>(w).Single(x=>x.MaxLength==4096);
            var host=stopStudio!.Target!;
            const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
            var voice=host.GetType().GetFields(flags).Select(f=>f.GetValue(host)).OfType<Conversation>().Single();
            AssertUI(!voice.Listening,"Unexpected listening");
            var epoch=typeof(Conversation).GetField("_generation",flags)!.GetValue(voice);
            void Feed(string words)=>typeof(Conversation).GetMethod("Hear",flags)!.Invoke(voice,[epoch,words,1f,true]);
            Feed("Omvia what do you see?");
            AwaitUI(()=>editor.IsEnabled,"Screen turn");
            AssertUI(ChildrenOf<TextBlock>(w).Any(x=>x.Text.Contains("fields and")&&x.Text.Contains("Title")),"Screen answer");
            Feed("Omvia write Spring in Title");
            AwaitUI(()=>editor.IsEnabled,"Voice suggestion");
            var first=answer.Text;
            AssertUI(first.Contains("Spring"),"First proposal");
            Feed("Omvia change that to Summer");
            AwaitUI(()=>editor.IsEnabled,"Revised proposal");
            AssertUI(answer.Text.Contains("Summer")&&!answer.Text.Contains("Spring")&&first.Split('\n')[0]!=answer.Text.Split('\n')[0],"Fresh revision");
            Feed("Omvia what's the plan?");
            AwaitUI(()=>editor.IsEnabled,"Plan turn");
            AssertUI(ChildrenOf<TextBlock>(w).Any(x=>x.Text.Contains("proposed steps")),"Plan inquiry");
            Console.WriteLine("Screen question, proposal, contextual revision and plan inquiry passed.");
            editor.Text="Put \"Spring\" in title and write \"Blue\" in notes then click Preview";
            Click("Suggest steps");
            AwaitUI(()=>editor.IsEnabled,"Suggest timeout");
            AssertUI(answer.Text.StartsWith("OMVIA ")&&answer.Text.Contains("Spring")&&answer.Text.Contains("Blue"),"Offline plan");
            var oldPlan=answer.Text;
            Click("Keep steps");AwaitUI(()=>editor.IsEnabled,"Keep");
            AssertUI(answer.Text=="","Keep invalidation");
            var fresh=ChildrenOf<TextBox>(w).Single(x=>x.MaxLength==483);
            fresh.Text="June|Sky";
            Click("Propose again");AwaitUI(()=>editor.IsEnabled,"Workflow");
            AssertUI(answer.Text.Contains("June")&&answer.Text.Contains("Sky")&&!answer.Text.Contains("Spring")&&
                oldPlan.Split('\n')[0]!=answer.Text.Split('\n')[0]&&fresh.Text=="","Fresh workflow");
            ChildrenOf<ComboBox>(w).Single(x=>AutomationProperties.GetName(x)=="Claude").SelectedIndex=1;
            AssertUI(answer.Text=="","Budget edit");
            Console.WriteLine("Reusable steps, fresh card and budget invalidation passed.");
            editor.Text="Initial";
            AssertUI(answer.Text==""&&fields.Items.Count>0,"Task edit invalidation");
            Click("Do selected action");
            AwaitUI(()=>{
                nint panel=FindWindow(null,"Omvia · Agents");
                if(panel==0||editor.IsEnabled||!Win.IsWindowVisible(panel))return false;
                using var process=Process.GetProcessById((int)Win.Pid(panel));
                AssertUI(process.MainModule?.FileName==Environment.ProcessPath,"Unexpected panel");
                return AutomationElement.FromHandle(panel).FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text))
                    .Cast<AutomationElement>().Any(e=>e.Current.Name.Contains(title));
            },"No review");
            Feed("approve");Feed("correct without prefix");
            AssertUI(!editor.IsEnabled&&editor.Text=="Initial","Approval or missing prefix");
            Feed("Omvia correct replacement");Feed("Omvia correct stale");
            AwaitUI(()=>editor.IsEnabled,"Cancellation timeout");
            AssertUI(editor.Text=="replacement"&&fields.Items.Count==0,"Correction or invalidation");
            var root=AutomationElement.FromHandle(h);
            var field=root.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.NameProperty,"Title"),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit)));
            AssertUI(((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).Current.Value=="","Unapproved edit");
            w.Close();
            Console.WriteLine("Synthetic correction cancelled Practice review, invalidated Watch and staged only the new draft.");
        }finally{if(!pad.HasExited)pad.CloseMainWindow();}
    }
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int EdgeStyle(nint h,int index);
    void TestIsland(){
        var path=Path.GetFullPath("Packaging/work/app/engine/OmviaPractice.exe");
        using var pad=Process.Start(new ProcessStartInfo(path){UseShellExecute=false})!;
        try{
            AwaitUI(()=>{pad.Refresh();return pad.MainWindowHandle!=0;},"Island Practice");
            var h=pad.MainWindowHandle;
            AssertUI(Win.Pid(h)==pad.Id&&pad.MainModule?.FileName==path&&SetWindowText(h,"Practice "+Guid.NewGuid().ToString("N")),"Practice identity");
            Prefs.Current=new Prefs{Theme=2};
            ApplyTheme();
            OpenStudio(()=>[h],()=>[],true);
            var host=studio!;
            var island=host.OwnedWindows.OfType<Island>().Single();
            var editor=ChildrenOf<TextBox>(island).Single();
            AssertUI(!ChildrenOf<ComboBox>(island).Any(x=>x.IsVisible)&&editor.IsVisible&&Edges().Length==0,"Minimal idle bar");
            var work=Win.WorkAt(island.Center);
            var center=(work.Left+work.Right)/2;
            AssertUI(Math.Abs(island.Center.X-center)<=2&&Win.Bounds(Win.Handle(island)).Top-work.Top<60,"Initial upper center");
            island.Anchor=new(center+6,work.Top+3);
            island.Place(true);
            AssertUI(Math.Abs(island.Center.X-center)<=2,"Magnetic center");
            Click("Island options");
            var picker=ChildrenOf<ComboBox>(island).Single();
            var toggle=ChildrenOf<CheckBox>(island).Single();
            Window[] Edges()=>Application.Current.Windows.Cast<Window>().Where(x=>x.Title=="Omvia Aurora"&&x.IsVisible).ToArray();
            void Click(string label){
                island.UpdateLayout();
                var b=ChildrenOf<Button>(island).Single(x=>Equals(x.Content,label)||AutomationProperties.GetName(x)==label);
                AssertUI(b.IsVisible&&b.IsEnabled,"Island "+label);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                island.UpdateLayout();
            }
            void Arm(){
                AssertUI(toggle.IsVisible&&toggle.IsEnabled&&toggle.IsChecked==false,"Opt-in only");
                toggle.IsChecked=true;toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                AwaitUI(()=>editor.IsEnabled&&Edges().Length==4,"Live Watch");
                AssertUI(Edges().All(x=>(EdgeStyle(Win.Handle(x),-20)&0x8000020)==0x8000020),"Non-activating click-through");
            }
            island.UpdateLayout();

            editor.SetCurrentValue(TextBox.TextProperty,"Quick draft");
            picker.SelectedIndex=0;
            AssertUI(editor.Text=="Quick draft"&&Edges().Length==0,"Selection alone must not watch");
            Arm();
            Click("Minimize");
            AwaitUI(()=>island.Span<=61&&!editor.IsVisible&&Edges().Length==0,"Collapse stops observation");
            Click("Island options");
            AwaitUI(()=>editor.IsEnabled&&island.Span>400&&Edges().Length==4,"Reopen observes the same window");
            Click("Stop");
            AssertUI(Edges().Length==0&&!toggle.IsChecked.GetValueOrDefault(),"Stop revokes permission");
            Click("Island options");
            Arm();
            AssertUI(SetWindowText(h,"Practice changed "+Guid.NewGuid().ToString("N")),"Rename Practice");
            AwaitUI(()=>Edges().Length==0&&toggle.IsChecked==false,"Target changed");
            host.Close();
            Console.WriteLine("Island consent, click-through aurora, collapse, reopen, Stop and target loss passed.");
        }finally{if(!pad.HasExited)pad.CloseMainWindow();}
    }
    void TestReplan(){
        string path=Path.GetFullPath("Packaging/work/app/engine/OmviaPractice.exe");
        using var pad=Process.Start(new ProcessStartInfo(path,"--rounds"){UseShellExecute=false})!;
        try{
            AwaitUI(()=>{pad.Refresh();return pad.MainWindowHandle!=0;},"Practice rounds");
            var h=pad.MainWindowHandle;
            string title="Practice "+Guid.NewGuid().ToString("N");
            AssertUI(Win.Pid(h)==pad.Id&&pad.MainModule?.FileName==path&&SetWindowText(h,title),"Fixture identity");
            Prefs.Save(Prefs.Current with{Pace=2});
            OpenStudio(()=>[h]);
            var w=studio!;
            w.UpdateLayout();
            var editor=ChildrenOf<TextBox>(w).Single(x=>x.MaxLength==600);
            var answer=ChildrenOf<TextBox>(w).Single(x=>x.MaxLength==4096);
            ChildrenOf<ComboBox>(w).Single(b=>AutomationProperties.GetName(b)=="Choose a window").SelectedIndex=0;
            editor.Text="Write \"Blue\" in notes";
            void Click(string label)=>ChildrenOf<Button>(w).Single(b=>Equals(b.Content,label)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            AutomationElement? Named(AutomationElement root,string label)=>root.FindFirst(TreeScope.Descendants,
                new AndCondition(new PropertyCondition(AutomationElement.NameProperty,label),new PropertyCondition(AutomationElement.ControlTypeProperty,label=="Notes"?ControlType.Edit:ControlType.Button)));
            AutomationElement? Control(string label){
                nint panel=FindWindow(null,"Omvia · Agents");
                if(panel==0||editor.IsEnabled||!Win.IsWindowVisible(panel))return null;
                using var proc=Process.GetProcessById((int)Win.Pid(panel));
                AssertUI(proc.MainModule?.FileName==Environment.ProcessPath,"Panel path");
                var row=AutomationElement.FromHandle(panel).FindFirst(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.AutomationIdProperty,"Worker-"+Environment.ProcessId));
                if(row==null||!row.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text))
                    .Cast<AutomationElement>().Any(e=>e.Current.Name.Contains(title)))return null;
                return Named(row,label);
            }
            void Invoke(AutomationElement element)=>((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            string Value()=>((ValuePattern)Named(AutomationElement.FromHandle(h),"Notes")!.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
            editor.Text="اكتب «أزرق» في الملاحظات";
            Click("Watch & suggest");AwaitUI(()=>editor.IsEnabled,"Arabic quick proposal");
            AssertUI(answer.Text.Contains("أزرق")&&Value()=="","Unexpected Arabic preview");
            var initial=ControlMap.Capture(LocalTarget.Read(h));
            Invoke(Named(AutomationElement.FromHandle(h),"Reset")!);
            AwaitUI(()=>!initial.Same(ControlMap.Capture(initial.Window)),"Preflight replacement");
            Click("Watch & suggest");AwaitUI(()=>editor.IsEnabled,"Reject stale shortcut");
            AssertUI(answer.Text==""&&Value()==""&&ChildrenOf<TextBlock>(w).Any(x=>x.Text.Contains("Controls changed.")),
                "Quick proposal accepted changed controls");
            Console.WriteLine("Arabic offline preview and stale quick suggestion refusal passed.");
            editor.Text="Write “Blue” in notes";
            string old="";
            foreach(bool replace in new[]{true,false}){
                Click("Watch & suggest");AwaitUI(()=>editor.IsEnabled,"Quick proposal");
                if(replace){
                    var proposal=answer.Text;
                    AssertUI(proposal.Contains("Blue")&&Value()=="","Proposal must not dispatch");
                    editor.Text="Write “Green” in notes";
                    AssertUI(answer.Text=="","Task edit kept quick proposal");
                    editor.Text="Write “Blue” in notes";
                    Click("Watch & suggest");AwaitUI(()=>editor.IsEnabled,"Revised quick proposal");
                    AssertUI(answer.Text!=proposal,"Reused quick card");
                }
                AssertUI(answer.Text.Contains("Blue")&&answer.Text!=old&&Value()=="","Fresh review required");
                old=answer.Text;
                Click("Review plan");
                AwaitUI(()=>Control("Review")!=null,"Review");
                Invoke(Control("Review")!);
                Thread.Sleep(1200);
                AwaitUI(()=>Control("Allow once")?.Current.IsEnabled==true,"Allow");
                var before=ControlMap.Capture(LocalTarget.Read(h));
                var resetButton=Named(AutomationElement.FromHandle(h),"Reset")!;
                Invoke(Control("Allow once")!);
                if(replace){
                    Invoke(resetButton);
                    AwaitUI(()=>!before.Same(ControlMap.Capture(before.Window)),"Replacement");
                }
                AwaitUI(()=>editor.IsEnabled,"Finish");
                if(replace)AssertUI(ChildrenOf<TextBlock>(w).Any(x=>x.Text.Contains("Completed 0.")&&x.Text.Contains(RoundState.Stale)),"Expected stale refusal before dispatch");
                AssertUI(answer.Text==""&&Value()==(replace?"":"Blue"),"Stale refusal or new fill");
            }
            Click("Progress");
            AssertUI(ChildrenOf<TextBlock>(w).Any(x=>x.Text.Contains("Completed here: 1")&&x.Text.Contains("Notes")),"Ephemeral progress");
            Click("Watch");AwaitUI(()=>editor.IsEnabled,"Watch for drawing");
            var probe=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
            bool marked=false;
            probe.Tick+=(_,_)=>{
                if(drawing is not { } layer||ChildrenOf<InkCanvas>(layer).SingleOrDefault() is not {IsEnabled:true} board)return;
                probe.Stop();
                using(var conflict=new ActionLease(Environment.ProcessId)){
                    bool excluded=false;
                    try{conflict.Acquire(new("Local 1","move"));}catch(Exception e){excluded=e.Message.StartsWith("Busy.");}
                    AssertUI(excluded,"Drawing must reserve desktop");
                }
                ChildrenOf<Button>(layer).Single(x=>Equals(x.Content,"Highlighter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                board.Strokes.Add(new Stroke(new StylusPointCollection{new StylusPoint(16,20),new StylusPoint(60,70)}));
                marked=board.DefaultDrawingAttributes.IsHighlighter&&Win.Bounds(Win.Handle(layer))==Win.Bounds(h);
                Invoke(Named(AutomationElement.FromHandle(h),"Reset")!);
            };
            probe.Start();Click("Draw over app");
            AwaitUI(()=>editor.IsEnabled,"Overlay closed on snapshot change");probe.Stop();
            AssertUI(marked&&drawing==null&&answer.Text=="","Highlighter or invalidation");
            Console.WriteLine("Progress, app overlay bounds, highlighter and snapshot dismissal passed.");
            w.Close();
            Console.WriteLine("Same-label replacement after approval blocked. Fresh offline suggestion and approval verified Blue.");
        }finally{if(!pad.HasExited)pad.CloseMainWindow();}
    }
    [STAThread] public static int Main(string[] args){
        if(args is ["--worker"] or ["--app-hub"])return Program.Main(args);
        var temp=Directory.CreateTempSubdirectory("Assistant-");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",temp.FullName);
        AssertUI(Prefs.Dir==Path.Combine(temp.FullName,"Omvia"),"Isolation");
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var home=new SetupWindow(false);
        var owner=new Window{Title="Practice",Width=360,Height=200};
        owner.Show();
        new System.Windows.Interop.WindowInteropHelper(home).EnsureHandle();
        foreach(bool ar in new[]{false,true}){
            Prefs.Current=new Prefs{Arabic=ar,Theme=ar?2:1};
            home.ApplyTheme();
            home.Render(3);
            home.Show();home.UpdateLayout();
            home.ToggleFullScreen();
            AwaitUI(()=>home.WindowState==WindowState.Maximized&&home.WindowStyle==WindowStyle.None&&
                home.ActualHeight>=SystemParameters.PrimaryScreenHeight-1&&home.ActualWidth>=SystemParameters.PrimaryScreenWidth-1,"Dashboard coverage");
            home.ToggleFullScreen();
            AssertUI(home.WindowState==WindowState.Normal&&home.ResizeMode==ResizeMode.CanResize,"Restore dashboard");
            home.Hide();
            int stops=0,interrupts=0;
            var draft=new TextBox{Text="Practice"};
            var state=new TextBlock{Text="Ready"};
            var bar=Floating(owner,draft,state,()=>throw new Exception("Mic"),()=>interrupts++,
                ()=>stops++,()=>home.OpenTeaching(owner),()=>{});
            bar.Show();bar.UpdateLayout();
            void Press(Window host,string en,string arabic){
                var button=ChildrenOf<Button>(host).Single(b=>Equals(b.Content,ar?arabic:en));
                AssertUI(button.IsVisible&&button.IsEnabled,en);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            AssertUI(bar.FindName("MicState") is TextBlock&&bar.Topmost&&
                (bar.FlowDirection==FlowDirection.RightToLeft)==ar,"Header");
            var editor=ChildrenOf<TextBox>(bar).Single();
            AssertUI(editor.Text=="Practice","Initial draft");
            editor.SetCurrentValue(TextBox.TextProperty,"Edited");
            AssertUI(draft.Text=="Edited","Edit");
            draft.Text="Replacement";draft.IsEnabled=false;
            bar.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
            AssertUI(editor.Text=="Replacement"&&!editor.IsEnabled,"Replacement");
            void Reveal(Window panel){
                var menu=ChildrenOf<Button>(panel).Single(x=>AutomationProperties.GetName(x)==(ar?"خيارات الجزيرة":"Island options"));
                AssertUI(menu.IsVisible&&menu.IsEnabled,"Island options");
                menu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                panel.UpdateLayout();
            }
            Reveal(bar);
            Press(bar,"Interrupt","مقاطعة");Press(bar,"Stop all","إيقاف الكل");
            AssertUI(stops==1&&interrupts==1,"Controls");
            Press(bar,"Teach","تعليم");
            var board=home.teaching!;
            board.UpdateLayout();
            var canvas=ChildrenOf<InkCanvas>(board).Single();
            void Draw()=>canvas.Strokes.Add(new Stroke(new StylusPointCollection{new StylusPoint(10,10),new StylusPoint(80,90)}));
            Draw();Draw();Press(board,"Undo","تراجع");
            AssertUI(canvas.Strokes.Count==1,"Undo");
            Press(board,"Pointer","مؤشر");AssertUI(canvas.EditingMode==InkCanvasEditingMode.None,"Pointer");
            Press(board,"Pen","قلم");AssertUI(canvas.EditingMode==InkCanvasEditingMode.Ink,"Pen");
            Press(board,"Clear","مسح");AssertUI(canvas.Strokes.Count==0,"Clear");
            board.Close();bar.Close();
            home.OpenStudio(()=>[],()=>["Sample Windows App"]);
            var workspace=home.studio!;
            workspace.UpdateLayout();
            var search=ChildrenOf<TextBox>(workspace).Single(x=>x.MaxLength==60);
            var list=ChildrenOf<ListBox>(workspace).Single(x=>AutomationProperties.GetName(x)==(ar?"التطبيقات المثبتة":"Installed apps"));
            search.Text=ar?"الحاسبة":"CALCULATOR";
            AwaitUI(()=>list.Items.Count==1,"Installed search");
            AssertUI(list.SelectedIndex==-1&&((ListBoxItem)list.Items[0]).Tag as string=="calculator","Explicit app selection");
            list.SelectedIndex=0;
            search.Text="Sample Windows";
            AwaitUI(()=>ChildrenOf<TextBlock>(workspace).Any(b=>b.Text.Contains("Sample Windows App")),"Manual app suggestion");
            search.Text="missing fixture";
            AssertUI(list.SelectedIndex==-1&&list.Items.Count==0,"Stale app selection");
            AssertUI(LaunchCatalog.Resolve("apps").FileName=="shell:AppsFolder"&&!LaunchCatalog.Known("calc.exe"),"Fixed launch targets");
            if(args.Contains("--render")){
                var budget=ChildrenOf<ComboBox>(workspace).Single(x=>AutomationProperties.GetName(x)=="Claude");
                var local=ChildrenOf<CheckBox>(workspace).Single(x=>x.Content?.ToString()?.Contains("Gemma")==true);
                AssertUI(local.IsChecked==true&&budget.SelectedIndex==0&&
                    ChildrenOf<ComboBox>(workspace).Single(x=>AutomationProperties.GetName(x)=="Codex").SelectedIndex==0,"Private defaults");
                var values=ChildrenOf<TextBox>(workspace).Single(x=>x.MaxLength==483);
                values.Text="Sample";
                ChildrenOf<ComboBox>(workspace).Single(x=>AutomationProperties.GetName(x)==(ar?"خانة":"Slot")).SelectedIndex=1;
                AssertUI(values.Text=="","Slot switch retained values");
                Press(workspace,"Saved steps","الخطوات المحفوظة");
                workspace.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var scroll=((DockPanel)workspace.Content).Children.OfType<ScrollViewer>().Single();
                AssertUI(scroll.VerticalOffset>0,"Shortcut did not scroll");
                Press(workspace,"Back to task","العودة للمهمة");
                workspace.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var quick=ChildrenOf<Button>(workspace).Single(x=>Equals(x.Content,ar?"راقب واقترح":"Watch & suggest"));
                AssertUI(scroll.VerticalOffset==0&&quick.TranslatePoint(new Point(),workspace).Y<workspace.ActualHeight,"Quick action below fold");
                workspace.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                workspace.UpdateLayout();
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(workspace.ActualWidth),
                    (int)Math.Ceiling(workspace.ActualHeight),96,96,PixelFormats.Pbgra32);
                bitmap.Render(workspace);
                var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using var stream=File.Create(Path.Combine(AppContext.BaseDirectory,ar?"task-ar.png":"task-en.png"));
                encoder.Save(stream);
            }
            Press(workspace,"Compact view","عرض مصغّر");
            var floating=workspace.OwnedWindows.Cast<Window>().Single();
            floating.UpdateLayout();
            var input=ChildrenOf<TextBox>(floating).Single();
            input.SetCurrentValue(TextBox.TextProperty,"Practice edit");
            if(args.Contains("--render")||args.Contains("--correction")){
                // Render only the synthetic WPF tree, never the desktop.
                floating.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var view=(FrameworkElement)PresentationSource.FromVisual(floating).RootVisual;
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),
                    (int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
                bitmap.Render(view);
                var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using var stream=File.Create(Path.Combine(AppContext.BaseDirectory,ar?"ar.png":"en.png"));
                encoder.Save(stream);
            }
            Reveal(floating);
            Press(floating,"Workspace","مساحة العمل");
            AssertUI(workspace.OwnedWindows.Count==0,"Restore should not reopen");
            AssertUI(ChildrenOf<TextBox>(workspace).Any(x=>x.Text=="Practice edit"),"Saved draft");
            workspace.Close();
            home.OpenStudio(()=>[],()=>["Sample Windows App"],true);
            var directHost=home.studio!;
            var directQuick=directHost.OwnedWindows.Cast<Window>().Single();
            directQuick.UpdateLayout();
            AssertUI(directQuick.IsVisible&&!directHost.IsVisible,"Quick launch visibility");
            ChildrenOf<TextBox>(directQuick).Single().SetCurrentValue(TextBox.TextProperty,"Quick draft");
            Reveal(directQuick);
            Press(directQuick,"Workspace","مساحة العمل");
            directHost.UpdateLayout();
            AssertUI(directHost.IsVisible&&directHost.OwnedWindows.Count==0&&
                ChildrenOf<TextBox>(directHost).Any(x=>x.Text=="Quick draft"),"Quick launch draft");
            directHost.Close();
            Console.WriteLine("Quick launch and workspace handoff passed "+(ar?"AR":"EN"));
            Console.WriteLine("Dashboard full screen, installed search, glass, draft, stop and teaching passed "+(ar?"AR":"EN"));
        }
        if(args.Contains("--island"))home.TestIsland();
        if(args.Contains("--correction")){home.TestCorrection();home.TestReplan();home.TestIsland();}
        owner.Close();home.Close();app.Shutdown();
        return 0;
    }
}
