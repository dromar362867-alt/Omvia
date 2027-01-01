using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

// Deadline is Environment.TickCount64, which every process on this PC shares.
record RoundState(Observation Before,int Number,long Deadline,bool Workspace=false) {
    public const string Stale="Stale observation. Stop and inspect the window.";
    public void Check(nint handle){
        if(Environment.TickCount64>=Deadline||handle!=Before.Window.Handle)throw new Exception(Stale);
        try{
            if(Before.Same(ControlMap.Capture(Before.Window))&&Environment.TickCount64<Deadline)return;
        }catch(Exception){/* Never return provider data on a stale observation. */}
        throw new Exception(Stale);
    }
}

// The worker keeps the observation; the assistant only ever holds its random ID.
partial class Program {
    // A workspace map stays on this machine. The same hub checks the entire
    // plan, holds the window lease and revalidates before and after approval.
    internal static async Task<JsonElement> ReviewWorkspace(Request action,Observation map,CancellationToken token){
        token.ThrowIfCancellationRequested();
        var plan=new Request(action.Agent,"plan",Sequence:action.Sequence??[action],Snapshot:"workspace");
        var stop=new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration=token.Register(()=>stop.TrySetResult(null));
        var result=await Forward(JsonSerializer.Serialize(plan),stop.Task,true,
            new RoundState(map,1,Environment.TickCount64+RoundLifetime,Workspace:true));
        return JsonSerializer.SerializeToElement(result);
    }

    const int MaxRounds=3;
    const long RoundLifetime=120_000;
    sealed record HeldRound(string Id,string Agent,RoundState State);
    static HeldRound? heldRound;

    static void ClearRounds()=>Interlocked.Exchange(ref heldRound,null);

    static string HoldRound(string agent,Observation seen,int number){
        var id=Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        Interlocked.Exchange(ref heldRound,
            new(id,agent,new(seen,number,Environment.TickCount64+RoundLifetime)));
        return id;
    }

    static string RoundReceipt(string? snapshot,string[]? labels,int completed,int verifiedFills,string transition)=>
        JsonSerializer.Serialize(new{snapshot,labels,labels_withheld=labels==null,completed,verified_fills=verifiedFills,transition,goal="unverified"});

    static Result StartRounds(string agent,Observation seen)=>
        new(true,RoundReceipt(HoldRound(agent,seen,1),seen.Labels,0,0,"none"));

    static async Task<Result> ContinueRounds(string line,Task<string?>? input,bool worker,string agent,string snapshot,Request[] actions){
        var held=heldRound;
        // Another agent's or a wrong ID must not consume the held round.
        if(held==null||held.Id!=snapshot||held.Agent!=agent||
            Interlocked.CompareExchange(ref heldRound,null,held)!=held||
            Environment.TickCount64>=held.State.Deadline)return new(false,RoundState.Stale);

        var result=await Forward(line,input,worker,held.State);
        var next=result.next;
        result=result with{next=null};
        if(!result.ok)return result;

        var transition=next==null?"unknown":held.State.Before.Same(next)?"none":"observed";
        var more=next!=null&&held.State.Number<MaxRounds;
        return result with{message=RoundReceipt(
            more?HoldRound(agent,next!,held.State.Number+1):null,
            next?.Labels,
            result.completed,actions.Take(result.completed).Count(a=>a.Action=="fill"),transition)};
    }
}
