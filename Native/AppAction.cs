using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation;
using static Win;

// One request per dispatcher. Acquire and release on that same STA, including
// after an await. Abandoned named mutexes are reclaimed by the next worker.
sealed class ActionLease(int source) : IDisposable {
    public int Source=>source;
    public RoundState? Round;
    public int Done;
    public bool Offer;
    public MoveGrant? Grant;
    public EventWaitHandle? TeamStop;
    public EventWaitHandle Stop=null!,Pause=null!,Show=null!;
    public void OpenSignals(){
        Stop=Signals.Listen(Slot,"stop");Pause=Signals.Listen(Slot,"pause");Show=Signals.Listen(Slot,"show");
    }
    // Named mutexes are recursive on the shared dispatcher.
    static readonly HashSet<string> local=new();
    readonly List<string> keys=new();
    readonly Stack<Mutex> held=new();
    public int Slot {get;private set;}
    public nint Window {get;private set;}
    bool Take(string key){
        if(local.Contains(key))return false;
        var mutex=new Mutex(false,@"Local\DesktopCompanion."+key);
        try{
            if(!mutex.WaitOne(0)){mutex.Dispose();return false;}
        }catch(AbandonedMutexException){}
        local.Add(key);keys.Add(key);
        held.Push(mutex);
        return true;
    }
    public void Acquire(Request r){
        if(!r.AppOnly){
            if(!Take("Action.1")||!Take("Panel.1")||!Take("Panel.2"))
                throw new Exception("Busy. Another assistant is active.");
            return;
        }
        if(r.App.Equals("DesktopCompanion",StringComparison.OrdinalIgnoreCase)||r.App.Equals("Omvia",StringComparison.OrdinalIgnoreCase))
            throw new Exception("Omvia windows are excluded.");
        var matches=Find(r.App,r.Match,true);
        if(matches.Count!=1)throw new Exception("Expected one matching window, found "+matches.Count);
        Window=matches[0];
        if(!Take("Window."+Window))throw new Exception("Busy. This window is reserved.");
        Slot=Take("Panel.1")?1:Take("Panel.2")?2:throw new Exception("Busy. No app slot available.");
    }
    public void Dispose(){
        TeamStop?.Dispose();Stop?.Dispose();Pause?.Dispose();Show?.Dispose();
        foreach(var key in keys)local.Remove(key);
        while(held.TryPop(out var mutex)){
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }
}

sealed class AppTarget {
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(nint h);
    [DllImport("user32.dll")] static extern nint GetWindow(nint h,uint command);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern int GetClassName(nint handle,StringBuilder name,int size);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern nint SendMessageTimeout(nint handle,uint message,nint w,string text,uint flags,uint timeout,out nint result);
    [DllImport("user32.dll")] static extern nint GetParent(nint h);
    [DllImport("user32.dll")] static extern int GetDlgCtrlID(nint h);
    [DllImport("user32.dll")] static extern nint GetDlgItem(nint h,int id);
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW")]
    static extern nint Notify(nint handle,uint message,nint w,nint l,uint flags,uint timeout,out nint result);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int Style(nint h,int index);
    readonly Request request;
    readonly nint window;
    readonly uint pid,thread;
    readonly DateTime started;
    readonly ModernTarget? modern;
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint h,int command);
    public bool Web=>modern?.Web==true;
    public bool BrowserFill=>modern?.BrowserFill==true;
    public string Scope=>modern?.Scope??"Win32";
    readonly AutomationElement root=null!,control=null!;
    readonly string id="";
    readonly nint child,parent;
    readonly int command;
    public readonly string Caption;
    readonly Box initial;
    public bool VisibleMarker(out Pt point){
        point=default;
        if(IsIconic(window)||!IsWindowVisible(window)||Pid(window)!=pid)return false;
        if(modern!=null&&Bounds(window)!=initial)return false;
        if(modern==null&&GetAncestor(child,2)!=window)return false;
        var box=modern==null?Bounds(child):modern.MarkerBounds;
        if(box is not Box b||b.Right<=b.Left||b.Bottom<=b.Top)return false;
        point=new Pt(b.Left+(b.Right-b.Left)/2,b.Top+(b.Bottom-b.Top)/2);
        return GetAncestor(WindowFromPoint(point),2)==window;
    }
    public AppTarget(Request r,nint h){
        request=r;
        window=h;
        thread=GetWindowThreadProcessId(h,out pid);
        using var process=Process.GetProcessById((int)pid);
        started=process.StartTime;

        Caption=Title(h);
        if(Caption.Length>=511||!Caption.Contains(r.Match,StringComparison.OrdinalIgnoreCase)||
           !process.ProcessName.Equals(r.App,StringComparison.OrdinalIgnoreCase))
            throw new Exception("Window changed or caption too long.");
        Safety.Window(pid,Caption);
        CheckWindow();
        if(!IsIconic(h))try{initial=Bounds(h);}catch(Exception){/* Skip unavailable marker. */}
        modern=ModernTarget.TryBind(r,h);
        if(modern!=null)return;
        root=AutomationElement.FromHandle(h);
        control=Resolve();
        id=control.Current.AutomationId;
        child=control.Current.NativeWindowHandle;
        parent=GetParent(child);
        command=GetDlgCtrlID(child);
        Pattern(control);
    }
    void CheckWindow(){
        using var process=Process.GetProcessById((int)pid);
        if(process.StartTime!=started||GetWindowThreadProcessId(window,out var current)!=thread||
           current!=pid||GetAncestor(window,2)!=window||GetWindow(window,4)!=0||
           !IsWindowVisible(window)||!IsWindowEnabled(window)||Title(window)!=Caption)
            throw new Exception("Window state or identity changed.");
    }
    public void WatchWindow(){
        CheckWindow();
        if(IsIconic(window))ShowWindowAsync(window,9);
        SetForegroundWindow(window);
    }
    AutomationElement Resolve(){
        var type=request.Action=="fill"?ControlType.Edit:ControlType.Button;
        var matches=root.FindAll(TreeScope.Descendants,new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,type),
            new PropertyCondition(AutomationElement.NameProperty,request.Control)));
        if(matches.Count!=1)throw new Exception($"Expected one named {type.ProgrammaticName}, found {matches.Count}.");
        return matches[0];
    }
    object Pattern(AutomationElement element){
        var info=element.Current;
        if(info.Name!=request.Control||info.AutomationId!=id||info.IsPassword||!info.IsEnabled||(info.IsOffscreen&&!IsIconic(window))||
           info.HasKeyboardFocus||info.ControlType!=(request.Action=="fill"?ControlType.Edit:ControlType.Button))
            throw new Exception("Control changed, focused or unavailable.");
        var node=element;
        for(int depth=0;;depth++){
            if(node==null||depth>100||node.Current.ProcessId!=pid)throw new Exception("Outside approved window.");
            nint handle=node.Current.NativeWindowHandle;
            if(handle!=0&&GetAncestor(handle,2)!=window)throw new Exception("Different native window.");
            if(node.Equals(root))break;
            if(node.Current.ControlType==ControlType.Window)throw new Exception("Nested window unsupported.");
            node=TreeWalker.RawViewWalker.GetParent(node);
        }
        CheckChild();
        if(request.Action=="invoke"&&element.TryGetCurrentPattern(InvokePattern.Pattern,out var button))return button;
        // Some ValuePattern.SetValue implementations activate their window.
        // Read through UIA but write only to a native Edit HWND.
        if(request.Action=="fill"&&element.TryGetCurrentPattern(ValuePattern.Pattern,out var edit)&&
           edit is ValuePattern value&&!value.Current.IsReadOnly&&value.Current.Value=="")return value;
        throw new Exception("Requires an invokable button or empty writable Edit.");
    }
    void CheckChild(){
        var name=new StringBuilder(64);
        GetClassName(child,name,name.Capacity);
        if(child==0||name.ToString()!=(request.Action=="fill"?"Edit":"Button")||Pid(child)!=pid||GetAncestor(child,2)!=window||
           !IsWindowVisible(child)||!IsWindowEnabled(child)||!AutomationElement.FromHandle(child).Equals(control))
            throw new Exception("Only native Windows Button and Edit controls are supported.");
        int style=Style(child,-16);
        if(request.Action=="fill"&&(style&(0x20|0x800))!=0)throw new Exception("Password or read-only Edit.");
        if(request.Action=="invoke"&&((style&15)>1||command<=0||command>65535||parent==0||parent!=GetParent(child)||
           Pid(parent)!=pid||GetAncestor(parent,2)!=window||GetDlgCtrlID(child)!=command||GetDlgItem(parent,command)!=child))
            throw new Exception("Button lacks a stable native command ID.");
    }
    public bool MatchesEdit(AutomationElement selected)=>modern!=null?
        modern.SameRuntime(selected.GetRuntimeId()):Automation.Compare(control,selected);
    public string Apply(Action commit){
        Safety.Window(pid,Caption);
        CheckWindow();
        var matches=Find(request.App,request.Match,true);
        if(matches.Count!=1||matches[0]!=window)throw new Exception("Approved window changed.");
        if(modern!=null)return modern.Apply(commit,CheckWindow);
        if(!root.Equals(AutomationElement.FromHandle(window))||!control.Equals(Resolve()))
            throw new Exception("Approved target changed or became ambiguous.");
        var pattern=Pattern(control);
        CheckWindow();
        if(pattern is InvokePattern){
            // UIA Invoke and BM_CLICK can activate the app. Notify only the
            // approved native button's parent (WM_COMMAND / BN_CLICKED).
            CheckWindow();
            CheckChild();
            if(control.Current.Name!=request.Control||control.Current.HasKeyboardFocus)throw new Exception("Button changed");
            commit();
            if(Notify(parent,0x111,command,child,0x22,800,out _)==0)
                throw new Exception("Button unavailable");
            return "Button invoked. Check the app for its result.";
        }
        var value=(ValuePattern)pattern;
        CheckWindow();
        CheckChild();
        if(control.Current.Name!=request.Control||value.Current.Value!=""||value.Current.IsReadOnly||control.Current.IsPassword||control.Current.HasKeyboardFocus)
            throw new Exception("Edit changed");
        if(Notify(child,0xE,0,0,0x22,300,out var length)==0||length!=0)
            throw new Exception("Edit is no longer empty.");
        commit();
        if(SendMessageTimeout(child,0x000C,0,request.Text,0x22,800,out var result)==0||result==0)
            throw new Exception("Edit unavailable");
        if(value.Current.Value!=request.Text)throw new Exception("Text could not be verified.");
        return "App field filled and verified.";
    }
}

