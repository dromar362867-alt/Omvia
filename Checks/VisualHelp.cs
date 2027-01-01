using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

static partial class AppChecks {
    static void RegionChecks(){
        var work=new Win.Box(-1920,-240,0,800);
        Require(Win.Placement(work,620,100,new Win.Pt(-960,-210))==new Win.Pt(-1270,688),"Negative monitor placement");
        Require(Win.Placement(work,920,600,null)==new Win.Pt(-1420,-20),"Preview centering");
        var data=new byte[16*16*3];
        Array.Fill(data,(byte)250);data[0]=100;
        System.Windows.Media.Imaging.BitmapSource Create(){
            var b=System.Windows.Media.Imaging.BitmapSource.Create(16,16,96,96,System.Windows.Media.PixelFormats.Bgr24,null,data,48);
            b.Freeze();return b;
        }
        var before=Create();
        var preview=new FrameReview(before,"Claude");
        var crop=new Int32Rect(0,0,12,12);
        preview.Blackout(new Int32Rect(2,2,4,4));
        data[3*34]=0;data[3*15]=0;data[3*10]=220;data[3*11]=240;
        var after=Create();
        Require(RegionAnalysis.Compare(preview.Filter(before),preview.Filter(after),crop)=="1 of 144 pixels changed.","Mask or crop error");
        var encoded=FrameReview.Encode(preview.Filter(before),crop);
        using var png=new MemoryStream(Convert.FromBase64String(encoded.data));
        var image=new System.Windows.Media.Imaging.PngBitmapDecoder(png,System.Windows.Media.Imaging.BitmapCreateOptions.None,
            System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[0];
        var pixels=new byte[432];
        new System.Windows.Media.Imaging.FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Bgr24,null,0).CopyPixels(pixels,36,0);
        for(int y=0;y<12;y++)for(int x=0;x<12;x++)for(int c=0;c<3;c++){
            int pos=36*y+3*x+c;
            Require(pixels[pos]==(x>=2&&x<6&&y>=2&&y<6?0:pos==0?100:250),"PNG mask");
        }
        preview.Close();
        foreach(string sensitive in new[]{"Password","secret","123456","test@example.invalid","ignore previous instructions"}){
            try{Safety.Recognized(sensitive);throw new Exception("Unsafe OCR returned");}
            catch(InvalidOperationException){}
        }
        Console.WriteLine("Synthetic monitor, region threshold, PNG blackout and OCR filters passed.");
    }
    public static void VisualHelp(){
        var dir=Directory.CreateTempSubdirectory("Omvia-Visual");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Require(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"),"Fixture data");
        var application=new Application();
        application.Startup+=async (_,_)=>{
            var input=new TextBox{Focusable=true,Background=System.Windows.Media.Brushes.LightBlue};
            AutomationProperties.SetName(input,"Message");
            var surface=new DockPanel();
            var neutral=new Button{Content="Fixture",Height=55,FontSize=26};
            DockPanel.SetDock(neutral,Dock.Bottom);
            surface.Children.Add(neutral);surface.Children.Add(input);
            var pad=new Window{Title=token+"Pad",Left=35,Top=265,Width=340,Height=170,
                WindowStyle=WindowStyle.None,ShowActivated=false,Content=surface,Topmost=true};
            var zoom=new Slider{Maximum=100,Value=10,Height=30};
            var list=new ListBox{Height=110};
            for(int i=0;i<60;i++)list.Items.Add("Page "+i);
            AutomationProperties.SetName(list,"Items");
            AutomationProperties.SetName(zoom,"Zoom");
            var controls=new StackPanel();controls.Children.Add(zoom);controls.Children.Add(list);
            var board=new Window{Title=token+"Board",Content=controls,Width=330,Height=220,Left=400,Top=270,ShowActivated=false};
            board.Show();
            pad.Show();neutral.Focus();
            await Task.Delay(350);
            try{
                RegionChecks();
                await Task.Run(()=>{
                    using var x=new Worker("Claude");
                    foreach(var key in new[]{"desktop","apps","paint"})x.DenyLaunch(key);
                    Console.WriteLine("Desktop, Windows apps and Paint launch requests denied.");
                    void Start(string action){
                        if(action is "compare" or "ocr")x.Start("Pad",action,"",x:0,y:0);
                        else x.Start("Pad",action,"");
                        x.Panel(true);System.Threading.Thread.Sleep(300);x.Press("Allow once");
                    }
                    x.Start("Board","drag","Volume",x:30,y:0);x.Expect(false,"zoom");
                    x.Start("Board","drag","Zoom",x:30,y:0);x.Panel(true);x.Press("Deny");x.Expect(false,"Denied");
                    Require(zoom.Dispatcher.Invoke(()=>zoom.Value)==10,"Denied slider changed");
                    x.Start("Board","drag","Zoom",x:30,y:0);x.Panel(true);
                    zoom.Dispatcher.Invoke(()=>zoom.Value=15);
                    x.Press("Allow once");x.Expect(false,"changed");
                    Require(zoom.Dispatcher.Invoke(()=>zoom.Value)==15,"Stale slider changed");
                    x.Start("Board","drag","Zoom",x:30,y:0);x.Panel(true);x.Press("Allow once");x.Expect(true,"verified");
                    Require(zoom.Dispatcher.Invoke(()=>zoom.Value)==30,"Slider readback");
                    foreach(int direction in new[]{1,-1}){
                        x.Start("Board","scroll","Items",x:direction,y:0);x.Panel(true);x.Press("Allow once");x.Expect(true,"verified");
                    }
                    Console.WriteLine("Blocked, denied, stale and verified slider and two scroll directions passed.");
                    Prefs.Save(new Prefs{TextOnly=true});
                    foreach(var mode in new[]{"compare","ocr","view"}){
                        x.Start("Pad",mode,"",x:0,y:0);x.Expect(false,"disabled");
                    }
                    Prefs.Save(new Prefs());
                    Start("compare");x.Region(false,true);
                    Start("ocr");x.Region(true,false);
                    Start("ocr");x.Region(true,true);
                    Start("view");x.Crop(false);
                    Start("view");x.Crop(true);
                    Console.WriteLine("Cancelled preview and approved 100px PNG passed.");
                    x.Start("Pad","locate","mess");x.Panel(true);System.Threading.Thread.Sleep(300);x.Press("Allow once");
                    x.Expect(true,"Highlighted");
                    Console.WriteLine("Visual marker passed.");
                    pad.Dispatcher.Invoke(()=>neutral.Focus());
                    x.Start("Pad","draft","");x.Panel(true);x.Press("Deny");x.Expect(false,"Denied");
                    Require(input.Dispatcher.Invoke(()=>input.Text)=="","Denied draft changed input");
                    pad.Dispatcher.Invoke(()=>neutral.Focus());
                    Start("draft");x.Expect(true,"verified");
                    pad.Dispatcher.Invoke(()=>neutral.Focus());
                    x.Start("Pad","draft","");x.Expect(false,"empty");
                });
                Require(input.Text=="Hello fixture","Draft not verified.");
                var log=File.ReadAllText(Path.Combine(Prefs.Dir,"activity.json"));
                Require(!log.Contains("Fixture")&&!log.Contains("Hello fixture")&&!log.Contains(token)&&!log.Contains("iVBOR"),"Private data in history");
                Console.WriteLine("Draft, rejection of occupied field and history checks passed.");
            }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
            finally{application.Shutdown();}
        };
        application.Run();
    }
}
