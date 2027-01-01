using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static Win;

partial class Session {
    public string Decision {get;private set;}="None";
    public bool Cancelled=>cancel.IsCancellationRequested;
    readonly Prefs policy=Prefs.Current;
    MoveGrant? reused;
    long start;
    void SignalsCheck(){
        if(lease.TeamStop?.WaitOne(0)==true||lease.Stop.WaitOne(0)||Down(27)||(Down(17)&&Down(18)&&Down(policy.Key[0]))){
            lease.TeamStop?.Set();
            Cancel("Emergency stop");
        }
        if(lease.Pause.WaitOne(0)){
            if(!accepted.Task.IsCompleted||reused!=null)Cancel("Paused before dispatch");
            else Pause();
        }
    }
    readonly ActionLease lease;
    readonly Request req;
    readonly GlassPanel panel;
    TextBlock status=>panel.Status;
    TextBlock detail=>panel.Detail;
    readonly Halo halo;
    readonly Aurora aurora;
    sealed class Paused : Exception {}
    bool paused;
    TaskCompletionSource<bool>? play;
    Pt? lastPointer;
    readonly CancellationTokenSource cancel=new();
    readonly TaskCompletionSource<bool> accepted=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(18)};
    Window? demo;
    TextBox? field;
    nint target;
    Box bounds;
    uint pid;
    string title="";
    Pt dest,expected;
    bool armed,clicked,finished;
    string reason="Stopped";
    readonly bool test;
    public string? Guidance {get;private set;}
    public int Step=>panel.StepNumber;
    readonly int firstStep;
    int inputVersion;
    bool canGuide=true;
    public Session(Request r,bool selfTest,bool linked,string[] labels,int offset,ActionLease lease){
        this.lease=lease;
        firstStep=offset;
        req=r;test=selfTest;
        if(req.Agent is not ("Codex" or "Claude" or "Local 1" or "Local 2") && !(req.Agent=="Pasted" && req.AppOnly))throw new Exception("Unknown assistant");
        halo=new Halo(req.Agent);
        aurora=new Aurora(req.Agent);
        panel=new GlassPanel(req.Agent);
        if(req.AppOnly)panel.AppMode(lease.Source,req.App,req.Lane,req.Budget,lease.Done);
        panel.Plan(labels,offset,linked);
        panel.Command+=Command;
        panel.Submit+=message=>{
            if(!canGuide||!linked||cancel.IsCancellationRequested||finished)return;
            Guidance=message;Cancel("Revised instructions");
        };
        panel.Closing+=(_,e)=>{if(!finished){e.Cancel=true;Cancel("Panel closed");}};
        panel.Deny.Click+=(_,_)=>{Decision="Denied";Cancel("Denied");};
        panel.Stop.Click+=(_,_)=>Cancel("Stop pressed");
        panel.Allow.Click+=(_,_)=>Arm();
        panel.Pause.Click+=(_,_)=>Pause();
        panel.Resume.Click+=(_,_)=>ContinueAction();
        timer.Tick+=(_,_)=>{
            SignalsCheck();
            if(lease.Show.WaitOne(0))panel.Reveal();
            panel.Elapsed();
            if(expires>0&&Environment.TickCount64>=expires)Cancel("Permission expired");
        };
    }
    bool TryPointer(out Pt point){
        if(GetCursorPos(out point))return true;
        Cancel("Pointer unavailable");
        return false;
    }
    void ContinueAction(){
        if(panel.Editing||play==null||!paused||cancel.IsCancellationRequested)return;
        if(!req.AppOnly&&!TryPointer(out expected))return;
        paused=false;armed=true;
        play.TrySetResult(true);
        if(req.AppOnly){
            play=null;
            panel.Running(false);
            status.Text=Prefs.T("Checking","جارٍ الفحص");
        }
    }
    void Command(string command){
        if(finished||cancel.IsCancellationRequested)return;
        switch(command){
            case "stop":Cancel("Stop pressed");break;
            case "pause":Pause();break;
            case "list":panel.ToggleList();break;
            case "edit":
                if(!canGuide)return;
                Pause();
                panel.OpenEditor();
                break;
            case "resume":
                if(paused&&!panel.Editing&&play!=null) _=ResumeOnRelease(play);
                break;
        }
    }
    async Task ResumeOnRelease(TaskCompletionSource<bool> pending){
        for(int i=0;i<160;i++){
            if(cancel.IsCancellationRequested||finished||pending!=play||panel.Editing)return;
            if(!Held()&&!Down('R')){
                // Ignore the shortcut's own key releases, but never a later takeover.
                int version=inputVersion;
                if(!TryPointer(out var pointer))return;
                await Task.Delay(65);
                if(!finished&&!cancel.IsCancellationRequested&&pending==play&&version==inputVersion&&
                   TryPointer(out var current)&&pointer==current&&!Held()&&!Down('R'))ContinueAction();
                return;
            }
            await Task.Delay(16);
        }
    }
    void Cancel(string message){
        if(finished||cancel.IsCancellationRequested)return;
        reason=message+" during "+status.Text;cancel.Cancel();
    }
    void Pause(){
        inputVersion++;
        if(armed&&req.Action is ("open" or "watch" or "locate" or "view" or "guide" or "draft" or "compare" or "ocr" or "scroll" or "drag")){Cancel("Visual request paused and stopped");return;}
        if(!armed||finished||cancel.IsCancellationRequested)return;
        armed=false;
        paused=true;
        if(req.AppOnly){
            play=new(TaskCreationOptions.RunContinuationsAsynchronously);
            panel.Running(true);
        }
    }
    void TrackPointer(object? sender,EventArgs args){
        if(!paused||cancel.IsCancellationRequested)return;
        try{
            var p=Position();
            if(lastPointer!=p){halo.Paint(p);lastPointer=p;}
        }catch(Exception){Cancel("Pointer unavailable");}
    }
    void UpdateControls(bool waiting){
        panel.Running(waiting);
        aurora.Dim(waiting);
        halo.SetPaused(waiting);
    }
    async Task WaitForPlay(){
        play=new(TaskCreationOptions.RunContinuationsAsynchronously);
        UpdateControls(true);
        lastPointer=null;
        TrackPointer(null,EventArgs.Empty);
        CompositionTarget.Rendering+=TrackPointer;
        try{await play.Task.WaitAsync(cancel.Token);}
        finally{
            CompositionTarget.Rendering-=TrackPointer;
            play=null;
        }
        UpdateControls(false);
    }
    void Check(bool focus=true){
        SignalsCheck();
        if(reused!=null&&Environment.TickCount64>=reused.Deadline)Cancel("Grant expired");
        cancel.Token.ThrowIfCancellationRequested();
        if(Environment.TickCount64>=expires)throw new Exception("Permission expired.");
        if(armed&&(Held()||Position()!=expected))Pause();
        if(paused)throw new Paused();
        if(Pid(target)!=pid||IsIconic(target)||!IsWindowVisible(target)||Bounds(target)!=bounds||(!clicked&&Title(target)!=title))
            throw new Exception("Target changed");
        if(focus&&GetForegroundWindow()!=target){
            Pause();
            throw new Paused();
        }
        if(focus&&GetAncestor(WindowFromPoint(dest),2)!=target)throw new Exception("Target is covered");

    }
    async Task Delay(int ms){await Task.Delay(ms,cancel.Token);Check();}
    async Task Follow(Motion path){
        // Advance once per composition frame and account for dropped frames
        // using elapsed time. Do not sleep for a second timer after vsync.
        var done=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clock=Stopwatch.StartNew();
        TimeSpan? last=null;
        void Frame(object? sender,EventArgs e){
            if(done.Task.IsCompleted)return;
            try{
                var now=((RenderingEventArgs)e).RenderingTime;
                if(last==now)return;
                last=now;
                Check();
                double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/path.Duration);
                var p=path.At(t);
                if(reused!=null){Guard();if(paused)throw new Paused();}
                if(p!=expected&&!SetCursorPos(p.X,p.Y))throw new Exception("Pointer movement refused");
                expected=p;
                halo.Paint(p);
                if(t>=1)done.TrySetResult();
            }catch(Exception error){done.TrySetException(error);}
        }
        halo.Paint(expected);
        CompositionTarget.Rendering+=Frame;
        try{await done.Task.WaitAsync(TimeSpan.FromSeconds(3),cancel.Token);}
        finally{CompositionTarget.Rendering-=Frame;}
    }
    void OpenDemo(){
        demo=new Window{Title="Omvia  •  Test pad",Width=680,Height=310,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            ResizeMode=ResizeMode.NoResize};
        Brand.Dress(demo,false);
        var content=new StackPanel{Margin=new Thickness(26)};
        content.Children.Add(Ui.Text(Prefs.T("Test pad","لوحة تجريبية"),24,Ui.Dark));
        content.Children.Add(Ui.Text(Prefs.T("Temporary text only     /     Move to pause   /   Esc to stop","نص مؤقت فقط     /     حرّك المؤشر للتوقف مؤقتًا     /     Esc للإيقاف"),15,new SolidColorBrush(Color.FromRgb(74,80,60))));
        field=new TextBox{Margin=new Thickness(0,20,0,0),Height=137,Padding=new Thickness(14),FontSize=22,FontFamily=new FontFamily("Consolas"),IsUndoEnabled=false};
        field.PreviewMouseLeftButtonDown+=(_,_)=>{if(armed)clicked=true;};
        content.Children.Add(field);demo.Content=content;demo.Show();demo.UpdateLayout();
        target=Handle(demo);
        var p=field.PointToScreen(new Point(req.Agent=="Codex"?95:field.ActualWidth-95,60));
        dest=new Pt((int)p.X,(int)p.Y);
        demo.Closed+=(_,_)=>Cancel("Test pad closed");
    }
    public void Disconnect()=>Cancel("Assistant disconnected");
    long reviewed,expires;
    string warning="",approvedControl="";
    bool web;
    void Assess(string caption,string control,bool browser=false){
        web=browser;approvedControl=control;
        warning=Safety.Warning(req,caption,control,web);
        panel.Warn(warning==""&&policy.Profile==0&&!test?Prefs.T("Strict · Check the full request before allowing.","صارم · راجع الطلب بالكامل قبل السماح."):warning);
    }
    void Guard(){
        SignalsCheck();
        if(Prefs.Read().Revision!=policy.Revision)throw new Exception("Preferences changed. Request again.");
        cancel.Token.ThrowIfCancellationRequested();
        if(expires==0||Environment.TickCount64>=expires)
            throw new Exception("Permission expired. Check the target before making a new request.");
        if(warning!=Safety.Warning(req,title,approvedControl,web))
            throw new Exception("Risk changed. Stopped.");
    }
    void Arm(){
        if(accepted.Task.IsCompleted||panel.Editing||cancel.IsCancellationRequested||(!req.AppOnly&&!TryPointer(out expected)))return;
        if(warning!=""||policy.Profile==0&&!test){
            long now=Environment.TickCount64;
            if(reviewed==0||now-reviewed>15000){
                reviewed=now;
                status.Text=Prefs.T("Check warning","راجع التحذير");
                panel.ApprovalLabel("Allow once");
                return;
            }
            if(now-reviewed<1000)return;
        }
        Decision=reused!=null?"Repeat":test?"Fixture":reviewed!=0?"Reviewed":"Allowed";
        if(panel.Repeat.IsChecked==true&&lease.Offer&&policy.Profile==2&&req.Action=="move"&&warning==""&&reused==null)
            lease.Grant=new(req,target,pid,start,bounds,title,policy.Revision,Environment.TickCount64+20000);
        panel.Repeat.Visibility=Visibility.Collapsed;
        expires=reused?.Deadline??Environment.TickCount64+(reviewed!=0?30000:60000);
        armed=true;
        accepted.TrySetResult(true);
    }
    async Task Approval(){
        var approvalClock=Stopwatch.StartNew();
        while(!accepted.Task.IsCompleted){
            if(reviewed!=0&&Environment.TickCount64-reviewed>15000){
                reviewed=0;panel.ApprovalLabel("Review");
            }
            if(approvalClock.Elapsed.TotalSeconds>75)throw new TimeoutException("Approval expired");
            await Task.WhenAny(accepted.Task,Task.Delay(50,cancel.Token));
            cancel.Token.ThrowIfCancellationRequested();
        }
        cancel.Token.ThrowIfCancellationRequested();
    }
    public async Task<string> Run(){
        NotepadEditor? note=null;
        ApprovedButton? button=null;

        try{
            if(req.Action=="open")return await OpenApp();
            if(req.Action=="watch")return await WatchControls();
            if(req.Action is "locate" or "view" or "guide" or "draft" or "compare" or "ocr" or "scroll" or "drag")return await VisualHelp();
            if(req.AppOnly)return await RunApp();
            string text="";
            switch(req.Action){
                case "demo":
                    OpenDemo();text="Hello from "+req.Agent+"!";
                    break;
                case "note":
                case "move":
                case "click":
                    if(test)throw new Exception("Self-test is restricted to the test pad");
                    var list=Find(req.Action=="note"?"notepad":req.App,req.Match);
                    if(list.Count!=1)throw new Exception("Expected one visible matching window, found "+list.Count);
                    target=list[0];
                    var box=Bounds(target);
                    if(req.Action=="note"){
                        text=req.Text;
                        note=new NotepadEditor(target);
                        dest=note.Point;
                    }else{
                        dest=new Pt(checked(box.Left+req.X),checked(box.Top+req.Y));
                        if(req.X<0||req.Y<0||dest.X>=box.Right||dest.Y>=box.Bottom)throw new Exception("Point outside target");
                    }
                    break;
                default:throw new Exception("Unknown action");
            }
            pid=Pid(target);bounds=Bounds(target);title=Title(target);
            status.Text=req.Action switch{"move"=>Prefs.T("Move pointer?","تحريك المؤشر؟"),"click"=>Prefs.T("Click this control?","نقر هذا العنصر؟"),"note"=>Prefs.T("Type in Notepad?","كتابة في المفكرة؟"),_=>Prefs.T("Type in test pad?","كتابة تجريبية؟")};
            detail.Text=demo!=null?$"“{text}”":note!=null?$"{Safety.Caption(title)}\n“{text}”":
                $"{req.App}  ·  {Safety.Caption(title)}\nWindow coordinates  {req.X}, {req.Y} px";
            if(demo==null && req.Action!="note"){
                if(GetAncestor(WindowFromPoint(dest),2)!=target)
                    throw new Exception("Reveal the requested point in the target window first");
                if(req.Action=="click"){
                    button=new ApprovedButton(dest,target);
                    detail.Text+="\nControl  ·  "+button.Name;
                }
            }
            if(demo==null)Safety.Window(pid,title);
            Assess(title,button?.Name??"");
            panel.Show();panel.BindKeys();panel.UpdateLayout();timer.Start();
            panel.KeepClearOf(dest);
            Watch(panel,Pause);
            if(GetAncestor(WindowFromPoint(dest),2)==target)halo.Paint(dest);
            if(req.Action=="move"&&policy.Profile==2&&warning==""){
                using var process=Process.GetProcessById((int)pid);
                start=process.StartTime.ToFileTimeUtc();
                var grant=lease.Grant;
                lease.Grant=null;
                if(grant?.Matches(req,target,pid,start,bounds,title,policy)==true){
                    reused=grant;
                    Arm();
                    panel.Running(false);
                    status.Text=Prefs.T("Repeating move · Stop to revoke","تكرار الحركة · أوقف للإلغاء");
                    await Task.Delay(1400,cancel.Token);
                }else if(lease.Offer)panel.Repeat.Visibility=Visibility.Visible;
            }
            if(test)Arm();
            await Approval();
            if(policy.ExtraDelay()>0)await Task.Delay(policy.ExtraDelay(),cancel.Token);
            Guard();
            halo.Hide();
            aurora.Show(dest,target);
            UpdateControls(false);
            int sent=0;
            bool clickSent=false;
            while(true){
                try{
                    Check(false);
                    status.Text=Prefs.T("Getting ready","جارٍ التحضير");
                    if(demo!=null)demo.Activate();else SetForegroundWindow(target);
                    for(int n=0;n<18&&GetForegroundWindow()!=target;n++){
                        Check(false);
                        await Task.Delay(10,cancel.Token);
                    }
                    await Dispatcher.Yield(DispatcherPriority.Background);
                    Check();
                    if(clickSent)VerifyProgress(note,text[..sent]);
                    panel.Advance(firstStep+1);
                    status.Text=Prefs.T("Moving to target","تحريك المؤشر");
                    using var frames=new FrameTimer();
                    await Follow(new Motion(expected,dest));
                    await Delay(135);
                    if(req.Action=="move"){Guard();return "Pointer arrived. No click.";}
                    if(!clickSent){
                        status.Text=Prefs.T("Clicking","جارٍ النقر");
                        if(button!=null){
                            panel.Advance(firstStep+2);
                            button.Activate(dest,()=>{
                                Safety.Window(pid,title);
                                Guard();Check();
                            });
                            canGuide=false;armed=false;
                            halo.Paint(dest,0.3);
                            await Task.Delay(140,cancel.Token);
                            cancel.Token.ThrowIfCancellationRequested();
                            return "Control invoked. Check its visible result.";
                        }
                        if(note!=null){
                            note.Click(()=>{Safety.Window(pid,title);Guard();Check();});
                            clicked=true;
                        }else{
                            Check();
                            Click();
                        }
                        // Mark delivery before yielding. A resume must never issue a second click.
                        clickSent=true;
                        var clock=Stopwatch.StartNew();
                        while(clock.ElapsedMilliseconds<220){
                            halo.Paint(dest,clock.ElapsedMilliseconds/220.0);
                            await Delay(12);
                        }
                        halo.Paint(dest);
                    }
                    if(!clicked)throw new Exception("Click was not received");
                    VerifyProgress(note,text[..sent]);
                    panel.Advance(firstStep+2);
                    status.Text=demo==null?Prefs.T("Typing in Notepad","كتابة في المفكرة"):Prefs.T("Typing greeting","كتابة التحية");
                    Guard();
                    while(sent<text.Length){
                        Check();
                        if(note!=null)note.Type(text[sent]);
                        else{
                            if(!field!.IsKeyboardFocused)throw new Exception("Editor lost focus");
                            Type(text[sent]);
                        }
                        sent++;
                        await Delay(32);
                    }
                    panel.Advance(firstStep+3);
                    status.Text=Prefs.T("Verifying text","التحقق من النص");
                    await Delay(55);
                    VerifyProgress(note,text);
                    return demo!=null?req.Agent+" verified real mouse click and text readback in the test pad."
                        :"Notepad click and text readback verified.";
                }catch(Paused){
                    await WaitForPlay();
                }
            }
        }catch(OperationCanceledException){
            throw new Exception(canGuide?reason:reason+". The control was already invoked.");
        }
        finally{
            armed=false;paused=false;timer.Stop();finished=true;
            if(!req.AppOnly&&panel.IsLoaded){panel.UnbindKeys();Unwatch();}
            halo.Close();aurora.Dispose();
        }
    }
    void VerifyProgress(NotepadEditor? note,string prefix){
        bool unchanged=note!=null?note.Matches(prefix):
            field!.IsKeyboardFocused&&field.Text==prefix&&field.SelectionLength==0&&field.CaretIndex==prefix.Length;
        if(!unchanged)throw new Exception("Text, caret or selection changed. Check the document before continuing.");
    }
    public async Task End(string msg,bool ok){
        panel.EndPlan(ok?"Done":cancel.IsCancellationRequested?"Stopped":"Failed");
        panel.Finish(msg,ok);
        if(Guidance!=null){status.Text="Returning instructions to "+req.Agent;detail.Text="Action stopped. Any new action needs approval.";}
        if(panel.IsVisible||panel.Attached)await Task.Delay(ok?350:850);
        panel.Detach();
        demo?.Close();panel.Close();
    }
}
