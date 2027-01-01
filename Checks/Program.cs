using System;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using static Win;

class Checks {
    [STAThread] static void Main(string[] args){
        if(Array.IndexOf(args,"--practice-client")>=0){AppChecks.PracticeClient();return;}
        if(Array.IndexOf(args,"--assistant")>=0){AppChecks.Assistant();return;}
        if(Array.IndexOf(args,"--v3")>=0){AppChecks.V3();return;}
        if(Array.IndexOf(args,"--visual-help")>=0){AppChecks.VisualHelp();return;}
        if(Array.IndexOf(args,"--profiles")>=0){AppChecks.ProfileTest();return;}
        if(Array.IndexOf(args,"--v2")>=0){V2.Verify();return;}
        if(Array.IndexOf(args,"--log-test")>=0){
            CrashLog.Install(args);
            var fixture=new Application();
            CrashLog.Observe(fixture);
            fixture.DispatcherUnhandledException+=(_,e)=>{
                e.Handled=true;
                fixture.Shutdown();
            };
            fixture.Startup+=(_,_)=>fixture.Dispatcher.BeginInvoke(new Action(()=>
                throw new InvalidOperationException("PRIVATE_FIXTURE_SENTINEL")));
            fixture.Run();
            return;
        }

        if(Array.IndexOf(args,"--dock-preview")>=0){VisualCheck.DockPreview();return;}
        if(Array.IndexOf(args,"--minimized")>=0){AppChecks.Minimized(args);return;}
        if(Array.IndexOf(args,"--apps")>=0){AppChecks.Run();return;}
        if(args.Length>0&&args[0]=="--guide"){
            if(args.Length!=3||!int.TryParse(args[2],out var pid)||pid<=0)
                throw new ArgumentException("Expected agent and worker PID");
            Playback.Guide(args[1],pid);
            return;
        }
        if(Array.IndexOf(args,"--playback")>=0){Playback.Run();return;}
        if(Array.IndexOf(args,"--visual")>=0){VisualCheck.Run();return;}
        if(!NotepadEditor.ExactText(0,"\r","")||
           NotepadEditor.ExactText(10,"\n\n\n\n","")||
           NotepadEditor.ExactText(4,"abc\r","abc")||
           NotepadEditor.ExactText(3,"abd","abc")||
           !NotepadEditor.ExactText(3,"abc\r","abc"))
            throw new Exception("Document length or readback guard failed");
        var app=new Application();
        app.Startup+=async (_,_)=>{
            var button=new Button{Content="Test activation"};
            var screen=new Window{Content=button,Title="Companion button test",Width=360,Height=180,
                Topmost=true,WindowStartupLocation=WindowStartupLocation.CenterScreen};
            int count=0;
            button.Click+=(_,_)=>++count;
            screen.Show();
            await Task.Delay(240);
            var handle=Handle(screen);
            var center=button.PointToScreen(new Point(40,40));
            Pt dest=new((int)center.X,(int)center.Y);
            void Guard(){
                if(GetAncestor(WindowFromPoint(dest),2)!=handle)throw new Exception("Test covered");
            }
            foreach(var name in new[]{"Codex","Claude"}){
                Guard();
                var target=await Task.Run(()=>new ApprovedButton(dest,handle));
                var halo=new Halo(name);
                halo.Paint(dest);
                await Task.Delay(100);
                int before=count;
                await Task.Run(()=>target.Activate(dest,Guard));
                await Task.Delay(100);
                if(count!=before+1)throw new Exception("Button did not receive exactly one invocation");
                button.Content="Changed target";
                await Task.Delay(120);
                bool rejected=false;
                try{await Task.Run(()=>target.Activate(dest,Guard));}
                catch(Exception ex) when(ex.Message=="The approved control changed"){rejected=true;}
                await Task.Delay(100);
                if(!rejected||count!=before+1)throw new Exception("Did not reject changed button");
                halo.Close();
                button.Content="Test activation";
                Console.WriteLine(name+" invoked once, changed control rejected.");
                await Task.Delay(100);
            }
            foreach(var p in new[]{new Pt(0,0),new Pt(1,1),new Pt(1500,730),new Pt(-1500,60)}){
                var path=new Motion(new Pt(0,0),p);
                if(path.At(0)!=new Pt(0,0)||path.At(1)!=p)throw new Exception("Bad endpoints");
                if(p==default&&path.At(.5)!=p)throw new Exception("Stationary pointer moved");
            }
            screen.Close();
        };
        app.Run();
    }
}
