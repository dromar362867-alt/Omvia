using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Diagnostics;
using System.Text;
using System.Collections.Generic;

static class Win {
    [StructLayout(LayoutKind.Sequential)] public record struct Pt(int X,int Y);
    [StructLayout(LayoutKind.Sequential)] public record struct Box(int Left,int Top,int Right,int Bottom);
    [StructLayout(LayoutKind.Sequential)] struct Mouse { public int x,y; public uint data,flags,time; public UIntPtr info; }
    [StructLayout(LayoutKind.Sequential)] struct Key { public ushort vk,scan; public uint flags,time; public UIntPtr info; }
    [StructLayout(LayoutKind.Explicit)] struct Data { [FieldOffset(0)] public Mouse mouse; [FieldOffset(0)] public Key key; }
    [StructLayout(LayoutKind.Sequential)] struct Input { public uint type; public Data data; }
    [StructLayout(LayoutKind.Sequential)] struct Device { public ushort page,usage; public uint flags; public nint window; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Device[] d,uint count,uint size);
    [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] events,int size);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Pt pt);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint w);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] public static extern nint WindowFromPoint(Pt pt);
    [DllImport("user32.dll")] public static extern nint GetAncestor(nint w,uint flag);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint w);
    [DllImport("user32.dll")] public static extern bool IsIconic(nint w);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(nint w,out uint pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint w,out Box box);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int v);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(nint w,StringBuilder s,int n);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(nint h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(nint h,int index,int style);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(nint h,nint after,int x,int y,int w,int height,uint flags);
    delegate bool Visitor(nint h,nint p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visitor fn,nint data);
    public static nint Handle(Window w)=>new WindowInteropHelper(w).Handle;
    public static void Transparent(Window w){var h=Handle(w);SetStyle(h,-20,GetStyle(h,-20)|0x20|0x08000000|0x80);}
    // Without a system menu style, Windows draws no close button through a transparent frame.
    public static void HideCaptionButtons(Window w){var h=Handle(w);SetStyle(h,-16,GetStyle(h,-16)&~0x80000);SetWindowPos(h,0,0,0,0,0,0x37);}
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(Pt point,uint flags);
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public int Size;public Box Bounds,Work;public uint Flags;}
    [DllImport("user32.dll",EntryPoint="GetMonitorInfoW")] static extern bool GetMonitorInfo(nint monitor,ref MonitorInfo info);
    public static Box WorkAt(Pt point){
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(!GetMonitorInfo(MonitorFromPoint(point,2),ref info))throw new Exception("Monitor unavailable.");
        return info.Work;
    }
    public static Pt Placement(Box work,int width,int height,Pt? avoid){
        int x=work.Left+Math.Max(0,(work.Right-work.Left-width)/2);
        int bottom=Math.Max(work.Top,work.Bottom-height-12);
        int y=avoid==null?work.Top+Math.Max(0,(work.Bottom-work.Top-height)/2):Math.Min(bottom,work.Top+16);
        if(avoid is Pt p&&p.X>=x-12&&p.X<x+width+12&&p.Y>=y-12&&p.Y<y+height+12)y=bottom;
        return new(x,y);
    }
    public static void PlaceOn(Window window,Pt target,bool avoid){
        nint handle=Handle(window);
        var work=WorkAt(target);
        // A cross-monitor move may synchronously change the WPF window's physical size.
        for(int pass=0;pass<2;pass++){
            var b=Bounds(handle);
            var at=Placement(work,b.Right-b.Left,b.Bottom-b.Top,avoid?target:null);
            if(b.Left==at.X&&b.Top==at.Y)return;
            if(!SetWindowPos(handle,0,at.X,at.Y,0,0,0x15))throw new Exception("Cannot position window.");
        }
    }
    public static Pt Position()=>GetCursorPos(out var pt)?pt:throw new Exception("Pointer unavailable");
    public static Box Bounds(nint w)=>GetWindowRect(w,out var b)?b:throw new Exception("Window unavailable");
    public static string Title(nint w){var s=new StringBuilder(512);GetWindowText(w,s,512);return s.ToString();}
    public static uint Pid(nint w){GetWindowThreadProcessId(w,out var pid);return pid;}
    public static bool Down(int k)=>GetAsyncKeyState(k)<0;
    public static bool Held()=>Down(1)||Down(2)||Down(4)||Down(16)||Down(17)||Down(18)||Down(91)||Down(92)||Down(27);
    public static List<nint> VisibleWindows(){
        var result=new List<nint>();
        EnumWindows((h,_)=>{
            if(IsWindowVisible(h)&&!IsIconic(h)&&Title(h).Length>0)result.Add(h);
            return true;
        },0);
        return result;
    }
    public static List<nint> Find(string app,string title,bool includeMinimized=false){
        var result=new List<nint>();
        EnumWindows((h,_)=>{
            try{
                if(!IsWindowVisible(h)||(!includeMinimized&&IsIconic(h)))return true;
                var caption=Title(h);
                if(caption.Length>0&&caption.Contains(title,StringComparison.OrdinalIgnoreCase)){
                    using var p=Process.GetProcessById((int)Pid(h));
                    if(p.ProcessName.Equals(app,StringComparison.OrdinalIgnoreCase))result.Add(h);
                }
            }catch(Exception){}
            return true;
        },0);
        return result;
    }
    [StructLayout(LayoutKind.Sequential)] struct Header {public uint type,size; public nint device,param;}
    [DllImport("user32.dll")] static extern uint GetRawInputData(nint handle,uint command,out Header header,ref uint size,uint headerSize);
    static bool Hardware(nint handle){
        uint size=(uint)Marshal.SizeOf<Header>();
        return GetRawInputData(handle,0x10000005,out var header,ref size,size)==uint.MaxValue || header.device!=0;
    }
    // Raw device activity is only a cancellation signal. No keys or movements are recorded.
    public static void Watch(Window w,Action stop){
        var h=Handle(w);
        HwndSource.FromHwnd(h).AddHook((nint hwnd,int msg,nint wp,nint lp,ref bool handled)=>{
            if(msg==0xff && Hardware(lp))stop();
            return 0;
        });
        Device[] d={new(){page=1,usage=2,flags=0x100,window=h},new(){page=1,usage=6,flags=0x100,window=h}};
        if(!RegisterRawInputDevices(d,2,(uint)Marshal.SizeOf<Device>()))throw new Exception("Takeover detection unavailable");
    }
    public static void Unwatch(){
        Device[] d={new(){page=1,usage=2,flags=1},new(){page=1,usage=6,flags=1}};
        RegisterRawInputDevices(d,2,(uint)Marshal.SizeOf<Device>());
    }
    static void Pair(Input a,Input b){
        uint sent=SendInput(2,new[]{a,b},Marshal.SizeOf<Input>());
        if(sent==1)SendInput(1,new[]{b},Marshal.SizeOf<Input>());
        if(sent!=2)throw new Exception("Windows refused input");
    }
    public static void Click()=>Pair(new(){data=new(){mouse=new(){flags=2}}},new(){data=new(){mouse=new(){flags=4}}});
    public static void Type(char c)=>Pair(new(){type=1,data=new(){key=new(){scan=c,flags=4}}},new(){type=1,data=new(){key=new(){scan=c,flags=6}}});
}
