using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

internal static class CrashLog {
    static string component="desktop";
    static int fatal;
    public static string Folder=>Path.Combine(Prefs.Dir,"Logs");
    public static void Install(string[] args){
        component=args.Length!=1?"desktop":args[0] switch{
            "--worker"=>"worker","--app-hub"=>"panel","--settings"=>"settings",_=>"desktop"};
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>Fatal("unhandled",e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException+=(_,e)=>Write("task",e.Exception);
    }
    public static void Observe(Application app){
        app.DispatcherUnhandledException+=(_,e)=>Fatal("dispatcher",e.Exception);
    }
    static void Fatal(string kind,Exception? error){
        if(Interlocked.Exchange(ref fatal,1)==0)Write(kind,error);
        // Do not swallow failures or continue input after a crash.
    }
    public static void Write(string kind,Exception? error){
        try{
            var now=DateTime.UtcNow;
            var folder=Directory.CreateDirectory(Folder);
            var cause=error?.GetBaseException();
            // Never serialize an exception, message, file name, UI state or request.
            var frames=cause==null?Array.Empty<string>():new StackTrace(cause,false)
                .GetFrames().Take(20).Select(f=>f.GetMethod())
                .Where(m=>m!=null).Select(m=>m!.DeclaringType?.Name+"."+m.Name).ToArray();
            var json=JsonSerializer.Serialize(new {
                utc=now,component,kind,version=typeof(CrashLog).Assembly.GetName().Version?.ToString(),
                runtime=Environment.Version.ToString(),exception=cause?.GetType().FullName,
                hresult=cause?.HResult,frames
            },new JsonSerializerOptions{WriteIndented=true});
            string file=$"crash-{now:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.json";
            File.WriteAllText(Path.Combine(folder.FullName,file),json);
            foreach(var old in folder.EnumerateFiles("crash-*.json").Where(f=>
                    System.Text.RegularExpressions.Regex.IsMatch(f.Name,@"^crash-\d{8}-\d{6}-\d{7}-[a-f0-9]{32}\.json$"))
                    .OrderByDescending(f=>f.Name).Skip(20))old.Delete();
        }catch(Exception){/* Logging is best effort, including on read-only disks. */}
    }
}
