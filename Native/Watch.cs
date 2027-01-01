using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;
using static Win;

// Labels[i] and Ids[i] describe the same control. Ids stay local.
record Observation(LocalTarget Window,string[] Labels,string[] Ids) {
    // Generated record equality compares arrays by reference, so compare contents here.
    public bool Same(Observation other)=>Window.Equals(other.Window)
        &&Labels.SequenceEqual(other.Labels)&&Ids.SequenceEqual(other.Ids);
}

// Export only a small vocabulary of control names. Never read field contents,
// document text or selected items for the connected assistant.
static class ControlMap {
    static readonly HashSet<string> fields=new(StringComparer.OrdinalIgnoreCase){
        "title","subject","draft","notes","message","type a message","type a message here","search",
        "search or start new chat","find","filter","description","comment","query","text",
        "عنوان","العنوان","الموضوع","مسودة","ملاحظات","رسالة","اكتب رسالة","بحث","ابحث"};
    internal static string[] Read(LocalTarget window)=>Scan(window).Select(x=>x.Label).ToArray();
    internal static Observation Capture(LocalTarget window){
        var found=Scan(window);
        var ids=found.Select(x=>{
            var id=x.Element.GetRuntimeId();
            if(id==null||id.Length==0)throw new InvalidOperationException("Control identity unavailable. Nothing shared.");
            return string.Join(".",id);
        }).ToArray();
        window.Check();
        return new Observation(window,found.Select(x=>x.Label).ToArray(),ids);
    }
    static (string Label,AutomationElement Element)[] Scan(LocalTarget window){
        window.Check();
        var root=AutomationElement.FromHandle(window.Handle);
        var matches=root.FindAll(TreeScope.Descendants,new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
        var result=new List<(string Label,AutomationElement Element)>();
        foreach(AutomationElement element in matches){
            var info=element.Current;
            if(info.IsPassword||info.IsOffscreen||!info.IsEnabled||info.ProcessId!=window.ProcessId)continue;
            var label=info.Name;
            if(string.IsNullOrWhiteSpace(label)||label.Length>40||label.Trim()!=label)continue;
            bool edit=info.ControlType==ControlType.Edit;
            if(edit&&!fields.Contains(label))continue;
            try{
                var item=new Request("Local 1",edit?"fill":"invoke",window.App,window.Caption,
                    Text:edit?"Sample":"",Control:label);
                Safety.Warning(item,window.Caption,label,false);
            }catch(InvalidOperationException){continue;}
            result.Add(((edit?"Field · ":"Button · ")+label,element));
        }
        window.Check();
        return result.GroupBy(x=>x.Label,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()==1)
            .Select(g=>g.First()).OrderBy(x=>x.Label,StringComparer.Ordinal).Take(12).ToArray();
    }
}
partial class Session {
    public Observation? Observed {get;private set;}
    async Task<string> WatchControls(){
        if(req.ShareWindow!=null)return await ShareRound(req.ShareWindow);
        var found=Find(req.App,req.Match);
        if(found.Count!=1)throw new Exception("Expected one visible matching window, found "+found.Count);
        return await ShareLabels(LocalTarget.Read(found[0]));
    }
    // The caller already holds the app lease and supplies the pinned window; never search again here.
    public async Task<string> ShareRound(LocalTarget window)=>await ShareLabels(window);
    async Task<string> ShareLabels(LocalTarget window){
        Observed=null;
        var token=cancel.Token;
        async Task<Observation> Look()=>await Task.Run(()=>req.Continuation?ControlMap.Capture(window)
            :new Observation(window,ControlMap.Read(window),Array.Empty<string>()),token)
            .WaitAsync(TimeSpan.FromSeconds(8),token);
        title=window.Caption;
        var before=await Look();
        var labels=before.Labels;
        if(labels.Length==0)throw new Exception("No supported unique labels. No image shared.");
        status.Text=Prefs.T("Share control labels?","مشاركة أسماء العناصر؟");
        detail.Text=req.App+"  ·  "+Safety.Caption(title)+"\n"+string.Join("\n",labels);
        if(req.Delegate){
            status.Text=Prefs.T("Share labels and delegate?","مشاركة الأسماء والتفويض؟");
            detail.Text=Prefs.T("Allow agent 2 to receive the verified field count and start its review.\n",
                "السماح للمساعد الثاني باستلام عدد الحقول المتحقق منها وبدء المراجعة.\n")+detail.Text;
        }
        if(req.Received>0)detail.Text=Prefs.T($"Agent 1 verified {req.Received} fields. Review task 2.\n",
            $"تحقق المساعد الأول من {req.Received} من الحقول. راجع المهمة الثانية.\n")+detail.Text;
        Assess(title,"");
        if(req.ShareWindow!=null)
            panel.Attach(()=>{window.Check();SetForegroundWindow(window.Handle);},()=>Cancel("Panel closed"));
        else {panel.Show();panel.BindKeys();}
        timer.Start();
        await Approval();Guard();
        panel.Running(false);panel.Advance(1);
        var after=await Look();
        Guard();window.Check();
        if(!before.Same(after))throw new Exception("Controls changed. Nothing shared.");
        if(req.Continuation)Observed=after;
        return "Candidate labels only. No values or image. "+string.Join(" | ",labels);
    }
    async Task<string> OpenApp(){
        var system=Environment.SystemDirectory;
        // Never take a file path, URI, arguments or executable name from a client.
        var launch=req.App switch{
            "notepad"=>new ProcessStartInfo(Path.Combine(system,"notepad.exe")){UseShellExecute=false},
            "calculator"=>new ProcessStartInfo(Path.Combine(system,"calc.exe")){UseShellExecute=false},
            "whatsapp"=>new ProcessStartInfo("shell:AppsFolder\\5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App"){UseShellExecute=true},
            _=>throw new Exception("Unsupported app.")
        };
        status.Text=Prefs.T("Open this app?","فتح التطبيق؟");
        detail.Text=req.App;Assess("","");
        panel.Show();panel.BindKeys();timer.Start();
        await Approval();Guard();panel.Running(false);panel.Advance(1);
        await Task.Delay(700,cancel.Token);Guard();
        canGuide=armed=false;panel.Committing();
        using var process=Process.Start(launch);
        return "Launch requested. Confirm the visible app before continuing. No document or message opened by Omvia.";
    }
}
