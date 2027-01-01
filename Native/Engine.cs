using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

partial class Program {
    // Derive the checklist from the same requests the engine executes.
    static string[] Labels(Request request){
        string app=request.App;
        if(request.Action=="watch")return [Prefs.T("Read visible controls","قراءة العناصر المرئية"),Prefs.T("Share approved labels","مشاركة الأسماء المحددة")];
        if(request.Action=="open")return [Prefs.T("Check app","فحص التطبيق"),Prefs.T("Open ","افتح ")+app];
        if(request.Action is "scroll" or "drag")return [Prefs.T("Verify control","تحقق من العنصر"),Prefs.T("Adjust and verify","تعديل وتحقق")];
        if(request.Action is "compare" or "ocr")return [Prefs.T("Select region","حدد المنطقة"),request.Action=="ocr"?Prefs.T("Review text","راجع النص"):Prefs.T("Compare locally","قارن محلياً")];
        if(request.Action=="view")return [Prefs.T("Preview "+app,"معاينة "+app),Prefs.T("Choose what to share","اختر الجزء المراد مشاركته")];
        if(request.Action is "guide" or "locate")return [Prefs.T("Check "+app,"تحقق من "+app),Prefs.T("Highlight without clicking","إبراز دون نقر")];
        if(request.Action=="draft")return [Prefs.T("Check empty field","التحقق من الحقل الفارغ"),Prefs.T("Fill and verify draft","كتابة المسودة والتحقق منها")];
        if(Prefs.Current.Arabic){
            var value=request.Action=="demo"?"Hello from "+request.Agent+"!":request.Text;
            return request.Action switch{
                "invoke" or "fill"=>["تحقق من نافذة "+app,(request.Action=="invoke"?"تفعيل الزر ":"تعبئة الحقل والتحقق ")+request.Control],
                "demo" or "note"=>[request.Action=="demo"?"العثور على لوحة التجربة":"العثور على تبويب فارغ","نقر المحرر","كتابة "+value,"التحقق من النص"],
                "move"=>["العثور على "+app,$"تحريك المؤشر إلى ({request.X}, {request.Y})"],
                "click"=>["العثور على "+app,$"تحريك المؤشر إلى ({request.X}, {request.Y})","تفعيل العنصر الموافق عليه"],
                _=>throw new Exception("Unknown action")};
        }
        switch(request.Action){
            case "invoke":case "fill":
                return new[]{"Check "+app+" window",request.Action=="invoke"?"Invoke “"+request.Control+"”":"Fill and verify “"+request.Control+"”"};
            case "demo":
            case "note":
                var text=request.Action=="demo"?"Hello from "+request.Agent+"!":request.Text;
                return new[]{request.Action=="demo"?"Find the test pad":"Find the blank Notepad tab",
                    "Click the editor","Type “"+text+"”","Verify the text"};
            case "move": return new[]{"Find "+app,$"Move to ({request.X}, {request.Y})"};
            case "click":return new[]{"Find "+app,$"Move to ({request.X}, {request.Y})","Invoke the approved control"};
            default:throw new Exception("Unknown action");
        }
    }
    static bool SingleLine(string value,int max){
        return !string.IsNullOrWhiteSpace(value)&&value.EnumerateRunes().Count()<=max&&
            !value.Any(c=>char.IsControl(c)||c is '\u2028' or '\u2029');
    }
    // Check all static prerequisites before dispatching the first action.
    // Live window, focus and editor state must still be checked per action.
    static bool Valid(Request item,bool test){
        if(item.Action=="demo")return true;
        if(item.Action=="open")return !test&&item.App is ("notepad" or "calculator" or "whatsapp")&&
            item.Match==""&&item.Control==""&&item.Text==""&&item.X==0&&item.Y==0;
        if(test||!SingleLine(item.Match,300))return false;
        return item.Action switch {
            "invoke" or "fill"=>SingleLine(item.App,100)&&SingleLine(item.Control,120)&&
                (item.Action=="invoke"?item.Text=="":SingleLine(item.Text,120)),
            "note"=>SingleLine(item.Text,120)&&!item.Text.Any(char.IsSurrogate),
            "watch"=>SingleLine(item.App,100)&&item.Text==""&&item.Control=="",
            "scroll" or "drag"=>SingleLine(item.App,100)&&SingleLine(item.Control,120)&&item.Text==""&&item.Y==0&&
                (item.Action=="scroll"?item.X is -1 or 1:item.X is >=0 and <=100),
            "compare" or "ocr"=>SingleLine(item.App,100)&&item.Control==""&&item.Text==""&&item.X==0&&item.Y==0,
            "locate"=>SingleLine(item.App,100)&&SingleLine(item.Control,60)&&item.Text=="",
            "draft" or "guide" or "view"=>SingleLine(item.App,100)&&item.Control==""&&
                (item.Action=="draft"?SingleLine(item.Text,120):item.Text=="")&&
                item.X is >=0 and <=100000&&item.Y is >=0 and <=100000,
            "move" or "click"=>SingleLine(item.App,100)&&item.X is >=0 and <=100000&&item.Y is >=0 and <=100000,
            _=>false
        };
    }
    record Result(bool ok,string message,string? guidance=null,int step=0,int completed=0,string? image=null,Observation? next=null);
    static async Task<Result> Execute(string line,bool test,bool worker,Task<string?>? input,int source=0,RoundState? round=null,LocalTarget? assignment=null,int beforePage=0){
        try{
            if(line.Length>65536)return new(false,"Request too long");
            var request=JsonSerializer.Deserialize<Request>(line,new JsonSerializerOptions{
                AllowDuplicateProperties=false,UnmappedMemberHandling=System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
            })??throw new Exception("Invalid request");
            if(request.Snapshot==null||request.Snapshot.Length>128||
               request.Snapshot!=""&&request.Action!="plan"||request.Continuation&&request.Action!="watch"||
               request.Sequence?.Any(a=>a==null||a.Continuation||a.Snapshot!="")==true)
                return new(false,"Invalid continuation.");
            bool team=request.Lane!=0;
            bool assign=request.Action=="assign";
            bool observe=team&&request.Action=="watch";
            if(request.Sequence?.Any(a=>a.Lane!=0||a.Budget!=0||a.Received!=0||a.Delegate)==true||
               (!team&&(assign||request.Budget!=0||request.Received!=0||request.Delegate))||
               (team&&(!worker||request.Agent is not ("Claude" or "Codex")||request.Lane is <1 or >2||
                request.Budget is <1 or >12||request.Received is <0 or >12||
                request.Received!=0&&(!observe||request.Lane!=2)||
                request.Delegate&&(request.Lane!=1||request.Action!="plan")||
                !(assign&&source==0||observe&&request.Continuation||request.Action=="plan"&&request.Snapshot!=""))))
                return new(false,"Invalid assignment.");
            if(source==0&&worker){
                if(request.Snapshot=="")ClearRounds();
                if(!team){assignmentState?.Dispose();assignmentState=null;}
            }
            // A bundled goal never hands its last continuation back to the client.
            if(source==0&&worker&&request==new Request(request.Agent,"discard"))
                return new(true,"Observation discarded.");
            var actions=request.Sequence??new[]{request};
            if(actions.Length is <1 or >8||actions.Any(a=>a.Agent!=request.Agent||a.Sequence!=null))
                return new(false,"Invalid action list");
            int invalid=Array.FindIndex(actions,item=>!Valid(item,test));
            if(invalid>=0)return new(false,$"Action {invalid+1} invalid. Nothing started.");
            if(actions.Any(a=>a.Action is "open" or "watch" or "locate" or "view" or "guide" or "draft" or "compare" or "ocr" or "scroll" or "drag")&&
               (!worker||source!=0&&!observe||request.Sequence!=null))return new(false,"Visual tools require one connected client request.");
            bool preflight=source==0&&worker&&request.Action=="preflight";
            bool plan=assign||preflight||request.Action=="plan";
            if(plan){
                if(!worker||request.Sequence==null||actions.Length>4||
                    actions.Any(a=>!a.AppOnly||a.App!=actions[0].App||a.Match!=actions[0].Match)||
                    actions.SkipLast(1).Any(a=>a.Action!="fill")||
                    actions.Select(a=>a.Control).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=actions.Length)
                    return new(false,"Use distinct fields in one window and at most one final button.");
            }
            if(!plan&&request.Sequence!=null&&(request.Action!="sequence"||actions.Any(a=>a.AppOnly)))
                return new(false,"App actions require individual requests.");
            if(source!=0&&!request.AppOnly&&!plan&&!observe)return new(false,"Only individual app actions use the shared panel.");
            try{
                Safety.Sequence(actions);
                if(plan)foreach(var a in actions)Safety.Warning(a,a.Match,a.Control,false);
            }
            catch{foreach(var a in actions)Activity.Record(a,"None","Blocked");throw;}
            if(assign)return Assign(request,actions);
            if(team&&source==0){
                var state=assignmentState??throw new InvalidOperationException("Missing assignment.");
                state.Consume(request,actions);
                if(observe){
                    var result=await Forward(line,input,worker,assignment:state.Target);
                    return result.ok&&result.next is {} approved?StartRounds(request.Agent,approved):result with{ok=false,next=null};
                }
            }
            if(preflight)return new(true,"Static checks passed.");
            if(source==0&&plan&&request.Snapshot!="")
                return await ContinueRounds(line,input,worker,request.Agent,request.Snapshot,actions);
            if(source!=0&&(round!=null)!=(request.Snapshot!=""))return new(false,RoundState.Stale);
            if(round!=null&&(!plan||round.Number is <1 or >MaxRounds||actions.Any(a=>
                !round.Before.Labels.Contains((a.Action=="fill"?"Field · ":"Button · ")+a.Control,StringComparer.OrdinalIgnoreCase))))
                return new(false,"Use only observed labels.");
            if(source==0&&(request.AppOnly||plan))return await Forward(line,input,worker);
            if(observe){
                if(assignment==null)return new(false,"Missing target.");
                actions[0]=request with{ShareWindow=assignment};
            }
            using var lease=new ActionLease(source){Round=round};
            try{lease.Acquire(actions[0]);}
            catch{Activity.Record(actions[0],"None","Unavailable");throw;}
            if(observe){
                if(assignment!.Handle!=lease.Window)return new(false,RoundState.Stale);
                assignment.Check();
            }
            lease.OpenSignals();
            if(team){
                lease.TeamStop=Signals.JoinTeam();
                if(lease.TeamStop.WaitOne(0))return new(false,"Stopped");
            }
            Prefs.Current=Prefs.Read();
            LocalTarget? pinned=plan?LocalTarget.Read(lease.Window):null;
            var planRevision=Prefs.Current.Revision;
            var groups=actions.Select(Labels).ToArray();
            var labels=groups.SelectMany(group=>group).ToArray();
            int offset=0;
            string message="";
            for(int index=0;index<actions.Length;index++){
                var item=actions[index];
                if(team&&plan)item=item with{Lane=request.Lane,Budget=request.Budget};
                if(plan){
                    try{pinned!.Check();if(Prefs.Read().Revision!=planRevision)throw new InvalidOperationException();}
                    catch{return new(false,"Plan window changed.",step:offset+1,completed:index);}
                }
                if(input?.IsCompleted==true)return new(false,"Assistant disconnected",step:offset+1,completed:index);
                Prefs.Current=Prefs.Read();
                lease.Offer=item.Action=="move"&&index+1<actions.Length&&actions[index+1]==item;
                lease.Done=beforePage+index;
                var session=new Session(item,test,worker&&!team,labels,offset,lease);
                bool ok=false;
                try{
                    var action=session.Run();
                    if(input!=null && await Task.WhenAny((Task)action,input)==input)
                        session.Disconnect();
                    message=await action;
                    ok=true;
                }catch(Exception e){
                    if(e is NullReferenceException or IndexOutOfRangeException or InvalidCastException)
                        CrashLog.Write("session",e);
                    message=e.Message;
                }
                Activity.Record(item,session.Decision,ok?"Completed":session.Cancelled?"Stopped":"Failed");
                await session.End(message,ok);
                if(lease.TeamStop?.WaitOne(0)==true||lease.Stop.WaitOne(0))return new(false,"Stopped",step:session.Step,completed:index+(ok?1:0));
                if(!ok)return new(false,message,session.Guidance,session.Step,index);
                if(observe)return new(session.Observed!=null,"",next:session.Observed);
                if(request.Continuation)return session.Observed is {} seen
                    ?StartRounds(request.Agent,seen):new(false,"No approved observation.");
                if(session.SharedImage!=null)return new(true,message,image:session.SharedImage);
                offset+=groups[index].Length;
            }
            if(round!=null){
                // Keep the same window lease through the final consent and re-read.
                var share=new Request(request.Agent,"watch",actions[0].App,actions[0].Match,Continuation:true,Lane:request.Lane,Budget:request.Budget,Delegate:request.Delegate){ShareWindow=pinned};
                lease.Done=beforePage+actions.Length;
                var receipt=new Session(share,false,false,Labels(share),0,lease);
                bool shared=false;
                try{
                    var pending=receipt.Run();
                    if(input!=null&&await Task.WhenAny((Task)pending,input)==input)receipt.Disconnect();
                    await pending;
                    shared=lease.TeamStop?.WaitOne(0)!=true&&!lease.Stop.WaitOne(0)&&Prefs.Read().Revision==planRevision;
                }catch(Exception){shared=false;}
                Activity.Record(share,receipt.Decision,shared?"Completed":"Withheld");
                await receipt.End(shared?Prefs.T("Labels approved","تمت الموافقة"):Prefs.T("Labels withheld","تم حجب الأسماء"),shared);
                return new(true,"",completed:actions.Length,next:shared?receipt.Observed:null);
            }
            return new(true,actions.Length==1?message:$"{actions.Length} actions completed. Control invocation does not verify application results.");
        }catch(JsonException){return new(false,"Invalid request");}
         catch(Exception e){return new(false,e.Message);}

    }

