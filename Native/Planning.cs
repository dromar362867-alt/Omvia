using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;

// No account lookup. Only a confirmed copy consumes a user-entered allowance.
static class PlannerRoute {
    public static string Choose(bool local,long available,int claude,int codex){
        if(claude is <0 or >5 || codex is <0 or >5)throw new ArgumentOutOfRangeException();
        const long gib=1024L*1024*1024;
        if(local)return available>=6*gib?"gemma3:4b":available>=3*gib?"gemma3:1b":"";
        if(claude==0&&codex==0)return "";
        return claude>=codex?"Claude":"Codex";
    }
}

// Store vocabulary entries only. Never serialize a card, target, value or approval.
sealed record Workflow(string[] Labels) {
    internal static readonly HashSet<string> Fields=new(StringComparer.OrdinalIgnoreCase){
        "title","subject","draft","notes","message","type a message","type a message here","search",
        "search or start new chat","find","filter","description","comment","query","text",
        "task name","task title","summary","details","body","headline","heading","remarks","search query","search term",
        "اسم المهمة","عنوان المهمة","ملخص","تفاصيل","وصف","تعليق","عبارة البحث",
        "عنوان","العنوان","الموضوع","مسودة","ملاحظات","رسالة","اكتب رسالة","بحث","ابحث"};
    public static Workflow Capture(TaskCard card,string reply){
        var steps=card.DecodeReply(reply).Sequence!;
        return new Workflow(steps.Select(s=>(s.Action=="fill"?"Field · ":"Button · ")+s.Control).ToArray()).Check();
    }
    Workflow Check(){
        if(Labels.Length is <1 or >4||Labels.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=Labels.Length)
            throw new FormatException();
        for(int i=0;i<Labels.Length;i++){
            var label=Labels[i];
            if(label.StartsWith("Field · ",StringComparison.Ordinal)&&Fields.Contains(label[8..]))continue;
            if(i!=Labels.Length-1||label is not ("Button · Preview" or "Button · Refresh" or "Button · Count"
                or "Button · معاينة" or "Button · تحديث"))throw new FormatException();
        }
        return this;
    }
    public string Bind(TaskCard card,string input){
        Check();
        string[] values=input==""?[]:input.Split('|');
        var lines=new List<string>{"OMVIA "+card.Id};
        int used=0;
        foreach(var label in Labels){
            int id=Array.IndexOf(card.Labels,label)+1;
            if(id==0||card.Labels.Count(x=>StringComparer.OrdinalIgnoreCase.Equals(x,label))!=1)throw new FormatException();
            if(label.StartsWith("Button · ",StringComparison.Ordinal)){lines.Add($"{id}");continue;}
            if(used>=values.Length)throw new FormatException();
            string value=values[used++];
            if(value.Length is <1 or >120||value.Trim()!=value)throw new FormatException();
            Safety.Recognized(value);
            lines.Add($"{id} {value}");
        }
        if(used!=values.Length)throw new FormatException();
        string reply=string.Join("\n",lines);
        card.DecodeReply(reply);
        return reply;
    }

    static string FileFor(int slot)=>slot is >=1 and <=3
        ?Path.Combine(Prefs.Dir,$"workflow-{slot}.bin"):throw new ArgumentOutOfRangeException();
    static byte[] Purpose(int slot)=>System.Text.Encoding.UTF8.GetBytes($"Omvia.workflow.v1.{slot}");
    public void Remember(int slot){
        string path=FileFor(slot);
        byte[] data=ProtectedData.Protect(JsonSerializer.SerializeToUtf8Bytes(Check()),Purpose(slot),DataProtectionScope.CurrentUser);
        Directory.CreateDirectory(Prefs.Dir);
        string temp=path+"."+Guid.NewGuid().ToString("N");
        try{File.WriteAllBytes(temp,data);File.Move(temp,path,true);}
        finally{File.Delete(temp);}
    }
    public static Workflow Recall(int slot){
        using var stream=File.OpenRead(FileFor(slot));
        if(stream.Length is <1 or >4096)throw new FormatException();
        byte[] data=new byte[stream.Length];
        stream.ReadExactly(data);
        var plain=ProtectedData.Unprotect(data,Purpose(slot),DataProtectionScope.CurrentUser);
        return (JsonSerializer.Deserialize<Workflow>(plain)??throw new FormatException()).Check();
    }
    public static void Forget(int slot){
        Directory.CreateDirectory(Prefs.Dir);
        File.Delete(FileFor(slot));
    }
}
