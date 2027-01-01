using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Automation;
using static Win;

// Export only a small vocabulary of control names. Never read field contents,
// document text or selected items for the connected assistant.
static class ControlMap {
    static readonly HashSet<string> fields=new(StringComparer.OrdinalIgnoreCase){
        "title","subject","draft","notes","message","type a message","type a message here","search",
        "search or start new chat","find","filter","description","comment","query","text",
        "عنوان","العنوان","الموضوع","مسودة","ملاحظات","رسالة","اكتب رسالة","بحث","ابحث"};
    internal static string[] Read(LocalTarget window){
        window.Check();
        var root=AutomationElement.FromHandle(window.Handle);
        var matches=root.FindAll(TreeScope.Descendants,new OrCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button)));
        var result=new List<string>();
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
            result.Add((edit?"Field · ":"Button · ")+label);
        }
        window.Check();
        return result.GroupBy(x=>x,StringComparer.OrdinalIgnoreCase).Where(g=>g.Count()==1)
            .Select(g=>g.Key).OrderBy(x=>x,StringComparer.Ordinal).Take(12).ToArray();
    }
}
partial class Session {
    async Task<string> WatchControls(){
        var found=Find(req.App,req.Match);
        if(found.Count!=1)throw new Exception("Expected one visible matching window, found "+found.Count);
        var window=LocalTarget.Read(found[0]);
        var token=cancel.Token;
        async Task<string[]> Read()=>await Task.Run(()=>ControlMap.Read(window),token)
            .WaitAsync(TimeSpan.FromSeconds(8),token);
        title=window.Caption;
        var labels=await Read();
        if(labels.Length==0)throw new Exception("No supported unique labels. No image shared.");
        status.Text=Prefs.T("Share control labels?","مشاركة أسماء العناصر؟");
        detail.Text=req.App+"  ·  "+Safety.Caption(title)+"\n"+string.Join("\n",labels);
        Assess(title,"");
        panel.Show();panel.BindKeys();timer.Start();
        await Approval();Guard();
        panel.Running(false);panel.Advance(1);
        var check=await Read();
        Guard();window.Check();
        if(!labels.SequenceEqual(check))throw new Exception("Controls changed. Nothing shared.");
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
