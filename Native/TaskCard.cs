using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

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
