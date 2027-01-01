using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;

record Activity(DateTime Utc,string Agent,string App,string Action,string Approval,string Outcome){
    static readonly string path=Path.Combine(Prefs.Dir,"activity.json");
    // No free-form fields from the request, window, exceptions or result messages.
    public static void Record(Request r,string approval,string outcome){
        string app=r.Action switch{
            "note"=>"Notepad","demo"=>"Omvia",
            _=>r.App?.ToLowerInvariant() switch{
                "chrome"=>"Chrome","msedge"=>"Edge","notepad"=>"Notepad","firefox"=>"Firefox",
                "winword"=>"Word","excel"=>"Excel","explorer"=>"Explorer","code"=>"VS Code",_=>"Other"}};
        if(r.Agent is not ("Codex" or "Claude" or "Local 1" or "Local 2" or "Pasted")||r.Action is not ("demo" or "note" or "fill" or "invoke" or "click" or "move" or "open" or "watch" or "locate" or "guide" or "view" or "draft" or "compare" or "ocr" or "scroll" or "drag"))return;
        try{Read(new(DateTime.UtcNow,r.Agent,app,r.Action,approval,outcome));}
        catch(Exception e){CrashLog.Write("activity",e);}
    }
    public static Activity[] Read(Activity? add=null,bool clear=false){
        using var gate=new Mutex(false,@"Local\Omvia.Activity.2");
        try{if(!gate.WaitOne(1500))throw new IOException();}
        catch(AbandonedMutexException){}
        try{
            int days=Prefs.Read().Days;
            if(clear||days==0){
                if(File.Exists(path))File.Delete(path);
                return [];
            }
            var entries=File.Exists(path)?JsonSerializer.Deserialize<Activity[]>(File.ReadAllText(path))??[]:Array.Empty<Activity>();
            var cutoff=DateTime.UtcNow.AddDays(-days);
            var recent=entries.Where(x=>x.Utc>=cutoff);
            if(add!=null)recent=recent.Prepend(add);
            var result=recent.Take(500).ToArray();
            if(add!=null||entries.Length!=result.Length)Prefs.Atomic(path,JsonSerializer.Serialize(result));
            return result;
        }finally{gate.ReleaseMutex();}
    }
}
