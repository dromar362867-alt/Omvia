using System;
using System.IO;
using System.Reflection;
using System.Windows.Threading;

static partial class AppChecks {
    public static void Assistant(){
        var dir=Directory.CreateTempSubdirectory("Omvia-M5");
        Environment.SetEnvironmentVariable("LOCALAPPDATA",dir.FullName);
        Require(Prefs.Dir==Path.Combine(dir.FullName,"Omvia"),"Isolated profile");
        IntentChecks();
        foreach(var (words,kind) in new[]{
            ("What do you see?","screen"),("ماذا ترى؟","screen"),("What's the plan?","plan"),("ما الخطة؟","plan"),
            ("How far along are you?","progress"),("ماذا أنجزت؟","progress"),("What's next?","next"),("ماذا بعد؟","next"),
            ("Write Spring in Title","task"),("اكتب ربيع في العنوان","task"),("click Preview","task"),
            ("Change that to Summer","revise"),("غير ذلك إلى صيف","revise")}){
            Require(Dialogue.Parse(words,false)?.Kind==kind,"Dialogue: "+words);
            Require(Dialogue.Parse(words,true)==null&&Dialogue.Parse("Omvia "+words,true)?.Kind==kind,"Wake name");
        }
        foreach(var words in new[]{"approve","allow once","Omvia yes","retry","نفذ","write it in Title",
            "change that to 12345678","write A in B in C","write X in Title\n","click Preview then send"})
            Require(Dialogue.Parse(words,false)==null,"Unexpected dialogue: "+words);
        Require(Dialogue.Parse("Write Spring in Title",false)?.Text=="Write “Spring” in Title","Literal normalization");
        int turns=0,cancelled=0;
        using var session=new Conversation(Dispatcher.CurrentDispatcher,_=>cancelled++,_=>{},_=>turns++);
        void Voice(string text,float score=1)=>typeof(Conversation).GetMethod("Hear",BindingFlags.NonPublic|BindingFlags.Instance)!
            .Invoke(session,[0,text,score,false]);
        Voice("what do you see");Voice("write Spring in Title");Voice("change it to Summer");Voice("approve");
        Voice("change it to Winter",.2f);Voice("click Preview");
        Require(turns==3&&cancelled==1,"Session, uncertainty or stale callbacks");
        Console.WriteLine("Bilingual dialogue, synthetic turns and stale revision checks passed.");
        Require(!Prefs.Current.SpeakProgress&&Prefs.Current.ExtraDelay()==0,"Quiet defaults");
        foreach(var s in new[]{"yes","approve","allow once","resume","repeat","retry","send","stop now",
                "do not stop","تصديق","موافق","أومفيا نفذ","correct","correct a\nb","correct x\u202ey",
                "correct "+new string('x',601),"Omvia approve","Omvia correct !!!"})
            Require(!Conversation.Parse(s,false,out _),"Unexpected command");
        foreach(var s in new[]{"STOP!","interrupt","أومفيا توقف","أوقف","Omvia, stop"})
            Require(Conversation.Parse(s,true,out var value)&&value==null,"Stop must bypass prefix");
        Require(!Conversation.Parse("correct draft",true,out _),"Missing activation");
        Require(Conversation.Parse("Omvia correct approve",true,out var literal)&&literal=="approve","Literal only");
        Require(Conversation.Parse("أومفيا صحح مسودة",true,out var ar)&&ar=="مسودة","Arabic edit");
        int stops=0;
        string? draft=null;
        using var talk=new Conversation(Dispatcher.CurrentDispatcher,s=>{stops++;draft=s;},_=>{});
        Require(!talk.Listening,"Mic started");
        // Exercise the actual queued callback with synthetic words, without opening a device.
        var hear=typeof(Conversation).GetMethod("Hear",BindingFlags.NonPublic|BindingFlags.Instance)!;
        void Feed(int epoch,string words,float confidence=1)=>hear.Invoke(talk,[epoch,words,confidence,false]);
        Feed(0,"approve");Feed(0,"correct sample");Feed(0,"correct stale");
        Require(stops==1&&draft=="sample"&&!talk.Listening,"Late result");
        Feed(1,"correct uncertain",.01f);
        Require(stops==2&&draft==null,"Uncertain command");
        talk.Stop();Feed(2,"correct expired");
        Require(stops==2,"Closed session");
        Prefs.Save(new Prefs{BriefAnswers=true,Pace=2,RequireName=true,Shortcut=1,SpeakProgress=true});
        var p=Prefs.Read();
        Require(p.BriefAnswers&&p.RequireName&&p.Shortcut==1&&p.ExtraDelay()==2500&&p.SpeakProgress,"Preference persistence");
        Require((p with{Pace=1}).ExtraDelay()==1000,"Steady pace");
        var file=Path.Combine(Prefs.Dir,"preferences.json");
        Require(!File.ReadAllText(file).Contains("sample"),"Draft leaked");
        File.WriteAllText(file,"{\"Pace\":9}");
        Require(Prefs.Read().Profile==0&&Prefs.Read().ExtraDelay()==0,"Unsafe preference fallback");
        File.Delete(file);Directory.Delete(Prefs.Dir);dir.Delete();
        Console.WriteLine("Assistant commands, uncertainty, stale callbacks and preferences passed. No audio devices opened.");
    }
}