partial class Session {
    async Task<string> RunApp(){
        var token=cancel.Token;
        var targetApp=await Task.Run(()=>{
            lease.Round?.Check(lease.Window);
            return new AppTarget(req,lease.Window);
        },token)
            .WaitAsync(TimeSpan.FromSeconds(12),token);
        token.ThrowIfCancellationRequested();
        status.Text=req.Action=="fill"?Prefs.T("Fill field?","تعبئة الحقل؟"):Prefs.T("Invoke button?","تفعيل الزر؟");
        detail.Text=(req.Action=="fill"?$"{req.Control}  \u2190  \u201c{req.Text}\u201d":req.Control)+
            $"\n{targetApp.Scope}  \u00b7  {Safety.Caption(targetApp.Caption)}";
        if(targetApp.BrowserFill){
            status.Text=Prefs.T("Browser fill?","تعبئة في المتصفح؟");
            detail.Text=Prefs.T("Page data may lag. Only allow safe replacements.\n","قد تتأخر بيانات الصفحة. اسمح فقط باستبدال آمن.\n")+detail.Text;
        }
        title=targetApp.Caption;
        Assess(title,req.Control,targetApp.Web);
        timer.Start();
        panel.Attach(targetApp.WatchWindow,()=>Cancel("Panel closed"));

        await Approval();
        timer.Start();Guard();
        panel.Running(false);
        status.Text=Prefs.T("Checking","جارٍ الفحص");
        panel.Advance(firstStep+1);
        // Allow time to pause or amend before dispatch.
        // Decorative only. Never move the pointer, restore a window or route input.
        var clock=Stopwatch.StartNew();
        var display=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
        display.Tick+=(_,_)=>{
            try{
                if(paused||token.IsCancellationRequested||!targetApp.VisibleMarker(out var end)){
                    if(halo.IsVisible)halo.Hide();
                    return;
                }
                double t=Prefs.Animate?Math.Min(1,clock.Elapsed.TotalMilliseconds/680):1;
                double distance=1-t*t*(3-2*t);
                var point=new Pt(end.X-(int)(122*distance),end.Y+(int)(44*distance+14*Math.Sin(t*Math.PI)));
                if(GetAncestor(WindowFromPoint(point),2)!=lease.Window)point=end;
                halo.SetPair(panel.Paired);
                halo.Paint(point);
                if(t>=1)display.Interval=TimeSpan.FromMilliseconds(64);
            }catch(Exception){display.Stop();halo.Hide();}
        };
        display.Start();
        try{await Task.Delay(1400+policy.ExtraDelay(),token);}
        finally{display.Stop();halo.Hide();}
        while(true){
            if(paused){
                await play!.Task.WaitAsync(token);
                continue;
            }
            try{
                // UIA runs off the panel thread. Serialize the last cancellation
                // check with Pause, Stop and disconnect before dispatch.
                var dispatch=Task.Run(()=>{
                    lease.Round?.Check(lease.Window);
                    return targetApp.Apply(()=>panel.Dispatcher.Invoke(()=>{
                    if(lease.Round!=null&&Environment.TickCount64>=lease.Round.Deadline)throw new Exception(RoundState.Stale);
                    if(finished)throw new OperationCanceledException();
                    token.ThrowIfCancellationRequested();
                    if(paused)throw new Paused();
                    Guard();
                    if(paused)throw new Paused();
                    armed=canGuide=false;
                    panel.Committing();
                }));},token);
                // An unresponsive provider must not hold a cancelled panel.
                // A late validation cannot commit after the dispatcher exits Run.
                var timeout=Task.Delay(TimeSpan.FromSeconds(12),token);
                if(await Task.WhenAny(dispatch,timeout)!=dispatch&&canGuide){
                    token.ThrowIfCancellationRequested();
                    throw new TimeoutException("App validation timed out.");
                }
                return await dispatch;
            }catch(Paused){continue;}
            catch(ModernTarget.Unverified){throw;}
            catch(Exception) when(!canGuide){
                throw new Exception("Unable to confirm dispatch. Check the app for partial changes before retrying.");
            }
        }
    }
}
