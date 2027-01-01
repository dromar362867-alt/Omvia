using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Diagnostics;
using System.Windows.Automation;

static class V2 {
    static void Assert(bool b){if(!b)throw new Exception("2.0 fixture assertion failed");}
    public static void Verify(){
        var dir=Directory.CreateTempSubdirectory("Omvia-qa-");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Assert(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"));
        Assert(Prefs.Read().Profile==1);
        Prefs.Save(new(){Profile=2,Days=1,Key="Z"});
        var p=Prefs.Read();
        var r=new Request("Codex","move","PRIVATE_FIXTURE","PRIVATE_FIXTURE",25,50);
        var grant=new MoveGrant(r,12,44,1,default,"fixture",p.Revision,Environment.TickCount64+20000);
        bool Valid(MoveGrant g,Request item,Prefs settings)=>g.Matches(item,12,44,1,default,"fixture",settings);
        Assert(Valid(grant,r,p));
        foreach(var item in new[]{r with{Action="click"},r with{Agent="Claude"},r with{X=22},r with{Match="other"}})
            Assert(!Valid(grant,item,p));
        foreach(var g in new[]{grant with{Handle=99},grant with{ProcessId=23},grant with{Start=5},grant with{Title="other"},
            grant with{Deadline=0},grant with{Bounds=new Win.Box(1,2,3,4)}})Assert(!Valid(g,r,p));
        Assert(!Valid(grant,r,p with{Profile=1}));
        Prefs.Save(p);Assert(!Valid(grant,r,Prefs.Read()));
        Activity.Record(r with{Action="fill",Text="PRIVATE_FIXTURE",Control="PRIVATE_FIXTURE"},"None","Blocked");
        var path=Path.Combine(Prefs.Dir,"activity.json");
        Assert(!File.ReadAllText(path).Contains("PRIVATE_FIXTURE"));
        var entry=Activity.Read()[0];
        File.WriteAllText(path,JsonSerializer.Serialize(new[]{entry,entry with{Utc=DateTime.UtcNow.AddDays(-2)}}));
        Assert(Activity.Read().Length==1);
        Activity.Read(clear:true);Assert(!File.Exists(path));
        Prefs.Save(p with{Days=0});Activity.Record(r,"None","Blocked");Assert(!File.Exists(path));
        Console.WriteLine("Grant identity, expiry, revision, redaction, retention, disable and deletion passed.");
        var home=Path.GetFullPath("Packaging/work/app/engine/Omvia.exe");
        var start=new ProcessStartInfo(home,"--settings"){UseShellExecute=false,CreateNoWindow=true};
        foreach(string key in new[]{"APPDATA","USERPROFILE","HOME","CODEX_HOME","CLAUDE_CONFIG_DIR"})start.Environment[key]=dir.FullName;
        bool connections=Array.IndexOf(Environment.GetCommandLineArgs(),"--connections")>=0;
        var profile=Path.Combine(dir.FullName,"Claude","claude_desktop_config.json");
        var codex=Path.Combine(dir.FullName,"config.toml");
        var claude=Path.Combine(dir.FullName,".claude.json");
        if(connections){
            var source=Path.Combine(dir.FullName,"previous");
            Directory.CreateDirectory(Path.Combine(source,"Native"));
            File.WriteAllText(Path.Combine(source,"Native","Companion.csproj"),"");
            File.WriteAllText(codex,"[mcp_servers.omvia]\ncommand = '"+Path.Combine(source,".venv","Scripts","python.exe")+"'\nargs = ['"+Path.Combine(source,"companion.py")+"','Codex']\n");
            File.WriteAllText(claude,"{\"mcpServers\":{\"other\":{\"command\":\"fixture.exe\",\"args\":[]}}}");
            Directory.CreateDirectory(Path.GetDirectoryName(profile)!);
            File.WriteAllText(profile,"{\"preferences\":{\"theme\":\"fixture\"}}");
        }
        Prefs.Save(new());
        using var app=Process.Start(start)!;
        try{
            AutomationElement Wait(string label){
                for(int i=0;i<100;i++){
                    Thread.Sleep(100);app.Refresh();
                    if(app.MainWindowHandle==0)continue;
                    var root=AutomationElement.FromHandle(app.MainWindowHandle);
                    if(root.Current.ProcessId!=app.Id)throw new Exception("Unexpected fixture process");
                    var item=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,label));
                    if(item!=null)return item;
                }
                throw new Exception("Missing "+label);
            }
            void Press(string name)=>((InvokePattern)Wait(name).GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            Press("Find assistants");Wait("Claude Desktop");
            if(connections){
                Wait("Connect replaces the development link with this copy");
                Press("Connect all");
                for(int i=0;i<450&&!Wait("Guide").Current.IsEnabled;i++)Thread.Sleep(80);
                Wait("Disconnect");
                Assert(File.ReadAllText(codex).Contains("companion.py")&&!File.ReadAllText(codex).Contains("previous"));
                Assert(File.ReadAllText(claude).Contains("omvia")&&File.ReadAllText(claude).Contains("fixture.exe"));
                bool desktopOpen=Array.IndexOf(Environment.GetCommandLineArgs(),"--desktop-running")>=0;
                if(desktopOpen){
                    var root=AutomationElement.FromHandle(app.MainWindowHandle);
                    Assert(root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text))
                        .Cast<AutomationElement>().Any(e=>e.Current.Name.Contains("Quit Claude Desktop")));
                    Assert(File.ReadAllText(profile)=="{\"preferences\":{\"theme\":\"fixture\"}}");
                    Assert(Wait("Connect all").Current.IsEnabled);
                    Console.WriteLine("Running Claude Desktop detected. Registration withheld and fixture profile unchanged.");
                }else{
                    Assert(File.ReadAllText(profile).Contains("omvia")&&File.ReadAllText(profile).Contains("fixture"));
                    Assert(!Wait("Connect all").Current.IsEnabled);
                }
                Press("Disconnect");
                Wait("Settings updated. Restart Codex to apply the change.");
                Press("Connect");
                Wait("Restart Codex.");
                Assert(File.ReadAllText(codex).Contains("companion.py"));
                Console.WriteLine("Connection policy, migration, Claude Code, single reconnect and preservation passed.");
            }
            Press("Continue");Wait("Readiness");Press("Dashboard");
            void CheckWorkspace(bool ar){
                Press(ar?"مساحة العمل":"Open workspace");
                var window=Wait(ar?"أومفيا · مساحة العمل":"Omvia · Workspace");
                Assert(window.Current.ProcessId==app.Id);
                var paste=Wait(ar?"لصق الرد":"Paste reply");
                var review=Wait(ar?"مراجعة الخطة":"Review plan");
                Assert(paste.Current.IsEnabled&&review.Current.IsEnabled);
                Assert(!paste.Current.BoundingRectangle.IntersectsWith(review.Current.BoundingRectangle));
                ((WindowPattern)window.GetCurrentPattern(WindowPattern.Pattern)).Close();
                Thread.Sleep(250);
            }
            CheckWorkspace(false);
            Press("Settings");Wait("Save settings");Press("Activity");Wait("Clear history");
            Press("Check for updates");Wait("Verify installer");Press("العربية");Wait("الإعدادات");
            Assert(Prefs.Read().Ready&&Prefs.Read().Arabic);
            var english=Wait("English").Current.BoundingRectangle;
            var settings=Wait("الإعدادات").Current.BoundingRectangle;
            Console.WriteLine($"Arabic navigation bounds: English {english.X}, settings {settings.X}");
            Assert(english.X<settings.X);
            Press("لوحة التحكم");CheckWorkspace(true);
            Console.WriteLine("Separate Paste reply and Review plan controls in both languages.");
            Console.WriteLine("Wizard, dashboard, settings, activity, update page and Arabic navigation passed.");
        }finally{
            if(!app.HasExited){app.Kill();app.WaitForExit();}
        }
    }
}
