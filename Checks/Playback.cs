using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using static Win;

// Restrict UI automation to our temporary test pad. Do not approve actions.
static class Playback {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint FindWindow(string? type,string title);
    [DllImport("user32.dll")]static extern uint GetDpiForWindow(nint h);
    [DllImport("user32.dll")]static extern bool PostMessageW(nint window,int message,nint wp,nint lp);
    const string Pad="Omvia  •  Test pad";
    static void Wait(Func<bool> condition,string description){
        var clock=Stopwatch.StartNew();
        while(!condition()){
            if(clock.ElapsedMilliseconds>4200)throw new Exception("Timed out: "+description);
            Thread.Sleep(12);
        }
    }
    sealed class Panel {
        readonly AutomationElement panel;
        readonly nint handle;
        readonly int workerPid;
        public Panel(string name,int pid){
            workerPid=pid;
            nint h=0;
            Wait(()=>{h=FindWindow(null,"Omvia");return h!=0&&Pid(h)==pid;},"panel");
            handle=h;
            Wait(()=>Pid(FindWindow(null,Pad))==pid,"test pad");
            panel=AutomationElement.FromHandle(h);
            Wait(()=>Find(name)!=null&&Find("Checklist")!=null,"expected agent");
        }
        public AutomationElement? Find(string text)=>panel.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,text));
        public void Press(string text){
            var b=Find(text)??throw new Exception("Missing "+text);
            if(!b.Current.IsEnabled)throw new Exception("Disabled "+text);
            ((InvokePattern)b.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        }
        public void Hot(char c){
            // Exercise this test window's WM_HOTKEY handler without typing into other apps.
            if(Pid(handle)!=workerPid||!PostMessageW(handle,0x312,c,3|(c<<16)))throw new Exception("Shortcut unavailable");
        }
    }
    public static void Guide(string name,int pid){
        var p=new Panel(name,pid);
        p.Hot('L');
        Wait(()=>p.Find("Click the editor")==null,"collapse");
        p.Hot('L');
        Wait(()=>p.Find("Click the editor")!=null,"expand");
        p.Hot('I');
        Wait(()=>p.Find("Instructions")!=null,"open editor");
        ValuePattern Field()=> (ValuePattern)p.Find("Instructions")!.GetCurrentPattern(ValuePattern.Pattern);
        Field().SetValue("Use a shorter greeting");
        if(p.Find("Allow once")!.Current.IsEnabled)throw new Exception("Approval enabled while editing");
        p.Press("Back");
        Wait(()=>p.Find("Instructions")==null,"close editor");
        p.Press("Edit instructions");
        Wait(()=>p.Find("Instructions")!=null,"reopen editor");
        if(Field().Current.Value!="Use a shorter greeting")throw new Exception("Draft lost");
        Field().SetValue(Field().Current.Value+" for "+name+" ✓");
        p.Press("Send & stop");
    }
    static void Exercise(string name,bool stop){
        var exe=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../Native/bin/Release/net10.0-windows/Omvia.exe"));
        using var child=Process.Start(new ProcessStartInfo(exe,"--test-pad"){
            UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true
        })!;
        try{
            child.StandardInput.WriteLine("{\"Agent\":\""+name+"\",\"Action\":\"demo\"}");
            child.StandardInput.Close();
            nint Own(string title){
                var h=FindWindow(null,title);
                return h!=0 && Pid(h)==child.Id?h:0;
            }
            Wait(()=>Own("Omvia Aurora")!=0,"aurora");
            var p=new Panel(name,child.Id);
            Wait(()=>p.Find("Moving to target")!=null||p.Find("Paused")!=null,"in motion");
            var pos=Position();
            SetCursorPos(pos.X<550?620:420,365);
            Wait(()=>p.Find("Paused")!=null,"manual pause");
            foreach(int x in new[]{430,565,630}){
                SetCursorPos(x,350);
                Wait(()=>{
                    var h=Own("Omvia pointer");
                    if(h==0)return false;
                    double d=GetDpiForWindow(h)/96.0;
                    var rect=Bounds(h);
                    return Math.Abs(rect.Left+Halo.Hotspot*d-x)<=1&&Math.Abs(rect.Top+Halo.Hotspot*d-350)<=1;
                },"pointer following");
            }
            if(stop){
                if(name=="Codex")p.Press("Stop");else p.Hot('X');
            }else{
                if(name=="Codex")p.Press("Resume");else p.Hot('R');
                var pad=AutomationElement.FromHandle(Own(Pad));
                var field=pad.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
                var value=(ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern);
                Wait(()=>value.Current.Value.Length>=2,"partial greeting");
                if(name=="Codex")p.Press("Pause");else p.Hot('P');
                Wait(()=>p.Find("Paused")!=null,"button pause");
                Thread.Sleep(90);
                string prefix=value.Current.Value;
                Thread.Sleep(430);
                if(prefix!=value.Current.Value||prefix.Length>=16)throw new Exception("Typing continued during pause");
                p.Press("Resume");
            }
            if(!child.WaitForExit(5000))throw new Exception("Session still open");
            var result=child.StandardOutput.ReadToEnd().Trim();
            if(!result.Contains(stop?"Stop pressed":"verified"))throw new Exception(result);
            if(Own("Omvia Aurora")!=0||Own("Omvia pointer")!=0)throw new Exception("Overlay remained");
            Console.WriteLine(name+" · "+result);
        }finally{
            if(!child.HasExited){child.Kill();child.WaitForExit();}
        }
    }
    public static void Run(){
        foreach(var name in new[]{"Codex","Claude"}){
            Exercise(name,false);
            Exercise(name,true);
        }
    }
}