    [STAThread] public static int Main(string[] args){
        CrashLog.Install(args);
        if(args.Length>0&&args[0].StartsWith("chrome-extension:",StringComparison.OrdinalIgnoreCase))return BrowserHost(args);
        if(args.Length==1&&args[0] is "--settings" or "--tray"){
            var settingsApp=new Application();
            CrashLog.Observe(settingsApp);
            return settingsApp.Run(new SetupWindow(args[0]=="--tray"));
        }
        bool worker=args.Length==1&&args[0]=="--worker";
        bool test=args.Length==1&&args[0]=="--test-pad";
        bool connected=args.Length==1&&args[0]=="--connected";
        Console.OutputEncoding=new UTF8Encoding(false);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        CrashLog.Observe(app);
        if(args.Length==1&&args[0]=="--app-hub")return RunHub(app);
        int code=1;
        app.Startup+=async (_,_)=>{
            try{
                Task<string?> read=!(args.Length==1&&args[0]=="--demo")&&Console.IsInputRedirected?Task.Run(Console.ReadLine):
                    Task.FromResult<string?>(JsonSerializer.Serialize(new Request("Codex","demo")));
                while(await read is string line){
                    // There is never a queue. EOF or a second command cancels an active request.
                    var next=worker||connected?Task.Run(Console.ReadLine):null;
                    var result=await Execute(line,test,worker,next);
                    // A well-behaved client can send the next request as soon as it
                    // sees the response. Snapshot early input before publishing.
                    bool closeAfterReply=!worker||next!.IsCompleted;
                    code=result.ok?0:1;
                    Console.WriteLine(worker?JsonSerializer.Serialize(result with{next=null}):result.message);
                    Console.Out.Flush();
                    if(closeAfterReply)break;
                    read=next!;
                }
            }finally{app.Shutdown();}
        };
        app.Run();
        return worker?0:code;
    }
}
