using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

static partial class AppChecks {
    public static void V3(){
        var dir=Directory.CreateTempSubdirectory("Omvia-V3");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Require(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"),"Fixture data");
        var card=new TaskCard(new LocalTarget(0,0,0,"Fixture","Private window"),["Field · Title","Button · Preview"]);
        Require(!card.Prompt("Test").Contains("Private window"),"Title exposed");
        string Encode(string steps)=>"{\"card\":\""+card.Id+"\",\"steps\":"+steps+"}";
        var valid=Encode("""[{"id":1,"text":"Hello"},{"id":2}]""");
        var actions=card.Decode(valid).Sequence!;
        Require(actions.Length==2&&actions[0].Control=="Title"&&actions[1].Control=="Preview","Wrong control");
        foreach(var invalid in new[]{valid.Replace(card.Id,"old"),Encode("""[{"id":1,"id":2}]"""),
            Encode("""[{"id":2,"app":"another"}]"""),Encode("""[{"id":1,"text":"=1+2"}]"""),
            Encode("""[{"id":3}]"""),Encode("""[{"id":2},{"id":1,"text":"Hello"}]""")}){
            bool refused=false;
            try{card.Decode(invalid);}catch(Exception){refused=true;}
            Require(refused,"Unsafe card");
        }
        string head="OMVIA "+card.Id+"\n";
        Require(!card.ChatPrompt("Test").Contains("Private window"),"Chat title exposed");
        foreach(var sample in new[]{head+"1 Hello\n2","```text\r\n"+head+"1 Hello\r\n2\r\n```",valid}){
            var plan=card.DecodeReply(sample).Sequence!;
            Require(plan.Length==2&&plan[0]==actions[0]&&plan[1]==actions[1],"Chat mismatch");
        }
        Require(card.DecodeReply(head+"1 مرحبا").Sequence![0].Text=="مرحبا","Arabic draft");
        foreach(var invalid in new[]{"OMVIA old\n1 Hello",head,head+"1 Hello\n1 Again",head+"2\n1 Hello",
                head+"2 Text",head+"1",head+"3",head+"1 =1+2",head+"1 Hello\ncomment","```\n"+head+"1 Hello"}){
            try{card.DecodeReply(invalid);}catch(Exception){continue;}
            throw new Exception("Invalid plain reply accepted");
        }
        Console.WriteLine("Plain, fenced, Arabic and JSON cards passed, 16 refusals.");
        var app=new Application();
        app.Startup+=async (_,_)=>{
            TextBox Make(string name){
                var box=new TextBox{Height=34};
                AutomationProperties.SetName(box,name);return box;
            }
            var first=Make("Title");var second=Make("Draft");var neutral=new Button{Content="Preview"};
            var fields=new StackPanel{Children={neutral,first,second,Make("Private fixture sentinel")}};
            var pad=new Window{Title=token+"Board",Left=36,Top=230,Width=330,Height=240,Content=fields};
            pad.Show();neutral.Focus();
            await Task.Delay(320);
            try{
                await Task.Run(()=>{
                    using var client=new Worker("Claude");
                    Prefs.Save(new Prefs{TextOnly=true});
                    client.Start("Board","view","");client.Expect(false,"disabled");
                    client.Start("Board","watch","");client.Panel(true);Thread.Sleep(250);
                    Require(client.ReviewOnly(),"Watch skipped review");
                    client.Press("Allow once");client.Expect(true,"Field");
                    Console.WriteLine("Text-only protection and reviewed control map passed.");
                    Prefs.Save(Prefs.Current with{Pace=2});
                    using(var interrupted=new Worker("Pasted")){
                        interrupted.StartPlan();interrupted.AwaitStep("Title");interrupted.Press("Allow once");
                        Thread.Sleep(1800);
                        Require(Conversation.Parse("Omvia correct Practice",true,out var draft)&&draft=="Practice","Correction");
                        interrupted.Press("Stop");interrupted.Expect(false,"Stop pressed");
                        pad.Dispatcher.Invoke(()=>Require(first.Text==""&&second.Text=="","Late dispatch"));
                        Console.WriteLine("Slow pace held both fields clear through interruption at 1.8 seconds.");
                    }
                    Prefs.Save(Prefs.Current with{Pace=0});
                    using var x=new Worker("Pasted");
                    x.StartPlan();x.AwaitStep("Title");x.Press("Allow once");
                    x.AwaitStep("Draft");x.Press("Deny");x.Expect(false,"Denied");
                    pad.Dispatcher.Invoke(()=>{
                        Require(first.Text=="Title sample"&&second.Text=="","Partial stop");
                        first.Clear();neutral.Focus();
                    });
                    using var y=new Worker("Codex");
                    y.StartPlan();y.AwaitStep("Title");y.Press("Allow once");
                    y.AwaitStep("Draft");y.Press("Allow once");y.Expect(true,"2 actions completed");
                });
                Require(first.Text=="Title sample"&&second.Text=="Draft sample","Drafts not verified");
                var log=File.ReadAllText(Path.Combine(Prefs.Dir,"activity.json"));
                Require(!log.Contains(token)&&!log.Contains("sample"),"Sensitive history");
                Console.WriteLine("Pasted plan denial, Codex two-step plan and history passed.");
            }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
            finally{app.Shutdown();}
        };
        app.Run();
    }
}
