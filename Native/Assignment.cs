using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

// Private to one short-lived stdio worker. Never accept a window ID from MCP.
partial class Program {
    static Assignment? assignmentState;
    sealed class Assignment(Request first,LocalTarget target):IDisposable {
        readonly EventWaitHandle stopped=Signals.JoinTeam();
        public void Dispose()=>stopped.Dispose();
        public LocalTarget Target=>target;
        readonly Queue<Request[]> pages=new();
        bool started;
        int reserved;
        public int BeforePage {get;private set;}
        void Check(Request request,Request item){
            if(stopped.WaitOne(0)||first.Agent!=request.Agent||first.Lane!=request.Lane||first.Budget!=request.Budget||
               item.App!=first.Sequence![0].App||item.Match!=first.Sequence[0].Match)
                throw new InvalidOperationException("Assignment changed.");
            target.Check();
        }
        public void Add(Request request,Request[] actions){
            Check(request,actions[0]);
            if(started||pages.Count>=MaxRounds||reserved+actions.Length>first.Budget)
                throw new InvalidOperationException("Assignment limit reached.");
            pages.Enqueue(actions);
            reserved+=actions.Length;
        }
        public void Consume(Request request,Request[] actions){
            Check(request,actions[0]);
            if(request.Action=="watch"&&!started){started=true;return;}
            BeforePage=reserved-pages.Sum(p=>p.Length);
            if(!started||request.Action!="plan"||!pages.TryDequeue(out var page)||!page.SequenceEqual(actions)||
               request.Delegate&&(pages.Count!=0||actions[^1].Action!="fill"))
                throw new InvalidOperationException("Unexpected assignment step.");
        }
    }
    static Result Assign(Request request,Request[] actions){
        var matches=Win.Find(actions[0].App,actions[0].Match,true);
        if(matches.Count!=1)return new(false,"Expected one window.");
        var target=LocalTarget.Read(matches[0]);
        assignmentState??=new(request,target);
        if(assignmentState.Target!=target)return new(false,RoundState.Stale);
        assignmentState.Add(request,actions);
        return new(true,target.Handle.ToString());
    }
}
