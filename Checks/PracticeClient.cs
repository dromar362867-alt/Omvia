using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows.Automation;
using static Win;

static partial class AppChecks {
    public static void PracticeClient(){
        var path=Path.GetFullPath("Packaging/work/app");
        var practice=path+"/engine/OmviaPractice.exe";
        string client=Array.IndexOf(Environment.GetCommandLineArgs(),"--codex")>=0?"Codex":"Claude";
        var dir=Directory.CreateTempSubdirectory("Omvia-Practice");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        using var pad=Process.Start(new ProcessStartInfo(practice){UseShellExecute=false})!;
        using var bridge=Process.Start(new ProcessStartInfo(path+"/runtime/python.exe"){
            UseShellExecute=false,WorkingDirectory=path,RedirectStandardInput=true,RedirectStandardOutput=true,
            ArgumentList={"-I","-B",path+"/companion.py",client}})!;
        try{
            Wait(()=>{pad.Refresh();return pad.MainWindowHandle!=0;},"practice");
            nint fixture=pad.MainWindowHandle;
            Require(Pid(fixture)==pad.Id&&SetWindowText(fixture,token),"Disposable practice only");
            void Send(object packet)=>bridge.StandardInput.WriteLine(JsonSerializer.Serialize(packet));
            Send(new{jsonrpc="2.0",id=1,method="initialize",@params=new{protocolVersion="2025-06-18",capabilities=new{},clientInfo=new{name="fixture",version="1"}}});
            string init=bridge.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(15)).Result!;
            Require(init.Contains("Omvia"),"Handshake");
            Send(new{jsonrpc="2.0",method="notifications/initialized"});
            var steps=new object[]{new{action="fill",control="Title",text="Friday check-in"},
                new{action="fill",control="Draft",text="Friday at 10 works for me."},new{action="invoke",control="Preview"}};
            Send(new{jsonrpc="2.0",id=2,method="tools/call",@params=new{name="app_plan",
                arguments=new{app="OmviaPractice",title_contains=token,steps}}});
            var reply=bridge.StandardOutput.ReadLineAsync();
            foreach(string expected in new[]{"Friday check-in","Friday at 10 works for me.","Preview"}){
                AutomationElement? allow=null;
                Wait(()=>{
                    if(reply.IsCompleted)throw new Exception(reply.Result);
                    Require(Pid(fixture)==pad.Id&&Title(fixture)==token,"Practice window changed");
                    var panel=FindWindow(null,"Omvia · Agents");
                    if(panel==0)return false;
                    try{
                        using var hub=Process.GetProcessById((int)Pid(panel));
                        if(!string.Equals(hub.MainModule!.FileName,Path.Combine(path,"engine","Omvia.exe"),StringComparison.OrdinalIgnoreCase))return false;
                        var root=AutomationElement.FromHandle(panel);
                        var row=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,client+" · OmviaPractice"));
                        if(row==null)return false;
                        var labels=row.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
                        bool safe=false;
                        foreach(AutomationElement e in labels){
                            var text=e.Current.Name;
                            if(text.Contains(token)&&text.Contains(expected))safe=true;
                        }
                        if(!safe)return false;
                        allow=row.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Allow once"));
                        return allow!=null&&allow.Current.IsEnabled;
                    }catch(ElementNotAvailableException){return false;}
                },"fixture step "+expected);
                ((InvokePattern)allow!.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                Thread.Sleep(250);
            }
            var completed=reply.WaitAsync(TimeSpan.FromSeconds(10)).Result!;
            Require(completed.Contains("3 actions completed"),completed);
            var preview=AutomationElement.FromHandle(fixture).FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.NameProperty,"Friday check-in\nFriday at 10 works for me."));
            Require(preview!=null,"Missing preview");
            Console.WriteLine(client+" packaged MCP client completed three steps in one tool call and verified the disposable preview.");
        }finally{
            bridge.StandardInput.Close();
            if(!bridge.WaitForExit(4000))bridge.Kill(true);
            if(!pad.HasExited)pad.CloseMainWindow();
        }
    }
}
