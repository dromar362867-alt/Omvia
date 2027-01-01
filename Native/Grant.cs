using System;
using static Win;
record Request(string Agent,string Action,string App="",string Match="",int X=0,int Y=0,string Text="",Request[]? Sequence=null,string Control="",bool Continuation=false,string Snapshot="",int Lane=0,int Budget=0,int Received=0,bool Delegate=false){
    [System.Text.Json.Serialization.JsonIgnore] internal LocalTarget? ShareWindow {get;init;}
    public bool AppOnly=>ShareWindow!=null||Action is "invoke" or "fill";
}
record MoveGrant(Request Item,nint Handle,uint ProcessId,long Start,Box Bounds,string Title,Guid Revision,long Deadline){
    public bool Matches(Request item,nint h,uint pid,long start,Box bounds,string title,Prefs prefs)=>
        Item.Action=="move"&&Item==item&&h==Handle&&pid==ProcessId&&start==Start&&bounds==Bounds&&title==Title&&
        prefs.Profile==2&&prefs.Revision==Revision&&Environment.TickCount64<Deadline;
}
