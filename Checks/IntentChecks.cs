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
        const long gb=1024L*1024*1024;
        Require(PlannerRoute.Choose(true,3*gb-1,4,5)==""&&PlannerRoute.Choose(true,3*gb,5,5)=="gemma3:1b"&&
            PlannerRoute.Choose(true,6*gb,0,0)=="gemma3:4b"&&PlannerRoute.Choose(false,0,1,2)=="Codex"&&
            PlannerRoute.Choose(false,0,1,1)=="Claude"&&PlannerRoute.Choose(false,0,0,0)=="","Budget routing");
        var tasks=new TaskCard(target,["Field · Task name","Field · Details"]);
        Require(Plan(tasks,"Set title to «Blue» then set notes to «Green»").Length==2,"Task form");
        Require(Plan(new(target,["Field · عنوان المهمة"]),"اكتب «ربيع» في العنوان").Single().Text=="ربيع","Task title");
        var flow=Workflow.Capture(card,IntentPlanner.Suggest(card,task));
        var fresh=new TaskCard(target,["Field · Draft","Field · Title","Button · Preview"]);
        Require(fresh.DecodeReply(flow.Bind(fresh,"Green|Yellow")).Sequence!.Select(x=>x.Text).SequenceEqual(["Green","Yellow",""]),"Fresh bindings");
        void Refuse(Action action){
            try{action();}catch(Exception e)when(e is FormatException or InvalidOperationException or System.Security.Cryptography.CryptographicException){return;}
            throw new Exception("Unsafe workflow accepted");
        }
        foreach(var bad in new[]{"A","A|B|C","A|"," A|B","A|B\nC","A|sample@example.test","A|=1"})Refuse(()=>flow.Bind(card,bad));
        Refuse(()=>flow.Bind(different,"A|B"));
        Refuse(()=>flow.Bind(new(target,["Field · Draft","Field · Title","Field · title","Button · Preview"]),"A|B"));
        Refuse(()=>new Workflow(["Button · Send"]).Remember(1));
        string file=System.IO.Path.Combine(Prefs.Dir,"workflow-1.bin");
        Require(!System.IO.File.Exists(file),"Implicit memory");
        flow.Remember(1);
        var saved=System.IO.File.ReadAllBytes(file);
        Require(!System.Text.Encoding.UTF8.GetString(saved).Contains("Title")&&Workflow.Recall(1).Labels.SequenceEqual(flow.Labels),"Encrypted recall");
        saved[^1]^=1;
        System.IO.File.WriteAllBytes(file,saved);
        Refuse(()=>Workflow.Recall(1));
        Workflow.Forget(1);
        Require(!System.IO.File.Exists(file),"Forget");
        Console.WriteLine("Routing, task forms, exact workflow replay, DPAPI tamper rejection and removal passed.");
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
