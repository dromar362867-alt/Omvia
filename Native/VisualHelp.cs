using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;
using static Win;

partial class Session {
    public string? SharedImage {get;private set;}
    void VerifyVisual(bool point){
        using var process=Process.GetProcessById((int)pid);
        if(!IsWindowVisible(target)||IsIconic(target)||Pid(target)!=pid||Title(target)!=title||
           Bounds(target)!=bounds||process.StartTime.ToFileTimeUtc()!=start||
           !process.ProcessName.Equals(req.App,StringComparison.OrdinalIgnoreCase)||
           !title.Contains(req.Match,StringComparison.OrdinalIgnoreCase))
            throw new Exception("Window moved or changed. Nothing further will run.");
        Safety.Window(pid,title);
        if(point&&(dest.X<bounds.Left||dest.Y<bounds.Top||dest.X>=bounds.Right||dest.Y>=bounds.Bottom||
           GetAncestor(WindowFromPoint(dest),2)!=target))
            throw new Exception("Point is outside the visible window.");
    }

    // Point selection only resolves an edit. All writing goes through the existing
    // named-control validator, including its identity and readback checks.
    AutomationElement EditAtPoint(){
        var e=AutomationElement.FromPoint(new System.Windows.Point(dest.X,dest.Y));
        var info=e.Current;
        if(info.ProcessId!=pid||info.ControlType!=ControlType.Edit||info.IsPassword||
           !info.IsEnabled||info.IsOffscreen||!info.BoundingRectangle.Contains(dest.X,dest.Y)||
           string.IsNullOrWhiteSpace(info.Name)||info.Name.Length>120||info.Name.Any(char.IsControl))
            throw new Exception("No supported named edit here. Leave this field for the person to handle.");
        return e;
    }
    async Task<string> VisualHelp(){
        var token=cancel.Token;
        var windows=Find(req.App,req.Match);
        if(windows.Count!=1)throw new Exception("Expected one visible matching window, found "+windows.Count);
        target=windows[0];pid=Pid(target);bounds=Bounds(target);title=Title(target);
        using var process=Process.GetProcessById((int)pid);
        start=process.StartTime.ToFileTimeUtc();
        bool view=req.Action=="view",draft=req.Action=="draft";
        if(view&&policy.TextOnly&&req.Agent is ("Codex" or "Claude"))throw new Exception("Images disabled in Omvia settings.");
        dest=new Pt(checked(bounds.Left+req.X),checked(bounds.Top+req.Y));
        VerifyVisual(false);
        string name="";
        if(req.Action=="locate"){
            (name,dest)=await Task.Run(()=>{
                var window=LocalTarget.Read(target);
                var names=window.Fields().Where(s=>s.Contains(req.Control,StringComparison.OrdinalIgnoreCase)).ToList();
                if(names.Count!=1)throw new Exception("No unique supported field. Leave this step to the user.");
                var point=window.Point(names[0]);
                return (names[0],new Pt(bounds.Left+point.X,bounds.Top+point.Y));
            },token).WaitAsync(TimeSpan.FromSeconds(8),token);
        }
        VerifyVisual(!view);
        AppTarget? editor=null;
        AutomationElement? chosen=null;
        if(draft){
            (chosen,name,editor)=await Task.Run(()=>{
                var field=EditAtPoint();
                string label=field.Current.Name;
                var fill=req with{Action="fill",Control=label};
                Safety.Preflight(fill);
                var app=new AppTarget(fill,target);
                Safety.Warning(fill,title,label,app.Web);
                if(!app.MatchesEdit(field))throw new Exception("Point and field differ.");
                return (field,label,app);
            },token).WaitAsync(TimeSpan.FromSeconds(8),token);
            VerifyVisual(true);
        }
        status.Text=view?Prefs.T("Preview one window?","معاينة نافذة؟"):draft?
            Prefs.T("Fill this draft?","تعبئة المسودة؟"):Prefs.T("Show a marker?","عرض مؤشر؟");
        detail.Text=req.App+"  ·  "+Safety.Caption(title)+(view?"":$"\n({dest.X-bounds.Left}, {dest.Y-bounds.Top})")+
            (req.Action=="locate"?"  ·  "+name:"")+(draft?$"  ·  {editor!.Scope}\n{name}  ←  “{req.Text}”":"");
        Assess(title,name,editor?.Web==true);
        panel.Show();panel.BindKeys();panel.UpdateLayout();timer.Start();
        if(!view)panel.KeepClearOf(dest);
        await Approval();
        Guard();VerifyVisual(!view);
        if(req.Action=="locate"){
            var label=await Task.Run(()=>EditAtPoint().Current.Name,token).WaitAsync(TimeSpan.FromSeconds(4),token);
            Guard();VerifyVisual(true);
            if(label!=name)throw new Exception("The field changed.");
        }
        panel.Running(false);panel.Advance(1);
        if(view){
            panel.UnbindKeys();panel.Hide();
            var frame=await Task.Run(()=>FrameReview.Capture(target,bounds),token)
                .WaitAsync(TimeSpan.FromSeconds(4),token);
            Guard();VerifyVisual(false);
            var review=new FrameReview(frame,req.Agent);
            try{
                review.Show();
                var crop=await review.Choice.Task.WaitAsync(token);
                if(crop==null){Decision="Denied";Cancel("Image not shared");token.ThrowIfCancellationRequested();}
                Guard();VerifyVisual(false);
                var result=FrameReview.Encode(frame,crop!.Value);
                Guard();VerifyVisual(false);
                SharedImage=result.data;
                return result.description;
            }finally{review.Close();}
        }
        status.Text=draft?Prefs.T("Checking field","التحقق من الحقل"):Prefs.T("Look for the marker · 8 s","ابحث عن المؤشر · ٨ ثوان");
        halo.Paint(dest);
        if(!draft){
            var clock=Stopwatch.StartNew();
            while(clock.ElapsedMilliseconds<8000){
                await Task.Delay(75,token);
                Guard();VerifyVisual(true);
                halo.Paint(dest,(clock.ElapsedMilliseconds%1100)/1100d);
            }
            return "Highlighted the point. No mouse or keyboard input.";
        }
        await Task.Delay(1400,token);
        halo.Hide();
        Guard();VerifyVisual(true);
        var dispatch=Task.Run(()=>{
            if(!Automation.Compare(chosen!,EditAtPoint()))throw new Exception("Field changed.");
            return editor!.Apply(()=>panel.Dispatcher.Invoke(()=>{
                if(finished)throw new OperationCanceledException();
                Guard();VerifyVisual(true);
                canGuide=armed=false;panel.Committing();
            }));
        },token);
        if(await Task.WhenAny(dispatch,Task.Delay(12000,token))!=dispatch&&canGuide)
            throw new Exception("Field validation interrupted.");
        return await dispatch;
    }
}
