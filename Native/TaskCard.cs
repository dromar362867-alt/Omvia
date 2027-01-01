using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

// The chat sees opaque card and control numbers. Every destination and operation
// comes from the locally reviewed map. A reply cannot specify an app or path.
sealed record TaskCard(LocalTarget Target,string[] Labels){
    public string Id {get;}=Guid.NewGuid().ToString("N")[..10];
    public string Prompt(string task){
        if(string.IsNullOrWhiteSpace(task)||task.Length>600||Labels.Length==0)throw new FormatException();
        return "Return only JSON for card "+Id+". Format {\"card\":\""+Id+"\",\"steps\":[{\"id\":1,\"text\":\"draft\"}]}. "+
            "Use only needed IDs once, up to 4. Fields take one plain line up to 120 characters. A button takes only id and can only be last. No submission, private data or unsafe steps. If impossible return empty steps.\n"+
            string.Join("\n",Labels.Select((label,i)=>$"{i+1} {label}"))+"\nTask: "+task;
    }
    public string ChatPrompt(string task){
        if(string.IsNullOrWhiteSpace(task)||task.Length>600||Labels.Length==0)throw new FormatException();
        return "Reply with one plain code block and nothing else. Its first line is exactly:\nOMVIA "+Id+"\n"+
            "Then write one step per line, using only needed IDs once, up to 4 steps.\n"+
            "Field: its ID, one space, then one plain line of text up to 120 characters. Example: 1 draft text\n"+
            "Button: its ID alone, only as the last line.\n"+
            "No submission, private data or unsafe steps. If impossible, reply with only the first line.\n\nIDs:\n"+
            string.Join("\n",Labels.Select((label,i)=>$"{i+1} {label}"))+"\n\nTask: "+task;
    }
    // Plain replies only become JSON here; Decode stays the single validator.
    public Request DecodeReply(string reply){
        if(reply.Length>4096)throw new FormatException();
        reply=reply.Trim();
        if(reply.StartsWith('{'))return Decode(reply);
        var lines=reply.Replace("\r\n","\n").Split('\n');
        if(lines[0] is "```" or "```text" or "```plaintext"){
            if(lines.Length<3||lines[^1]!="```")throw new FormatException();
            lines=lines[1..^1];
        }
        if(lines[0]!="OMVIA "+Id)throw new FormatException();
        if(lines.Length is <2 or >5)throw new FormatException();
        var steps=new List<object>();
        foreach(var line in lines.Skip(1)){
            var match=Regex.Match(line,@"^([1-9][0-9]{0,3})(?: ([^\s\p{Cc}][^\p{Cc}\p{Zl}\p{Zp}]*))?\z");
            if(!match.Success)throw new FormatException();
            int id=int.Parse(match.Groups[1].Value);
            steps.Add(match.Groups[2].Success?new{id,text=match.Groups[2].Value}:new{id});
        }
        return Decode(JsonSerializer.Serialize(new{card=Id,steps}));
    }
    public Request Decode(string json){
        if(json.Length>4096)throw new FormatException();
        using var packet=JsonDocument.Parse(json,new JsonDocumentOptions{MaxDepth=5,AllowDuplicateProperties=false});
        var root=packet.RootElement;
        if(root.EnumerateObject().Count()!=2||root.GetProperty("card").GetString()!=Id)throw new FormatException();
        var steps=root.GetProperty("steps");
        if(steps.GetArrayLength() is <1 or >4)throw new FormatException();
        var used=new HashSet<int>();
        var items=new List<Request>();
        foreach(var step in steps.EnumerateArray()){
            int index=step.GetProperty("id").GetInt32()-1;
            if(index<0||index>=Labels.Length||!used.Add(index))throw new FormatException();
            var label=Labels[index];
            bool field=label.StartsWith("Field · ",StringComparison.Ordinal);
            if(!field&&(!label.StartsWith("Button · ",StringComparison.Ordinal)||items.Count+1!=steps.GetArrayLength()))throw new FormatException();
            if(step.EnumerateObject().Count()!=(field?2:1))throw new FormatException();
            string text=field?step.GetProperty("text").GetString()??throw new FormatException():"";
            if(field&&(string.IsNullOrWhiteSpace(text)||text.Length>120))throw new FormatException();
            var request=new Request("Pasted",field?"fill":"invoke",Target.App,Target.Caption,
                Text:text,Control:label[(field?8:9)..]);
            Safety.Warning(request,Target.Caption,request.Control,false);
            items.Add(request);
        }
        return new("Pasted","plan",Sequence:items.ToArray());
    }
}
