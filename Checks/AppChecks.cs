using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using static Win;

static partial class AppChecks {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint FindWindow(string? name,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint CreateWindowEx(int ex,string type,string text,int style,int x,int y,int width,int height,nint parent,nint menu,nint instance,nint data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetWindowText(nint h,System.Text.StringBuilder text,int size);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetWindowText(nint h,string text);
    static readonly string token="Fixture-"+Guid.NewGuid().ToString("N");
    static readonly string app=Process.GetCurrentProcess().ProcessName;
    static void Require(bool condition,string message){
        if(!condition)throw new Exception(message);
    }
    static void Wait(Func<bool> ready,string what){
        var clock=Stopwatch.StartNew();
        while(!ready()){
            Require(clock.ElapsedMilliseconds<7500,"Timeout "+what);
            Thread.Sleep(15);
        }
    }
    sealed class Worker(string name):IDisposable {
        readonly Process process=Process.Start(new ProcessStartInfo(
            Path.GetFullPath(Array.IndexOf(Environment.GetCommandLineArgs(),"--packaged")>=0
                ? "Packaging/work/app/engine/Omvia.exe"
                : Array.IndexOf(Environment.GetCommandLineArgs(),"--v3")>=0?"Packaging/work/v3/Omvia.exe"
                : Array.IndexOf(Environment.GetCommandLineArgs(),"--visual-help")>=0?"Packaging/work/visual/Omvia.exe"
                : "Native/bin/Release/net10.0-windows/Omvia.exe"),"--worker"){
                UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true})!;
        Task<string?>? result;
        nint panel;
        bool isDesktop;
        string match="";
        public void Start(string suffix,string action="invoke",string control="Count",string? processName=null,int x=45,int y=55){
            match=token+suffix;
            process.StandardInput.WriteLine(JsonSerializer.Serialize(new {Agent=name,Action=action,App=processName??app,Match=match,
                Control=control,Text=action is "fill" or "draft"?"Hello fixture":"",X=x,Y=y}));
            result=process.StandardOutput.ReadLineAsync();
        }
        public void StartPlan(){
            match=token+"Board";
            var steps=new[]{"Title","Draft"}.Select(c=>new {Agent=name,Action="fill",App=app,Match=match,Control=c,Text=c+" sample"});
            process.StandardInput.WriteLine(JsonSerializer.Serialize(new {Agent=name,Action="plan",Sequence=steps}));
            result=process.StandardOutput.ReadLineAsync();
        }
        public void AwaitStep(string control){
            Wait(()=>{
                if(result!.IsCompleted)throw new Exception(result.Result);
                try{
                    var h=FindWindow(null,"Omvia · Agents");
                    if(h==0||!IsWindowVisible(h))return false;
                    isDesktop=false;panel=h;
                    var row=Row();
                    if(row==null||Find("Allow once")==null&&Find("Review")==null)return false;
                    var labels=row.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
                    foreach(AutomationElement e in labels)
                        if(e.Current.Name.Contains(control+" sample")&&e.Current.Name.Contains(match))return true;
                    return false;
                }catch(ElementNotAvailableException){return false;}
            },"plan step "+control);
        }
        public void DenyLaunch(string key){
            match="";
            process.StandardInput.WriteLine(JsonSerializer.Serialize(new {Agent=name,Action="open",App=key}));
            result=process.StandardOutput.ReadLineAsync();
            Panel(true);
            Press("Deny");
            Expect(false,"Denied");
        }
        public void RepeatMove(){
            match=token+"Pad";
            var move=new Request(name,"move",app,match,80,75);
            var step=new {move.Agent,move.Action,move.App,move.Match,move.X,move.Y};
            process.StandardInput.WriteLine(JsonSerializer.Serialize(new {Agent=name,Action="sequence",Sequence=new[]{step,step}}));
            result=process.StandardOutput.ReadLineAsync();
        }
        public void OptIn(){
            var label="Allow the next identical move here once within 20 s · Stop revokes";
            Wait(()=>Find(label)!=null,"repeat checkbox");
            var box=(TogglePattern)Find(label)!.GetCurrentPattern(TogglePattern.Pattern);
            Require(box.Current.ToggleState==ToggleState.Off,"Already checked");
            box.Toggle();
            Wait(()=>box.Current.ToggleState==ToggleState.On,"opt in");
        }
        public bool ReviewOnly()=>Find("Review")!=null&&Find("Allow once")==null;
        public void Expect(bool ok,string detail){
            var line=result!.WaitAsync(TimeSpan.FromSeconds(13)).GetAwaiter().GetResult()!;
            var reply=JsonSerializer.Deserialize<JsonElement>(line);
            Require(reply.GetProperty("ok").GetBoolean()==ok&&line.Contains(detail),line);
        }
        public void ExpectWebFill(){
            var line=result!.WaitAsync(TimeSpan.FromSeconds(8)).GetAwaiter().GetResult()!;
            var reply=JsonSerializer.Deserialize<JsonElement>(line);
            Require(reply.GetProperty("ok").GetBoolean()?line.Contains("verified"):line.Contains("Readback unavailable"),line);
            Console.WriteLine(reply.GetProperty("message").GetString());
        }
        public Box Panel(bool desktop=false){
            isDesktop=desktop;
            Wait(()=>{
                if(result!.IsCompleted)throw new Exception(result.Result);
                var h=FindWindow(null,desktop?"Omvia":"Omvia \u00b7 Agents");
                if(h==0||!IsWindowVisible(h)||(desktop&&Pid(h)!=process.Id))return false;
                panel=h;
                return Bounds(h).Bottom>Bounds(h).Top&&(Find("Allow once")!=null||Find("Review")!=null);
            },"panel");
            return Bounds(panel);
        }
        public nint PanelHandle=>panel;
        string RowId=>"Worker-"+process.Id;
        AutomationElement? Row(){
            var root=AutomationElement.FromHandle(panel);
            return isDesktop?root:root.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty,RowId));
        }
        AutomationElement? Find(string label)=>Row()?.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.NameProperty,label));
        public void Press(string label){
            // Only a child worker launched here with a random fixture title.
            Require(!process.HasExited&&Row()!=null&&!result!.IsCompleted,"Lost test panel");
            if(label=="Allow once"){
                var details=Row()!.FindAll(TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
                bool fixture=false;
                foreach(AutomationElement e in details)fixture|=e.Current.Name.Contains(match)&&match.StartsWith(token);
                Require(fixture,"Not our disposable request");
                if(Find("Review")!=null){
                    Press("Review");
                    Thread.Sleep(1150);
                }
            }
            Wait(()=>Find(label)!=null,label);
            if(noFocus){
                var ui=Automation();
                var root=ui.ElementFromHandle(panel);
                var target=isDesktop?root:root.FindFirst(Desc,ui.CreatePropertyCondition(30011,RowId));
                var selected=target.FindFirst(Desc,ui.CreatePropertyCondition(30005,label));
                ((Interop.UIAutomationClient.IUIAutomationInvokePattern)selected.GetCurrentPattern(10000)).Invoke();
            }else ((InvokePattern)Find(label)!.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }
        public void CheckDock(){
            var root=AutomationElement.FromHandle(panel);
            void Header(string label){
                var b=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,label));
                ((InvokePattern)b.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            }
            var before=Bounds(panel);
            Header("Collapse panel");
            Wait(()=>Bounds(panel).Right-Bounds(panel).Left<before.Right-before.Left,"collapse");
            Header("Expand panel");
            Wait(()=>Find("Allow once")!=null||Find("Review")!=null,"expand");
            Require(SetWindowPos(panel,0,before.Left-40,before.Top+20,0,0,0x15),"Dock cannot move");
            Wait(()=>Bounds(panel).Left!=before.Left,"reposition");
            Require(SetWindowPos(panel,0,before.Left,before.Top,0,0,0x15),"Restore dock location");
            Console.WriteLine("One shared panel moved, collapsed and expanded.");
        }
        public bool Owns(nint h)=>h==panel||Pid(h)==process.Id;
        public void Guide(){
            Press("Edit instructions");
            Wait(()=>Find("Instructions")!=null,"editor");
            var field=(ValuePattern)Find("Instructions")!.GetCurrentPattern(ValuePattern.Pattern);
            field.SetValue("Fixture guidance");
            Require(!Find("Allow once")!.Current.IsEnabled,"Allow enabled during edit");
            Press("Send & stop");
        }
        public void Region(bool ocr,bool allow){
            Wait(()=>{
                if(result!.IsCompleted)throw new Exception(result.Result);
                panel=FindWindow(null,ocr?"Omvia · Local text":"Omvia · Local comparison");
                return panel!=0&&Pid(panel)==process.Id&&IsWindowVisible(panel);
            },"region");
            var go=ocr?"Read locally":"Compare locally";
            Wait(()=>Find(go)!=null,"region controls");
            Require(!Find(go)!.Current.IsEnabled,"Enabled without selection");
            Press("Bottom strip");
            Wait(()=>Find(go)!.Current.IsEnabled,"selected");
            Press(go);
            if(ocr){
                Wait(()=>{
                    if(result!.IsCompleted)throw new Exception(result.Result);
                    return Find("Share text with Claude")!=null;
                },"local OCR");
                Press(allow?"Share text with Claude":"Cancel");
            }
            var json=result!.WaitAsync(TimeSpan.FromSeconds(7)).GetAwaiter().GetResult()!;
            var reply=JsonSerializer.Deserialize<JsonElement>(json);
            Require(reply.GetProperty("ok").GetBoolean()==allow&&
                reply.GetProperty("image").ValueKind==JsonValueKind.Null&&
                (!ocr?json.Contains("0 of ")&&json.Contains("pixels changed"):json.Contains("Fixture")==allow),json);
            Console.WriteLine("Region result "+json.Length+" chars, no image.");
        }
        public void Crop(bool share){
            nint preview=0;
            Wait(()=>{
                if(result!.IsCompleted)throw new Exception(result.Result);
                preview=FindWindow(null,"Omvia · Private preview");
                return preview!=0&&Pid(preview)==process.Id&&IsWindowVisible(preview);
            },"preview");
            panel=preview;
            Wait(()=>Find("Share crop with Claude")!=null,"preview controls");
            Require(!Find("Share crop with Claude")!.Current.IsEnabled,"Share before crop");
            Press("Bottom strip");
            Wait(()=>Find("Share crop with Claude")!.Current.IsEnabled,"crop");
            if(!share){Press("Cancel");Expect(false,"not shared");return;}
            Press("Share crop with Claude");
            var json=result!.WaitAsync(TimeSpan.FromSeconds(6)).GetAwaiter().GetResult()!;
            var reply=JsonSerializer.Deserialize<JsonElement>(json);
            Require(reply.GetProperty("ok").GetBoolean(),reply.GetProperty("message").ToString());
            using var png=new MemoryStream(Convert.FromBase64String(reply.GetProperty("image").GetString()!));
            var image=new System.Windows.Media.Imaging.PngBitmapDecoder(png,
                System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0];
            Require(image.PixelHeight==100&&image.PixelWidth>100,"Incorrect crop");
            var pixels=new byte[image.PixelWidth*image.PixelHeight*4];
            image.CopyPixels(pixels,image.PixelWidth*4,0);
            Require(Array.Exists(pixels,b=>b>0&&b<255),"Blank preview");
        }
        public void Disconnect()=>process.StandardInput.Close();
        public void Dispose(){
            Disconnect();
            if(!process.WaitForExit(3000))process.Kill();
            process.Dispose();
        }
    }
    public static void ProfileTest(){
        var dir=Directory.CreateTempSubdirectory("Omvia-Profiles");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Require(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"),"Fixture data");
        var application=new Application();
        application.Startup+=async (_,_)=>{
            var pad=new Window{Title=token+"Pad",Left=35,Top=380,Width=320,Height=160,Content=new Grid()};
            pad.Show();pad.Activate();
            await Task.Delay(200);
            try{
                await Task.Run(()=>{
                    Prefs.Save(new(){Profile=0});
                    using var x=new Worker("Codex");
                    x.Start("Pad","move");x.Panel(true);
                    Require(x.ReviewOnly(),"Strict must require Review");
                    x.Press("Deny");x.Expect(false,"Denied");
                    Prefs.Save(new(){Profile=2});
                    x.RepeatMove();x.Panel(true);x.OptIn();x.Press("Allow once");x.Expect(true,"2 actions completed");
                    var entries=Activity.Read();
                    Require(entries.Length==3&&entries[0].Approval=="Repeat"&&entries[1].Approval=="Allowed","Repeat log");
                    x.RepeatMove();x.Panel(true);x.OptIn();x.Press("Allow once");
                    Wait(()=>Activity.Read().Length==4,"first move");
                    using var stop=EventWaitHandle.OpenExisting(@"Local\Omvia.2.0.stop");
                    stop.Set();x.Expect(false,"Stopped");
                    Require(Activity.Read().Length==4,"Stop did not revoke");
                    Console.WriteLine("Strict Review, explicit identical move, one repeat and stop revocation passed.");
                });
            }finally{application.Shutdown();}
        };
        application.Run();
    }
    public static void Run(){
        var application=new Application();
        application.Startup+=async (_,_)=>{
            int count=0;
            var button=new Grid();
            var field=new Grid();
            Window Fixture(string suffix,UIElement content)=>new(){Title=token+suffix,Content=content,
                ShowActivated=false,Left=25,Top=65,Width=310,Height=140};
            var a=Fixture("A",button);
            var b=Fixture("B",field);
            var c=Fixture("C",new Grid());
            a.Show();b.Show();c.Show(); // C covers both targets.
            var sentinel=Fixture("Focus",new Button{Content="Disposable foreground window"});
            sentinel.Left=360;
            sentinel.Show();
            sentinel.Activate();
            var focus=Handle(sentinel);
            var cover=Handle(c);
            var native=CreateWindowEx(0,"Button","Count",0x50010000,5,5,120,38,Handle(a),42,0,0);
            CreateWindowEx(0,"Button","Count",0x50010000,5,5,120,38,Handle(c),42,0,0);
            System.Windows.Interop.HwndSource.FromHwnd(Handle(a)).AddHook(
                (nint h,int message,nint w,nint l,ref bool handled)=>{
                    if(message==0x111&&w==42&&l==native)count++;
                    return 0;
                });
            var label=CreateWindowEx(0,"Static","Draft",0x50000000,5,5,100,24,Handle(b),1,0,0);
            var edit=CreateWindowEx(0,"Edit","",0x50810000,5,32,200,28,Handle(b),2,0,0);
            Require(label!=0&&edit!=0,"Missing native Edit");
            string Read(){
                var text=new System.Text.StringBuilder(128);
                GetWindowText(edit,text,128);
                return text.ToString();
            }
            await Task.Delay(250);
            try{
                await Task.Run(()=>{
                    using var x=new Worker("Codex");
                    using var y=new Worker("Claude");
                    using var z=new Worker("Codex");
                    void WorkingElsewhere(){
                        var b=AutomationElement.FromHandle(focus).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
                        ((InvokePattern)b.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                        Wait(()=>GetForegroundWindow()==focus,"foreground fixture");
                    }
                    var baseline=GetForegroundWindow();
                    var point=Position();
                    int samples=0,changed=0;

                    using var monitor=new Timer(_=>{
                        if(baseline!=GetForegroundWindow())Interlocked.Or(ref changed,1);
                        if(point!=Position())Interlocked.Or(ref changed,2);
                        Interlocked.Increment(ref samples);
                    },null,0,10);
                    x.Start("A");var first=x.Panel();
                    z.Start("A");z.Expect(false,"reserved");
                    y.Start("B","fill","Draft");var second=y.Panel();
                    Require(x.PanelHandle==y.PanelHandle,"Expected one shared panel");
                    z.Start("C");z.Expect(false,"Busy");
                    z.Start("C","move");z.Expect(false,"Busy");
                    monitor.Change(Timeout.Infinite,Timeout.Infinite);
                    Require(changed==0,$"Change during prompt: {changed} (1 focus, 2 pointer)");
                    // The external accessibility driver activates the panels.
                    // Simulate the user working elsewhere before dispatch.
                    x.Press("Allow once");y.Press("Allow once");
                    Thread.Sleep(120);
                    WorkingElsewhere();
                    Require(GetForegroundWindow()==focus&&point==Position(),"Focus sentinel unavailable");
                    Thread.Sleep(150);
                    baseline=GetForegroundWindow();
                    Require(baseline!=0&&(baseline==focus||baseline==cover||Pid(baseline)!=Environment.ProcessId)&&!x.Owns(baseline)&&!y.Owns(baseline),$"Expected unrelated foreground. same-process={Pid(baseline)==Environment.ProcessId}, panels={x.Owns(baseline)||y.Owns(baseline)}, none={baseline==0}");

                    samples=changed=0;
                    monitor.Change(0,10);
                    x.Expect(true,"invoked");y.Expect(true,"verified");
                    monitor.Change(Timeout.Infinite,Timeout.Infinite);
                    Require(changed==0&&samples>20&&GetForegroundWindow()==baseline&&point==Position(),$"Change during dispatch: {changed} (1 focus, 2 pointer), {samples} samples");
                    Console.WriteLine($"Focus and pointer stable during dispatch ({samples} samples).");
                    Require(a.Dispatcher.Invoke(()=>count==1&&Read()=="Hello fixture"),"Delivery mismatch");
                    Console.WriteLine("Two covered windows updated. Same window, third slot and desktop blocked.");
                    y.Start("B","fill","Draft");y.Expect(false,"empty");
                    z.Start("");z.Expect(false,"matching window, found ");
                    a.Dispatcher.Invoke(()=>Fixture("Unsupported",new Button{Content="Example",IsEnabled=false}).Show());
                    z.Start("Unsupported","invoke","Example");z.Expect(false,"unavailable");
                    using(var pasted=new Worker("Pasted")){
                        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--expiry")>=0){
                            pasted.Start("A");pasted.Panel();pasted.Press("Allow once");
                            pasted.Press("Pause");
                            Thread.Sleep(31000);
                            pasted.Expect(false,"expired");
                            Require(a.Dispatcher.Invoke(()=>count==1),"Expired action ran");
                            Console.WriteLine("Paused grant expired without dispatch.");
                        }
                        pasted.Start("A");pasted.Panel();pasted.Press("Review");
                        pasted.Press("Allow once"); // fast double-click must not count
                        Thread.Sleep(1600);
                        Require(a.Dispatcher.Invoke(()=>count==1),"Review caused a dispatch");
                        pasted.Press("Deny");pasted.Expect(false,"Denied");
                        pasted.Start("A");pasted.Panel();pasted.Press("Allow once");
                        pasted.Expect(true,"invoked");
                        Require(a.Dispatcher.Invoke(()=>count==2),"Confirmed action count");
                        a.Dispatcher.Invoke(()=>count=1);
                        Console.WriteLine("Warning, double-click guard, denial and single confirmed invocation passed.");
                    }
                    a.Dispatcher.Invoke(()=>SetWindowText(native,"Unknown task"));
                    z.Start("A","invoke","Unknown task");z.Expect(false,"permitted list");
                    a.Dispatcher.Invoke(()=>SetWindowText(native,"Count"));
                    z.Start("C");z.Panel();z.Guide();z.Expect(false,"Fixture guidance");
                    Console.WriteLine("Nonempty, ambiguous, unsupported and guidance checks passed.");
                    x.Start("A");x.Panel();x.Press("Allow once");x.Press("Pause");
                    y.Start("C");y.Panel();y.Press("Deny");y.Expect(false,"Denied");
                    Thread.Sleep(1050);
                    Require(a.Dispatcher.Invoke(()=>count==1),"Paused action ran");
                    z.Start("C","move");z.Expect(false,"Busy");
                    x.Press("Resume");x.Expect(true,"invoked");
                    x.Start("A");x.Panel();x.Press("Allow once");x.Press("Stop");x.Expect(false,"Stop pressed");
                    x.Start("A");x.Panel();
                    a.Dispatcher.Invoke(()=>SetWindowText(native,"Preview"));
                    x.Press("Allow once");x.Expect(false,"found 0");
                    Require(a.Dispatcher.Invoke(()=>count==2),"Unexpected invocation");
                    x.Start("A","invoke","Preview");x.Panel();
                    y.Start("C");y.Panel();y.Disconnect();y.Expect(false,"disconnected");
                    x.Press("Deny");x.Expect(false,"Denied");
                    z.Start("C");z.Panel();z.Press("Deny");z.Expect(false,"Denied");
                    Console.WriteLine("Pause, resume, stop, denial, retarget rejection and disconnect passed.");
                    // The existing desktop panel activates. Never approve it.
                    a.Dispatcher.Invoke(()=>{c.Topmost=true;c.Topmost=false;});
                    z.Start("C","move");z.Panel(true);
                    x.Start("A","invoke","Preview");x.Expect(false,"Busy");
                    z.Press("Deny");z.Expect(false,"Denied");
                    Console.WriteLine("Desktop blocks app mode.");
                });
            }finally{application.Shutdown();}
        };
        application.Run();
    }
}
