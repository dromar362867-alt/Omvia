using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media;

sealed record Prefs {
    public static readonly string Root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
    public static readonly bool Portable=File.Exists(Path.Combine(Root,"portable.flag"));
    public static readonly string Dir=Portable?Path.Combine(Root,"Data"):
        Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA")??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Omvia");
    static readonly string FileName=Path.Combine(Dir,"preferences.json");
    public bool Ready {get;init;}
    public bool Arabic {get;init;}
    public bool TextOnly {get;init;}
    public bool Reduce {get;init;}
    public bool Glass {get;init;}=true;
    public bool BriefAnswers {get;init;}
    public bool RequireName {get;init;}
    public bool SpeakProgress {get;init;}
    public int Shortcut {get;init;}
    public int Pace {get;init;}
    public int ExtraDelay()=>Pace switch{1=>1000,2=>2500,_=>0};
    public int Theme {get;init;}
    public int Profile {get;init;}=1;
    public int Days {get;init;}=7;
    public string Codex {get;init;}="#2ED4E3";
    public string Claude {get;init;}="#FF8E30";
    public string Key {get;init;}="X";
    public Guid Revision {get;init;}
    public static bool ValidColor(string? s)=>s is {Length:7}&&s[0]=='#'&&s.Skip(1).All(Uri.IsHexDigit);
    public static Prefs Read(){
        try{
            var p=JsonSerializer.Deserialize<Prefs>(File.ReadAllText(FileName))!;
            if(p.Pace is >=0 and <=2&&p.Shortcut is >=0 and <=2&&p.Profile is >=0 and <=2&&p.Theme is >=0 and <=2&&p.Days is 0 or 1 or 7 or 30&&
               ValidColor(p.Codex)&&ValidColor(p.Claude)&&p.Key is {Length:1}&&"ABCDEFGHJKMNOQSTUVWXYZ".Contains(p.Key))return p;
        }catch(FileNotFoundException){return new();}
        catch(DirectoryNotFoundException){return new();}
        catch(Exception){}
        return new(){Profile=0,Days=0};
    }
    public static Prefs Current=Read();
    public static string T(string en,string ar)=>Current.Arabic?ar:en;
    public static bool Animate=>!Current.Reduce&&SystemParameters.ClientAreaAnimation;
    public static void Save(Prefs p){
        var next=p with{Revision=Guid.NewGuid()};
        Atomic(FileName,JsonSerializer.Serialize(next));
        Current=next;
    }
    public static void Atomic(string file,string data){
        Directory.CreateDirectory(Dir);
        string tmp=file+"."+Guid.NewGuid().ToString("N");
        try{File.WriteAllText(tmp,data);File.Move(tmp,file,true);}
        finally{File.Delete(tmp);}
    }
}

static class Signals {
    // Short-lived team workers keep this session stop latched across page and handoff gaps.
    const string TeamStop=@"Local\Omvia.Team.Stop.4";
    public static EventWaitHandle JoinTeam()=>new(false,EventResetMode.ManualReset,TeamStop);
    public static bool StopTeams(){
        if(!EventWaitHandle.TryOpenExisting(TeamStop,out var signal))return false;
        using(signal)return signal.Set();
    }
    static string Name(int slot,string verb)=>@"Local\Omvia.2."+slot+"."+verb;
    public static EventWaitHandle Listen(int slot,string verb)=>new(false,EventResetMode.AutoReset,Name(slot,verb));
    // Read only. A request keeps its stop handle open only while it is active.
    public static bool Active(){
        for(int i=0;i<=2;i++){
            try{
                if(EventWaitHandle.TryOpenExisting(Name(i,"stop"),out var handle)){handle.Dispose();return true;}
            }catch(UnauthorizedAccessException){}
        }
        return false;
    }
    public static int Broadcast(string verb){
        int count=verb=="stop"&&StopTeams()?1:0;
        for(int i=0;i<=2;i++){
            try{
                if(EventWaitHandle.TryOpenExisting(Name(i,verb),out var handle)){
                    using(handle)handle.Set();
                    count++;
                }
            }catch(UnauthorizedAccessException){}
        }
        return count;
    }
}
