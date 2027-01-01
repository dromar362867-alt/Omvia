using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

// Only app requests share the WPF dispatcher. No approval commands cross the
// pipe. Closing a worker's connection cancels only that worker's request.
partial class Program {
    static readonly int desktopSession=Process.GetCurrentProcess().SessionId;
    // Independent installs can coexist with a development checkout. Window
    // and desktop reservations remain session-wide across all versions.
    static readonly string PipeName="Omvia.Apps.2."+desktopSession+"."+
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(AppContext.BaseDirectory.ToUpperInvariant())))[..16];
    const PipeOptions PipeFlags=PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly;
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out int id);
    [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out int id);
    static bool SameProgram(int pid){
        using var p=Process.GetProcessById(pid);
        return p.SessionId==desktopSession&&string.Equals(p.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase);
    }
    // Round travels beside the client's line, never parsed out of it.
    sealed record HubPacket(bool Linked,string Line,RoundState? Round,LocalTarget? Assignment,int BeforePage);
    static readonly JsonSerializerOptions HubJson=new(){Converters={new HandleJson()}};
    // System.Text.Json refuses nint, which LocalTarget.Handle uses.
    sealed class HandleJson:JsonConverter<nint>{
        public override nint Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)=>(nint)reader.GetInt64();
        public override void Write(Utf8JsonWriter writer,nint value,JsonSerializerOptions options)=>writer.WriteNumberValue((long)value);
    }
    static async Task<Result> Forward(string line,Task<string?>? input,bool linked,RoundState? round=null,LocalTarget? assignment=null){
        using var client=new NamedPipeClientStream(".",PipeName,PipeDirection.InOut,PipeFlags);
        try{await client.ConnectAsync(90);}
        catch(TimeoutException){
            using var launch=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"--app-hub"){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,RedirectStandardError=true});
            await client.ConnectAsync(4500);
        }
        if(!GetNamedPipeServerProcessId(client.SafePipeHandle,out int pid)||!SameProgram(pid))
            throw new Exception("Unknown app panel host.");
        if(input?.IsCompleted==true)return new(false,"Assistant disconnected");
        var writer=new StreamWriter(client){AutoFlush=true};
        var reader=new StreamReader(client);
        await writer.WriteLineAsync(JsonSerializer.Serialize(new HubPacket(linked,line,round,assignment,assignmentState?.BeforePage??0),HubJson));
        var reply=reader.ReadLineAsync();
        if(input!=null&&await Task.WhenAny(reply,input)==input){
            await writer.WriteLineAsync("cancel");
        }
        var response=await reply;
        if(response==null)CrashLog.Write("panel-disconnected",null);
        return response==null?new(false,"App panel disconnected. Check for partial changes."):
            JsonSerializer.Deserialize<Result>(response,HubJson)??new(false,"Invalid panel response.");
    }
    static int connections;
    static long idleSince;
    static async Task Serve(NamedPipeServerStream pipe){
        connections++;
        try{
            if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out int pid)||!SameProgram(pid))return;
            var reader=new StreamReader(pipe);
            var writer=new StreamWriter(pipe){AutoFlush=true};
            var received=await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5));
            if(string.IsNullOrEmpty(received)||JsonSerializer.Deserialize<HubPacket>(received,HubJson) is not {Line:not null} packet)return;
            var result=await Execute(packet.Line,false,packet.Linked,reader.ReadLineAsync(),pid,packet.Round,packet.Assignment,packet.BeforePage);
            await writer.WriteLineAsync(JsonSerializer.Serialize(result,HubJson));
        }catch(IOException){/* Peer closed its pipe. */}
        catch(Exception ex){CrashLog.Write("panel-connection",ex);}
        finally{
            pipe.Dispose();
            connections--;
            idleSince=Environment.TickCount64;
        }
    }
    static int RunHub(Application app){
        using var single=new Mutex(false,@"Local\"+PipeName);
        try{if(!single.WaitOne(0))return 0;}catch(AbandonedMutexException){}
        using var shutdown=new CancellationTokenSource();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(_,_)=>{
            if(connections==0&&Environment.TickCount64-idleSince>6000)shutdown.Cancel();
        };
        app.Startup+=async (_,_)=>{
            idleSince=Environment.TickCount64;
            timer.Start();
            try{
                while(!shutdown.IsCancellationRequested){
                    var pipe=new NamedPipeServerStream(PipeName,PipeDirection.InOut,-1,PipeTransmissionMode.Byte,PipeFlags);
                    try{await pipe.WaitForConnectionAsync(shutdown.Token);}
                    catch{pipe.Dispose();throw;}
                    _=Serve(pipe);
                }
            }catch(OperationCanceledException){}
            finally{timer.Stop();app.Shutdown();}
        };
        try{return app.Run();}
        finally{single.ReleaseMutex();}
    }
}
