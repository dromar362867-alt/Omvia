using System;
using System.Linq;

static partial class AppChecks {
    static void IntentChecks(){
        var target=new LocalTarget(0,0,0,"Fixture","Private window");
        var card=new TaskCard(target,["Button · Preview","Field · Draft","Field · Title"]);
        Request[] Plan(TaskCard map,string text)=>map.DecodeReply(IntentPlanner.Suggest(map,text)).Sequence!;
        var task="Please put \"Spring\" in the title and write \"Blue\" in notes then click Preview";
        var plan=Plan(card,task);
        Require(plan.Select(a=>a.Control).SequenceEqual(["Title","Draft","Preview"])&&
            plan[0].Text=="Spring"&&plan[1].Text=="Blue"&&plan[2].Action=="invoke","Offline steps");
        var different=new TaskCard(target,["Field · Notes","Field · Subject","Button · Preview"]);
        Require(Plan(different,task).Select(a=>a.Control).SequenceEqual(["Subject","Notes","Preview"]),"Remap on a fresh card");
        var arabic=new TaskCard(target,["Button · معاينة","Field · العنوان"]);
        var translated=Plan(arabic,"اكتب \"ربيع\" في العنوان ثم اضغط معاينة");
        Require(translated.Length==2&&translated[0].Text=="ربيع"&&translated[1].Control=="معاينة","Arabic plan");
        Require(Plan(card,"Set subject to \"Blue and Green\"").Single().Text=="Blue and Green","Literal conjunction");
        Require(Plan(card,"Put “Spring” in Title then click Preview").Length==2,"Workspace example");
        var four=new TaskCard(target,["Field · Title","Field · Description","Field · Query","Button · Preview"]);
        Require(Plan(four,"Put \"A\" in title and \"B\" in notes then set search to \"C\" then press Preview").Length==4,"Four-step plan");
        var prompt=card.ChatPrompt(task);
        Require(!prompt.Contains(target.Caption),"Private title in free chat");
        Console.WriteLine($"Synthetic free-chat prompt {System.Text.Encoding.UTF8.GetByteCount(prompt)} UTF-8 bytes.");
        int refusals=0;
        void Reject(TaskCard map,string text){
            try{IntentPlanner.Suggest(map,text);}
            catch(InvalidOperationException){refusals++;return;}
            throw new Exception("Unexpected offline suggestion: "+text);
        }
        Reject(card,"set title to \"sample@example.test\"");
        Reject(card,"set title to \"hello\" if blank");
        Reject(card,"set title to \"Blue\" and do not click Preview");
        Reject(card,"لا تضغط معاينة");
        Reject(card,"set title to \"Blue\"#0");
        Reject(new(target,["Field · Draft","Field · Description"]),"write \"Blue\" in notes");
        Reject(new(target,["Field · Title","Field · Title"]),"put \"Blue\" in title");
        Reject(new(target,["Button · Search"]),"click search");
        Reject(new(target,["Button · Next"]),"click next");
        Reject(new(target,["Field · Preview"]),"click preview");
        foreach(var text in new[]{"","approve","don't click preview","click preview and send","write Blue in title",
            "write \"Blue\" in Title and delete","click Preview then set title to \"Blue\"","اكتب \"ربيع\" في العنوان ثم أرسل",
            "write \"Blue\" in Title then set subject to \"Red\"","set title to \"=1+2\"","set title to \"x\\n\"\n",
            "write \"x\u202ey\" in title","write \""+new string('a',121)+"\" in title","set search to \"Blue\"",
            "set title to \"Blue\" or click Preview"})Reject(card,text);
        Console.WriteLine($"Offline English, Arabic, remapping and {refusals} refusals passed.");
    }
}
