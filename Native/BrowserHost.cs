using System;
using System.IO;
using System.Text.Json;

partial class Program {
    const string BrowserOrigin="chrome-extension://acamccnkoffkfenncmbcndlebhcbpgbo/";
    static int BrowserHost(string[] args){
        if(args[0]!=BrowserOrigin || args.Length>2 ||
            (args.Length==2 && !args[1].StartsWith("--parent-window=",StringComparison.Ordinal)))return 2;
        try{
            using var input=new BinaryReader(Console.OpenStandardInput());
            int size=input.ReadInt32();
            if(size is <1 or >32768)return 2;
            byte[] message=new byte[size];
            input.BaseStream.ReadExactly(message);
            var text=JsonSerializer.Deserialize<string>(message);
            if(string.IsNullOrWhiteSpace(text))return 2;
            // Use the same strict, app-only parser as manual handoff. Never return window data.
            var result=SetupWindow.Helper("paste",text).GetAwaiter().GetResult();
            var output=JsonSerializer.SerializeToUtf8Bytes(new {done=result.StartsWith("Completed. ",StringComparison.Ordinal)});
            using var writer=new BinaryWriter(Console.OpenStandardOutput());
            writer.Write(output.Length);
            writer.Write(output);
            return 0;
        }catch(Exception){return 1;}
    }
}
