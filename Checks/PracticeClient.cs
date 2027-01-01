using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using static Win;

static partial class AppChecks {
    public static void PracticeClient(){
        var path=Path.GetFullPath("Packaging/work/app");
        var practice=path+"/engine/OmviaPractice.exe";
        string client=Array.IndexOf(Environment.GetCommandLineArgs(),"--codex")>=0?"Codex":"Claude";
        bool rounds=Array.IndexOf(Environment.GetCommandLineArgs(),"--rounds")>=0;
        bool stale=Array.IndexOf(Environment.GetCommandLineArgs(),"--stale")>=0;
        Require(rounds||!stale,"--stale needs --rounds");
        var dir=Directory.CreateTempSubdirectory("Omvia-Practice");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        using var pad=Process.Start(new ProcessStartInfo(practice){UseShellExecute=false,Arguments=rounds?"--rounds":""})!;
        bool viaCodex=Environment.GetCommandLineArgs().Contains("--codex-client");
        Require(!viaCodex||client=="Codex"&&rounds&&Environment.GetCommandLineArgs().Contains("--goal"),"Use --rounds --goal --codex");
        var adapter=Path.GetFullPath("Packaging/test_codex_client.py");
        using var bridge=Process.Start(new ProcessStartInfo(path+"/runtime/python.exe"){
            UseShellExecute=false,WorkingDirectory=path,RedirectStandardInput=true,RedirectStandardOutput=true,
            ArgumentList={"-I","-B",viaCodex?adapter:path+"/companion.py",client}})!;
        try{
            Wait(()=>{pad.Refresh();return pad.MainWindowHandle!=0;},"practice");
            nint fixture=pad.MainWindowHandle;
            Require(Pid(fixture)==pad.Id&&SetWindowText(fixture,rounds?token+"A":token),"Disposable practice only");
            void Send(object packet)=>bridge.StandardInput.WriteLine(JsonSerializer.Serialize(packet));
            Send(new{jsonrpc="2.0",id=1,method="initialize",@params=new{protocolVersion="2025-06-18",capabilities=new{},clientInfo=new{name="fixture",version="1"}}});
            string init=bridge.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(viaCodex?45:15)).Result!;
            Require(init.Contains("Omvia"),"Handshake");
            Send(new{jsonrpc="2.0",method="notifications/initialized"});
            if(rounds){PracticeRounds(pad,bridge,fixture,path,client,stale);return;}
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

    static void PracticeRounds(Process pad,Process bridge,nint fixture,string path,string client,bool stale){
        string primary=token+"A";
        int last=1,calls=0,requestBytes=0,resultBytes=0;
        void Measure(string tool,object arguments,JsonElement receipt){
            calls++;
            requestBytes+=JsonSerializer.SerializeToUtf8Bytes(new{name=tool,arguments}).Length;
            resultBytes+=System.Text.Encoding.UTF8.GetByteCount(receipt.GetRawText());
            Console.WriteLine($"Cumulative calls={calls}, request bytes={requestBytes}, receipt bytes={resultBytes}");
        }
        async Task<JsonElement> Call(string tool,object arguments){
            int id=++last;
            bridge.StandardInput.WriteLine(JsonSerializer.Serialize(new{jsonrpc="2.0",id,method="tools/call",@params=new{name=tool,arguments}}));
            while(true){
                string line=await bridge.StandardOutput.ReadLineAsync().ConfigureAwait(false)??throw new Exception("MCP bridge closed");
                using var packet=JsonDocument.Parse(line);
                if(packet.RootElement.TryGetProperty("id",out var got)&&got.ValueKind==JsonValueKind.Number&&got.GetInt32()==id)
                    return packet.RootElement.Clone();
            }
        }
        JsonElement Finish(Task<JsonElement> call)=>call.WaitAsync(TimeSpan.FromSeconds(20)).Result;
        bool Failed(JsonElement result)=>result.TryGetProperty("isError",out var flag)&&flag.ValueKind==JsonValueKind.True;
        JsonElement Body(JsonElement packet){
            Require(packet.TryGetProperty("result",out var result)&&!Failed(result),packet.GetRawText());
            return JsonSerializer.Deserialize<JsonElement>(result.GetProperty("content")[0].GetProperty("text").GetString()!);
        }
        string Flat(string text)=>string.Join(" ",text.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
        void Guard()=>Require(!pad.HasExited&&Pid(fixture)==pad.Id&&Title(fixture)==primary,"Practice window changed");
        void Press(AutomationElement button)=>((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
        AutomationElement? Find(ControlType type,string name)=>AutomationElement.FromHandle(fixture).FindFirst(TreeScope.Descendants,
            new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,type),new PropertyCondition(AutomationElement.NameProperty,name)));
        void Reset(){
            Guard();
            var old=Find(ControlType.Edit,"Notes")!.GetRuntimeId();
            Press(Find(ControlType.Button,"Reset")!);
            Wait(()=>Find(ControlType.Edit,"Notes") is {} notes&&!old.SequenceEqual(notes.GetRuntimeId()),"practice reset");
        }
        // Presses Allow once only on a row showing every expected string, and returns the text that was approved.
        string Allow(Task<JsonElement> call,string step,string[] expected,Action? before=null,bool deny=false,int lane=0,string? command=null){
            bool interrupted=false;
            string seen="no approval row";
            var until=DateTime.UtcNow.AddSeconds(30);
            while(DateTime.UtcNow<until){
                if(call.IsCompleted){
                    // After an interruption the engine may withdraw the approval and reply by itself.
                    if(interrupted)return seen;
                    throw new Exception(step+" ended early: "+call.Result.GetRawText());
                }
                Thread.Sleep(40);Guard();
                foreach(string title in new[]{"Omvia · Agents","Omvia"})try{
                    nint panel=FindWindow(null,title);
                    if(panel==0||lane!=0&&title!="Omvia · Agents")continue;
                    using var hub=Process.GetProcessById((int)Pid(panel));
                    if(!string.Equals(hub.MainModule!.FileName,Path.Combine(path,"engine","Omvia.exe"),StringComparison.OrdinalIgnoreCase))continue;
                    var row=title=="Omvia"?AutomationElement.FromHandle(panel):AutomationElement.FromHandle(panel).FindFirst(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.NameProperty,client+(lane==0?"":" "+lane)+" · OmviaPractice"));
                    if(row==null)continue;
                    seen=Flat(string.Join("\n",row.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text))
                        .Cast<AutomationElement>().Select(e=>e.Current.Name)));
                    if((command==null||command=="Deny")&&(!seen.Contains(lane==2?token+"B":primary)||!expected.All(s=>seen.Contains(s))))continue;
                    if(deny||command!=null){
                        var no=row.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,command??"Deny"));
                        if(no==null)continue;
                        Press(no);return seen;
                    }
                    var review=row.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Review"));
                    if(review!=null&&review.Current.IsEnabled){Press(review);Thread.Sleep(1150);continue;}
                    var allow=row.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Allow once"));
                    if(allow==null||!allow.Current.IsEnabled)continue;
                    if(before!=null){before();if(lane!=0)return seen;before=null;interrupted=true;continue;}
                    Press(allow);
                    Thread.Sleep(250);
                    return seen;
                }catch(Exception e)when(e is ElementNotAvailableException or ElementNotEnabledException){}
                Thread.Sleep(100);
            }
            throw new Exception("Timed out at "+step+", last saw: "+seen);
        }
        string[] Check(JsonElement body,string approved,string[] expected){
            string raw=body.GetRawText();
            Require(!string.IsNullOrEmpty(body.GetProperty("snapshot").GetString()),"Missing snapshot: "+raw);
            var labels=body.GetProperty("labels").EnumerateArray().Select(l=>l.GetString()!).ToArray();
            Require(expected.All(s=>labels.Contains(s)),"Missing labels: "+raw);
            Require(labels.All(l=>approved.Contains(Flat(l))),"Shared labels were not all approved. Approved: "+approved+" Shared: "+raw);
            return labels;
        }

        string[] pageOne={"Field · Notes","Button · Next"},pageTwo={"Field · Notes","Button · Preview"};
        string[] values={"Friday check-in","Friday at 10 works for me."};
        if(Mode("--team")){
            Require(Mode("--packaged"),"Team checks require disposable packaged Practice");
            using var peer=Process.Start(new ProcessStartInfo(path+"/engine/OmviaPractice.exe"){UseShellExecute=false,Arguments="--rounds"})!;
            try{
                Wait(()=>{peer.Refresh();return peer.MainWindowHandle!=0;},"peer");
                var other=peer.MainWindowHandle;
                Require(Pid(other)==peer.Id&&SetWindowText(other,token+"B"),"Other fixture");
                bool handoff=Mode("--handoff"),cancel=Mode("--cancel"),withhold=Mode("--deny");
                var a=new{app="OmviaPractice",title_contains=primary,budget=3};
                var b=a with{title_contains=token+"B",budget=1};
                var fill=new{lane=1,action="fill",control="Notes",text=values[0]};
                object[] steps=[fill,fill with{lane=2,text="Peer draft"},new{lane=1,action="invoke",control="Next"},fill with{text=values[1]}];
                void Reject(object args,string expected){
                    var result=Finish(Call("app_team",args)).GetProperty("result");
                    Require(Failed(result)&&result.GetRawText().Contains(expected),result.GetRawText());
                }
                Reject(new{targets=new[]{a with{budget=2},b},steps},"budget");
                Reject(new{targets=new[]{a,b with{title_contains=primary[2..]}},steps},"same window");
                Reject(new{targets=new[]{a,b},steps=new object[]{fill, new{lane=2,action="invoke",control="Send"}}},"blocked");
                bool paired=Mode("--paired");
                Reject(new{targets=new[]{a,b},steps,handoff=true,paired=true},"Choose paired");
                var request=new{targets=new[]{a,b},steps,handoff,paired};
                var team=Call("app_team",request);
                void Act(int lane,string expected,string? command=null){
                    Require(!peer.HasExited&&Pid(other)==peer.Id&&Title(other)==token+"B","Lost peer");
                    var shown=Allow(team,$"lane {lane} {expected} {command}",[expected],lane:lane,command:command);
                    if(expected==values[1])Require(shown.Contains("2/3 actions used"),"Progress did not span pages");
                }
                void Peer(){
                    if(!paired)Act(2,handoff?"Agent 1 verified 2":"Field · Notes");
                    Act(2,"Peer draft");
                    Act(2,"Button · Next");
                }
                if(Mode("--stop-team")){
                    Allow(team,"stop both",pageOne,()=>{
                        var panel=FindWindow(null,"Omvia · Agents");
                        using var hub=Process.GetProcessById((int)Pid(panel));
                        Require(string.Equals(hub.MainModule!.FileName,Path.Combine(path,"engine","Omvia.exe"),StringComparison.OrdinalIgnoreCase),"Wrong host");
                        var root=AutomationElement.FromHandle(panel);
                        Require(root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Group)).Count==2,"Expected both rows");
                        Require(root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Esc · Stop all"))!=null,"Missing stop hint");
                        Press(root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Stop all")));
                    },lane:1,command:null);
                    var stopped=Body(Finish(team));
                    Require(stopped.GetProperty("lanes").EnumerateArray().All(l=>l.GetProperty("completed").GetInt32()==0&&l.GetProperty("stop").GetString()=="blocked"),stopped.GetRawText());
                    Console.WriteLine("Stop all cancelled both reviews.");
                    return;
                }
                Act(1,"Button · Next");
                if(paired){
                    Act(2,"Field · Notes",withhold?"Deny":null);
                    if(withhold){
                        var blocked=Body(Finish(team));
                        Require(blocked.GetProperty("lanes").EnumerateArray().All(x=>x.GetProperty("completed").GetInt32()==0)
                            &&blocked.GetRawText().Contains("peer_unready"),blocked.GetRawText());
                        Console.WriteLine(blocked.GetRawText());return;
                    }
                }
                Act(1,values[0]);
                if(!handoff){
                    Act(1,values[0],"Pause");
                    Peer();
                    Act(1,values[0],cancel?"Stop":"Resume");
                }
                if(!cancel){
                    Act(1,"Next");
                    Act(1,"Button · Preview");
                    Act(1,values[1]);
                    Act(1,handoff?"Allow agent 2":"Button · Preview",withhold?"Deny":null);
                    if(handoff&&!withhold)Peer();
                }
                var result=Body(Finish(team));
                Measure("app_team",request,result);
                var lanes=result.GetProperty("lanes");
                Console.WriteLine(result.GetRawText());
                Require(lanes[0].GetProperty("stop").GetString()==(cancel?"blocked":withhold?"labels_withheld":"finished")&&
                    lanes[0].GetProperty("completed").GetInt32()==(cancel?0:3)&&
                    lanes[0].GetProperty("verified_fills").GetInt32()==(cancel?0:2)&&
                    lanes[1].GetProperty("stop").GetString()==(handoff&&withhold?"not_started":"finished")&&
                    !result.GetRawText().Contains(token)&&!result.GetRawText().Contains("draft"),"Team receipt");
                string Read(nint handle){
                    var edit=AutomationElement.FromHandle(handle).FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
                    return ((ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
                }
                Guard();
                string left=Read(fixture),right=Read(other);
                Require(left==(cancel?"":values[1]),$"First readback failed ({left.Length} characters)");
                Require(right==(handoff&&withhold?"":"Peer draft"),$"Peer readback failed ({right.Length} characters)");
            }finally{if(!peer.HasExited)peer.CloseMainWindow();}
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--goal")){
            var pages=values.Select((text,i)=>new{steps=new object[]{
                new{action="fill",control="Notes",text},
                new{action="invoke",control=i==0?"Next":"Preview"}}}).ToArray();
            var request=new{app="OmviaPractice",title_contains=primary,rounds=pages};
            var goal=Call("app_goal",request);
            Allow(goal,"initial map",pageOne);
            Allow(goal,"first draft",[values[0]]);
            Allow(goal,"next",["Next"]);
            bool deny=Environment.GetCommandLineArgs().Contains("--deny");
            Allow(goal,"new page",pageTwo,null,deny);
            if(!deny){
                if(stale)Allow(goal,"replaced draft",[values[1]],Reset);
                else{
                    Allow(goal,"second draft",[values[1]]);
                    Allow(goal,"preview",["Preview"]);
                    Allow(goal,"last review",pageTwo);
                }
            }
            var packet=Finish(goal);
            string raw=packet.GetRawText();
            Require(!raw.Contains(primary)&&!raw.Contains(values[0])&&!raw.Contains(values[1])&&
                !raw.Contains("Preview")&&!raw.Contains("snapshot")&&!raw.Contains("Notes"),raw);
            var receipt=Body(packet);
            Measure("app_goal",request,receipt);
            bool stopped=deny||stale;
            string stop=deny?"labels_withheld":stale?"blocked":"finished";
            Require(receipt.GetProperty("stop").GetString()==stop&&receipt.GetProperty("rounds").GetInt32()==(stopped?1:2)&&
                receipt.GetProperty("transitions").GetInt32()==(deny?0:1),raw);
            Require(receipt.GetProperty("goal").GetString()=="unverified"&&
                receipt.GetProperty("completed").GetInt32()==(stopped?2:4)&&
                receipt.GetProperty("verified_fills").GetInt32()==(stopped?1:2),raw);
            Guard();
            if(stopped){
                var field=Find(ControlType.Edit,"Notes")!;
                Require(((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).Current.Value=="","Unexpected second fill");
            }else Require(Find(ControlType.Text,values[0]+"\n"+values[1])!=null,"Missing final preview");
            Console.WriteLine(client+" one app_goal: "+receipt.GetRawText());
            return;
        }
        var watch=new{app="OmviaPractice",title_contains=primary,continuation=true};
        var reply=Call("watch_window",watch);
        string shown=Allow(reply,"watch labels",pageOne);
        var state=Body(Finish(reply));
        Check(state,shown,pageOne);
        Measure("watch_window",watch,state);
        bool Mode(string flag)=>Environment.GetCommandLineArgs().Contains(flag);
        void Refuse(string id){
            var result=Finish(Call("app_plan",new{app="OmviaPractice",title_contains=primary,snapshot=id,
                steps=new[]{new{action="invoke",control="Next"}}})).GetProperty("result");
            Require(Failed(result)&&result.GetRawText().Contains("Stale observation"),result.GetRawText());
        }
        string initial=state.GetProperty("snapshot").GetString()!;
        if(Mode("--expire")){
            Thread.Sleep(121000);Refuse(initial);Console.WriteLine("Expired snapshot refused.");return;
        }
        if(Mode("--swap")){
            Reset();Refuse(initial);Console.WriteLine("Identical controls replaced before approval. Refused.");return;
        }
        Refuse("BadReference");
        void OtherWorker(string name){
            using var other=Process.Start(new ProcessStartInfo(Path.Combine(path,"engine","Omvia.exe"),"--worker"){
                UseShellExecute=false,RedirectStandardInput=true,RedirectStandardOutput=true,CreateNoWindow=true})!;
            other.StandardInput.WriteLine(JsonSerializer.Serialize(new{Agent=name,Action="plan",Snapshot=initial,
                Sequence=new[]{new{Agent=name,Action="invoke",App="OmviaPractice",Match=primary,Control="Next"}}}));
            string line=other.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)).Result!;
            other.StandardInput.Close();
            Require(other.WaitForExit(4000)&&line.Contains("Stale observation"),line);
        }
        OtherWorker(client=="Claude"?"Codex":"Claude");
        OtherWorker(client);
        if(Mode("--restart")){
            bridge.StandardInput.Close();
            Require(bridge.WaitForExit(5000),"Worker still running");
            OtherWorker(client);Console.WriteLine("Restart discarded the observation.");return;
        }
        void Concurrent(){
            Require(Mode("--packaged"),"Use --packaged for parallel check");
            using var peer=Process.Start(new ProcessStartInfo(path+"/engine/OmviaPractice.exe"){UseShellExecute=false})!;
            try{
                Wait(()=>{peer.Refresh();return peer.MainWindowHandle!=0;},"second practice");
                var h=peer.MainWindowHandle;
                Require(Pid(h)==peer.Id&&SetWindowText(h,token+"B"),"Other fixture");
                using var second=new Worker(client=="Claude"?"Codex":"Claude");
                second.Start("B","fill","Draft","OmviaPractice");
                second.Panel();
                // The fixture driver can activate the panel. Simulate working elsewhere
                // after approval, before the 1.4 s dispatch delay elapses.
                second.Press("Allow once");
                var elapsed=Stopwatch.StartNew();
                var pointer=Position();
                Console.WriteLine($"After approval, panel active: {GetForegroundWindow()==second.PanelHandle}.");
                // Keep a third, unrelated disposable window in front of both targets.
                using var cover=Process.Start(new ProcessStartInfo(path+"/engine/OmviaPractice.exe"){UseShellExecute=false})!;
                try{
                    Wait(()=>{cover.Refresh();return cover.MainWindowHandle!=0;},"cover window");
                    var focus=cover.MainWindowHandle;
                    Require(Pid(focus)==cover.Id,"Lost cover");
                    var coverButton=AutomationElement.FromHandle(focus).FindFirst(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
                    if(GetForegroundWindow()!=focus)Press(coverButton);
                    Wait(()=>GetForegroundWindow()==focus,"foreground cover");
                    Thread.Sleep(100);
                    Require(elapsed.ElapsedMilliseconds<1200&&GetForegroundWindow()==focus&&Position()==pointer,
                        $"Cover setup ({elapsed.ElapsedMilliseconds} ms), focus={GetForegroundWindow()==focus}, pointer={Position()==pointer}");
                    int samples=0,changed=0;
                    using var timer=new Timer(_=>{
                        var active=GetForegroundWindow();
                        if(focus!=active&&(Interlocked.Or(ref changed,1)&1)==0)
                            Console.WriteLine($"Focus changed at {samples}, panel={active==second.PanelHandle}, peer={active==h}, primary={active==fixture}.");
                        if(pointer!=Position())Interlocked.Or(ref changed,2);
                        Interlocked.Increment(ref samples);
                    },null,0,10);
                    second.Expect(true,"verified");
                    timer.Change(Timeout.Infinite,Timeout.Infinite);
                    var field=AutomationElement.FromHandle(h).FindFirst(TreeScope.Descendants,new AndCondition(
                        new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
                        new PropertyCondition(AutomationElement.NameProperty,"Draft")));
                    Require(((ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern)).Current.Value=="Hello fixture","Peer readback failed");
                    Require(focus!=0&&changed==0&&samples>20&&pointer==Position()&&focus==GetForegroundWindow(),$"Foreground or pointer moved ({changed}, {samples} samples)");
                    Console.WriteLine($"Peer finished during receipt review. Stable focus and pointer over {samples} samples.");
                }finally{if(!cover.HasExited)cover.CloseMainWindow();}
            }finally{if(!peer.HasExited)peer.CloseMainWindow();}
        }
        for(int round=0;round<2;round++){
            if(round==1)Thread.Sleep(7000);
            string text=values[round],button=round==0?"Next":"Preview",name="round "+(round+1);
            string snapshot=state.GetProperty("snapshot").GetString()!;
            bool split=round==1&&Mode("--cap");
            object[] steps=[new{action="fill",control="Notes",text},new{action="invoke",control=button}];
            var planArgs=new{app="OmviaPractice",title_contains=primary,snapshot,steps=split?steps[..1]:steps};
            reply=Call("app_plan",planArgs);
            if(stale&&round==1){
                if(Mode("--late")){Allow(reply,"late swap",[text]);Reset();}
                else Allow(reply,"stale fill",[text],Reset);
                var packet=Finish(reply);
                if(!packet.GetRawText().Contains("Stale observation"))throw new Exception(packet.GetRawText());
                if(packet.TryGetProperty("result",out var result)&&!Failed(result)){
                    var plan=Body(packet);
                    Require(plan.GetProperty("completed").GetInt32()==0&&plan.GetProperty("verified_fills").GetInt32()==0,"Stale plan ran: "+packet.GetRawText());
                }
                Guard();
                var notes=Find(ControlType.Edit,"Notes");
                Require(notes!=null&&((ValuePattern)notes.GetCurrentPattern(ValuePattern.Pattern)).Current.Value==""
                    &&Find(ControlType.Button,"Preview")!=null,"Stale plan changed the practice page");
                Console.WriteLine(client+" packaged MCP client had its stale plan rejected and the field stayed empty: "+packet.GetRawText());
                return;
            }
            Allow(reply,name+" fill",new[]{text});
            if(!split)Allow(reply,name+" "+button,new[]{button});
            if(round==0&&(Mode("--deny")||Mode("--change"))){
                Allow(reply,"share",pageTwo,Mode("--change")?Reset:null,Mode("--deny"));
                var withheld=Body(Finish(reply));
                Require(withheld.GetProperty("completed").GetInt32()==2&&withheld.GetProperty("verified_fills").GetInt32()==1&&
                    withheld.GetProperty("labels_withheld").GetBoolean()&&withheld.GetProperty("snapshot").ValueKind==JsonValueKind.Null&&
                    !withheld.GetRawText().Contains("Preview")&&!withheld.GetRawText().Contains(text),"Disclosure after refusal");
                Refuse(initial);
                foreach(var file in Directory.EnumerateFiles(Environment.GetEnvironmentVariable("LOCALAPPDATA")!,"*",SearchOption.AllDirectories))
                    if(file.EndsWith(".log")||file.EndsWith(".json")){
                        string metadata=File.ReadAllText(file);
                        Require(!metadata.Contains("Preview")&&!metadata.Contains(text)&&!metadata.Contains(initial),"Disclosure in local history");
                    }
                Console.WriteLine("Withheld labels, retained action counts, no continuation or private history.");return;
            }
            shown=Allow(reply,name+" final labels",pageTwo,round==0&&Mode("--parallel")?Concurrent:null);
            state=Body(Finish(reply));
            Measure("app_plan",planArgs,state);
            string raw=state.GetRawText();
            var labels=Check(state,shown,pageTwo);
            Refuse(snapshot);
            Require(!raw.Contains(token)&&!raw.Contains(text)&&!raw.Contains("Handle")&&!raw.Contains("Ids"),"Private data in receipt");
            Require(!labels.Contains("Button · Next"),"Page one labels after "+name+": "+raw);
            Require(state.GetProperty("completed").GetInt32()==(split?1:2)&&state.GetProperty("verified_fills").GetInt32()==1,"Counts: "+raw);
            Require(state.GetProperty("goal").GetString()=="unverified","Goal: "+raw);
            string transition=state.GetProperty("transition").GetString()!;
            // Preview keeps the same controls, so only the page change must be observed.
            Require(transition=="observed"||round==1&&transition is "none" or "unknown","Transition: "+raw);
        }
        Guard();

        if(Mode("--cap")){
            string third=state.GetProperty("snapshot").GetString()!;
            reply=Call("app_plan",new{app="OmviaPractice",title_contains=primary,snapshot=third,steps=new[]{new{action="invoke",control="Preview"}}});
            Allow(reply,"third button",["Preview"]);Allow(reply,"third share",pageTwo);
            var lastReceipt=Body(Finish(reply));
            Require(lastReceipt.GetProperty("snapshot").ValueKind==JsonValueKind.Null&&lastReceipt.GetProperty("completed").GetInt32()==1,"Cap failed");
            Refuse(third);Console.WriteLine("Third round ended chain.");
        }
        Require(Find(ControlType.Text,values[0]+"\n"+values[1])!=null,"Missing preview of both rounds");
        Console.WriteLine(client+" packaged MCP client verified both values in the disposable preview.");
    }
}
