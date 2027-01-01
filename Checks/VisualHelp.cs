using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

static partial class AppChecks {
    public static void VisualHelp(){
        var dir=Directory.CreateTempSubdirectory("Omvia-Visual");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Require(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"),"Fixture data");
        var application=new Application();
        application.Startup+=async (_,_)=>{
            var input=new TextBox{Focusable=true,Background=System.Windows.Media.Brushes.LightBlue};
            AutomationProperties.SetName(input,"Message");
            var surface=new DockPanel();
            var neutral=new Button{Content="Fixture",Height=24};
            DockPanel.SetDock(neutral,Dock.Bottom);
            surface.Children.Add(neutral);surface.Children.Add(input);
            var pad=new Window{Title=token+"Pad",Left=35,Top=265,Width=340,Height=170,
                WindowStyle=WindowStyle.None,ShowActivated=false,Content=surface,Topmost=true};
            pad.Show();neutral.Focus();
            await Task.Delay(350);
            try{
                await Task.Run(()=>{
                    using var x=new Worker("Claude");
                    void Start(string action){
                        x.Start("Pad",action,"");x.Panel(true);System.Threading.Thread.Sleep(300);x.Press("Allow once");
                    }
                    Start("view");x.Crop(false);
                    Start("view");x.Crop(true);
                    Console.WriteLine("Cancelled preview and approved 100px PNG passed.");
                    x.Start("Pad","locate","mess");x.Panel(true);System.Threading.Thread.Sleep(300);x.Press("Allow once");
                    x.Expect(true,"Highlighted");
                    Console.WriteLine("Visual marker passed.");
                    pad.Dispatcher.Invoke(()=>neutral.Focus());
                    Start("draft");x.Expect(true,"verified");
                    pad.Dispatcher.Invoke(()=>neutral.Focus());
                    x.Start("Pad","draft","");x.Expect(false,"empty");
                });
                Require(input.Text=="Hello fixture","Draft not verified.");
                var log=File.ReadAllText(Path.Combine(Prefs.Dir,"activity.json"));
                Require(!log.Contains("Hello fixture")&&!log.Contains(token)&&!log.Contains("iVBOR"),"Private data in history");
                Console.WriteLine("Draft, rejection of occupied field and history checks passed.");
            }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
            finally{application.Shutdown();}
        };
        application.Run();
    }
}
