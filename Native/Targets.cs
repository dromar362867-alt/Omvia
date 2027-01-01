using System;
using System.Windows.Automation;
using System.Runtime.InteropServices;
using System.Text;
using static Win;

// Hold a reference to the approved control instead of dispatching to whichever
// application happens to be under the pointer when Windows processes input.
sealed class ApprovedButton {
    readonly AutomationElement element;
    readonly InvokePattern invoke;
    readonly System.Windows.Rect rect;
    public readonly string Name;
    public ApprovedButton(Pt point,nint target){
        element=AutomationElement.FromPoint(new System.Windows.Point(point.X,point.Y));
        // Resolve the UI Automation ancestry as well as the screen coordinate.
        var root=AutomationElement.FromHandle(target);
        var ancestor=element;
        for(int i=0;i<100&&ancestor!=null&&!ancestor.Equals(root);i++)
            ancestor=TreeWalker.RawViewWalker.GetParent(ancestor);
        if(ancestor==null||!ancestor.Equals(root))throw new Exception("Control does not belong to the selected window");
        var info=element.Current;
        Name=info.Name;
        rect=info.BoundingRectangle;
        if(info.ControlType!=ControlType.Button||!info.IsEnabled||info.IsOffscreen||info.IsPassword||string.IsNullOrWhiteSpace(Name)||
           !element.TryGetCurrentPattern(InvokePattern.Pattern,out object pattern))
            throw new Exception("No named, invokable control here. No click sent.");
        invoke=(InvokePattern)pattern;
    }
    public void Activate(Pt point,Action check){
        var current=AutomationElement.FromPoint(new System.Windows.Point(point.X,point.Y));
        var info=current.Current;
        if(!element.Equals(current)||info.ControlType!=ControlType.Button||info.IsOffscreen||!info.IsEnabled||info.IsPassword||
            info.BoundingRectangle!=rect||info.Name!=Name)
            throw new Exception("The approved control changed");
        check();
        invoke.Invoke();
    }
}

// Use the original editor handle for every character. Never redirect to
// global keyboard input when focus changes or a Windows message fails.
sealed class NotepadEditor {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(nint h,StringBuilder name,int length);
    [DllImport("user32.dll")] static extern bool ScreenToClient(nint h,ref Pt p);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint SendMessageTimeout(nint h,uint msg,nint w,nint l,uint flags,uint ms,out nint result);
    [StructLayout(LayoutKind.Sequential)] struct Gui {
        public uint size,flags;
        public nint active,focus,capture,menu,move,caret;
        public Box rect;
    }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread,ref Gui info);
    readonly nint window,handle;
    readonly uint thread,pid;
    readonly AutomationElement editor;
    readonly TextPattern pattern;
    readonly Box bounds;
    public readonly Pt Point;
    public NotepadEditor(nint window){
        this.window=window;
        editor=AutomationElement.FromHandle(window).FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document))
            ??throw new Exception("No Notepad document");
        handle=editor.Current.NativeWindowHandle;
        var className=new StringBuilder(64);
        GetClassName(handle,className,64);
        if(handle==0||className.ToString() is not ("RichEditD2DPT" or "Edit" or "RichEdit20W"))
            throw new Exception("Unsupported editor. Use Windows Notepad.");
        thread=GetWindowThreadProcessId(handle,out pid);
        bounds=Bounds(handle);
        pattern=(TextPattern)editor.GetCurrentPattern(TextPattern.Pattern);
        Point=new Pt(bounds.Left+26,bounds.Top+20);
        VerifyBlank();
    }
    internal static bool ExactText(nint length,string sample,string expected)=>
        length==expected.Length&&sample.TrimEnd('\r','\n')==expected;
    public void VerifyBlank(){
        if(editor.Current.IsPassword||!editor.Current.IsEnabled||editor.Current.IsOffscreen||
            !editor.Current.BoundingRectangle.Contains(Point.X,Point.Y)||!editor.Equals(AutomationElement.FromHandle(handle)))
            throw new Exception("Editor changed or unavailable");
        // WM_GETTEXTLENGTH checks the entire editor, including text after leading blank lines.
        if(!ExactText(Send(0x000E,0),pattern.DocumentRange.GetText(4),""))
            throw new Exception("Use an empty Notepad tab");
    }
    void Guard(bool focus){
        if(GetWindowThreadProcessId(handle,out var id)!=thread||id!=pid||Pid(window)!=pid||
           GetAncestor(handle,2)!=window||GetForegroundWindow()!=window||WindowFromPoint(Point)!=handle||
           !IsWindowVisible(handle)||Bounds(handle)!=bounds)
            throw new Exception("Editor changed or is covered");
        var state=new Gui{size=(uint)Marshal.SizeOf<Gui>()};
        if(focus&&(!GetGUIThreadInfo(thread,ref state)||state.focus!=handle))
            throw new Exception("Editor lost focus");
    }
    nint Send(uint message,nint value,nint point=0){
        if(SendMessageTimeout(handle,message,value,point,0x22,200,out var result)==0)
            throw new Exception("Editor unavailable. Check the document before retrying.");
        return result;
    }
    public void Click(Action check){
        VerifyBlank();
        Pt local=Point;
        if(!ScreenToClient(handle,ref local))throw new Exception("Editor unavailable");
        int coords=local.X|(local.Y<<16);
        check();
        Guard(false);
        try{Send(0x201,1,coords);}
        finally{if(Pid(handle)==pid)Send(0x202,0,coords);}
    }
    public void Type(char c){
        Guard(true);
        Send(0x102,c,1);
    }
    public bool Matches(string text){
        Guard(true);
        // EM_GETSEL returns start/end in the low/high words for these short drafts.
        if(Send(0xB0,0)!=(text.Length|(text.Length<<16)))return false;
        return ExactText(Send(0x000E,0),pattern.DocumentRange.GetText(124),text);
    }
}
