using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Interop.UIAutomationClient;
using static Win;

static partial class AppChecks {
    const Interop.UIAutomationClient.TreeScope Desc=Interop.UIAutomationClient.TreeScope.TreeScope_Descendants;
    static bool noFocus;
    static IUIAutomation2 Automation(){
        IUIAutomation2 ui=new CUIAutomation8();
        ui.AutoSetFocus=0;
        return ui;
    }
    [DllImport("user32.dll")] static extern bool ShowWindow(nint h,int command);
    [DllImport("user32.dll")] static extern bool PostMessageW(nint h,uint message,nint w,nint l);
    public static void Minimized(string[] args){
        noFocus=true;
        bool roundTrip=Array.IndexOf(args,"--roundtrip")>=0;
        bool edge=Array.IndexOf(args,"--edge")>=0;
        string browser=edge?"msedge":"chrome";
        string exe=edge?@"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe":@"C:\Program Files\Google\Chrome\Application\chrome.exe";
        var application=new Application();
        application.Startup+=async (_,_)=>{
            var field=new TextBox();
            AutomationProperties.SetName(field,"Draft");
            var button=new Button{Content="Count"};
            int count=0;
            button.Click+=(_,_)=>count++;
            var form=new Window{Title=token+"Form",Width=340,Height=170,ShowActivated=false,
                Content=new StackPanel{Children={field,button}}};
            form.Show();
            var native=Handle(form);
            var dir=Directory.CreateTempSubdirectory("Companion-"+token);
            string path=Path.Combine(dir.FullName,"page.html");
            File.WriteAllText(path,"<!doctype html><title>"+token+"Web</title><input aria-label='Draft' oninput=\"if(this.value==='Hello fixture')document.title+=' filled'\"><button onclick=\"document.title+=' done'\">Count</button>");
            using var child=Process.Start(new ProcessStartInfo(exe){
                UseShellExecute=false,ArgumentList={"--user-data-dir="+Path.Combine(dir.FullName,"profile"),"--no-first-run",
                "--no-default-browser-check","--disable-background-mode","--disable-sync",
                "--force-renderer-accessibility=complete","--disable-features=CalculateNativeWinOcclusion","--disable-backgrounding-occluded-windows","--disable-background-networking",new Uri(path).AbsoluteUri}})!;
            nint web=0;
            try{
                await Task.Run(()=>{
                    Wait(()=>{
                        var found=Find(browser,token+"Web",true);
                        if(found.Count!=1||Pid(found[0])!=child.Id)return false;
                        web=found[0];return true;
                    },"isolated browser");
                    Thread.Sleep(1200);
                    Require(Title(web).Contains(token),"Browser changed page");
                    foreach(char ch in Title(web))if(char.GetUnicodeCategory(ch)==System.Globalization.UnicodeCategory.Format)
                        Console.WriteLine($"Fixture caption format mark U+{(int)ch:X4}");
                    var ready=Automation();
                    _=ready.ElementFromHandle(web).FindAll(Desc,ready.CreateTrueCondition());
                    Thread.Sleep(550);
                    if(!roundTrip)ShowWindow(web,6);
                    form.Dispatcher.Invoke(()=>form.WindowState=WindowState.Minimized);
                    Thread.Sleep(550);
                    Require((roundTrip||IsIconic(web))&&IsIconic(native),"Minimize failed");
                    var uia=Automation();
                    // Request the accessibility tree after minimizing. Some browser
                    // providers replace their renderer host during the transition.
                    Wait(()=>{
                        var tree=uia.ElementFromHandle(web).FindAll(Desc,uia.CreateTrueCondition());
                        for(int i=0;i<tree.Length;i++){
                            var node=tree.GetElement(i);
                            if(node.CurrentControlType==50004&&node.CurrentName=="Draft")return true;
                        }
                        Thread.Sleep(180);
                        return false;
                    },"accessible Draft field on test page");
                    using var x=new Worker("Codex");
                    using var y=new Worker("Claude");
                    using var z=new Worker("Codex");
                    if(roundTrip||Array.IndexOf(args,"--watch")>=0){
                        x.Start("Web","fill","Draft",browser);
                        y.Start("Form","fill","Draft");
                        x.Panel();y.Panel();
                        Require(x.PanelHandle==y.PanelHandle,"Missing shared panel");
                        x.CheckDock();
                        if(roundTrip){
                            ShowWindow(web,6);
                            Wait(()=>IsIconic(web),"minimize browser");
                            Thread.Sleep(400);
                        }
                        x.Press("Watch app");
                        Wait(()=>!IsIconic(web),"Watch browser");
                        Require(IsIconic(native)&&!Title(web).Contains(" filled"),"Watch affected another target or approved");
                        x.Press("Allow once");y.Press("Allow once");
                        y.Press("Watch app");
                        Wait(()=>!IsIconic(native),"Watch WPF");
                        x.ExpectWebFill();y.Expect(true,"verified");
                        Wait(()=>Title(web).Contains(" filled")&&form.Dispatcher.Invoke(()=>field.Text=="Hello fixture"),"watch fill");
                        Console.WriteLine("Watch restored browser before approval and WPF during work. Both fields verified.");
                        x.Start("Web","invoke","Count",browser);x.Panel();
                        y.Start("Form");y.Panel();
                        x.Press("Allow once");y.Press("Allow once");
                        ShowWindow(web,7);
                        form.Dispatcher.Invoke(()=>form.WindowState=WindowState.Minimized);
                        x.Expect(true,"invoked");y.Expect(true,"invoked");
                        Wait(()=>Title(web).Contains(" done")&&form.Dispatcher.Invoke(()=>count==1),"buttons after minimizing");
                        Require(IsIconic(web)&&IsIconic(native),"Unexpected restore");
                        Console.WriteLine("Minimized both after approval. Both buttons delivered once.");
                        return;
                    }
                    var sentinel= form.Dispatcher.Invoke(()=>{
                        var w=new Window{Title=token+"Focus",Content=new Button{Content="Test foreground"},Width=240,Height=100,ShowActivated=false};
                        w.Show();return Handle(w);
                    });
                    int samples=0,changed=0,watch=0;
                    var focus=GetForegroundWindow();
                    var point=Position();
                    using var monitor=new Timer(_=>{
                        if(!IsIconic(native)||!IsIconic(web))Interlocked.Or(ref changed,1);
                        if(Volatile.Read(ref watch)==1){
                            if(Position()!=point&&(Interlocked.Or(ref changed,4)&4)==0)Console.WriteLine($"Pointer delta {Position().X-point.X}, {Position().Y-point.Y} at sample {samples}");
                            if(GetForegroundWindow()!=focus)Interlocked.Or(ref changed,2);
                            Interlocked.Increment(ref samples);
                        }
                    },null,0,10);
                    void ApproveFixtures(){
                        Volatile.Write(ref watch,0);
                        x.Press("Allow once");y.Press("Allow once");
                        Thread.Sleep(130);
                        var b=AutomationElement.FromHandle(sentinel).FindFirst(System.Windows.Automation.TreeScope.Descendants,
                            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
                        ((InvokePattern)b.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                        Thread.Sleep(170);
                        point=Position();
                        focus=GetForegroundWindow();
                        Require(focus!=0&&focus!=native&&focus!=web&&!x.Owns(focus)&&!y.Owns(focus),"Missing unrelated foreground");
                        Volatile.Write(ref watch,1);
                    }
                    x.Start("Web","fill","Draft",browser);x.Panel();
                    y.Start("Form","fill","Draft");y.Panel();
                    z.Start("Web","invoke","Count",browser);z.Expect(false,"reserved");
                    z.Start("Form","move");z.Expect(false,"Busy");
                    ApproveFixtures();
                    x.ExpectWebFill();y.Expect(true,"verified");
                    Require(form.Dispatcher.Invoke(()=>field.Text=="Hello fixture"),"WPF fill failed");
                    Wait(()=>Title(web).Contains(" filled"),"page JS did not observe exact text");
                    Console.WriteLine($"{browser} and WPF text verified by fixtures. Change mask {changed}.");
                    x.Start("Web","invoke","Count",browser);x.Panel();
                    y.Start("Form");y.Panel();
                    ApproveFixtures();
                    x.Expect(true,"invoked");y.Expect(true,"invoked");
                    Wait(()=>Title(web).Contains(" done")&&form.Dispatcher.Invoke(()=>count==1),"button effects");
                    Require(changed==0&&samples>80,$"Change mask {changed} (1 restored, 2 focus, 4 pointer)");
                    Console.WriteLine($"Both buttons verified. Both minimized, foreground and pointer stable across {samples} samples.");
                });
            }finally{
                if(web!=0&&Pid(web)==child.Id)PostMessageW(web,0x10,0,0);
                if(!child.WaitForExit(2500)){child.Kill(true);child.WaitForExit();}
                try{dir.Delete(true);}catch(IOException){Console.WriteLine("Temporary fixture retained in "+dir.FullName);}
                application.Shutdown();
            }
        };
        application.Run();
    }
}
