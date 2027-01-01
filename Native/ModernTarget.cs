using System;
using System.Linq;
using Interop.UIAutomationClient;
using static Win;

// All COM interaction runs on MTA threads. Keep the same UIA client and
// provider elements through approval. Never call SetFocus or restore a window.
sealed class ModernTarget {
    const TreeScope Desc=TreeScope.TreeScope_Descendants;
    const int Name=30005,Type=30003,Document=50030,Button=50000,Edit=50004,Invoke=10000,Value=10002;
    readonly IUIAutomation2 ui;
    readonly IUIAutomationElement root,element;
    readonly IUIAutomationElement? document;
    readonly string framework,automationId,url;
    readonly int[] runtime;
    readonly Request request;
    readonly nint window;
    readonly uint pid;
    nint renderer;
    public string Scope {get;}
    public bool Web=>url!="";
    public bool BrowserFill=>framework=="Chrome"&&request.Action=="fill";
    public sealed class Unverified : Exception {
        public Unverified():base("Sent to browser field. Readback unavailable. Check the page manually. Do not retry."){}
    }
    static bool Browser(string app)=>app.ToLowerInvariant() is "chrome" or "msedge" or "brave" or "vivaldi" or "opera";
    public static ModernTarget? TryBind(Request r,nint h){
        IUIAutomation2 client=new CUIAutomation8();
        client.AutoSetFocus=0;
        client.ConnectionTimeout=2000;
        client.TransactionTimeout=3000;
        // UIA can return E_FAIL while two providers are initializing. Only
        // retry this read before a control has been selected or approved.
        IUIAutomationElement root;
        for(int attempt=0;;attempt++){
            try{root=client.ElementFromHandle(h);break;}
            catch(System.Runtime.InteropServices.COMException e) when(attempt<4&&e.HResult==unchecked((int)0x80004005)){
                System.Threading.Thread.Sleep(125);
            }
        }
        var control=Resolve(client,root,r,Browser(r.App));
        var framework=control.CurrentFrameworkId;
        if(framework=="Win32"&&!Browser(r.App))return null;
        if(framework is not ("Chrome" or "WPF" or "XAML" or "WinUI"))
            throw new Exception("Unsupported automation provider.");
        return new ModernTarget(client,r,h,root,control);
    }
    static IUIAutomationElement Resolve(IUIAutomation2 ui,IUIAutomationElement root,Request request,bool warmUp=false){
        var filter=ui.CreateAndCondition(ui.CreatePropertyCondition(Type,request.Action=="fill"?Edit:Button),
            ui.CreatePropertyCondition(Name,request.Control));
        var matches=root.FindAll(Desc,filter);
        // First UIA access may initialize a browser accessibility tree.
        for(int i=0;warmUp&&matches.Length==0&&i<8;i++){
            System.Threading.Thread.Sleep(150);
            matches=root.FindAll(Desc,filter);
        }
        if(matches.Length!=1)throw new Exception($"Expected one named control, found {matches.Length}.");
        return matches.GetElement(0);
    }
    public Box? MarkerBounds {get;}
    ModernTarget(IUIAutomation2 client,Request r,nint h,IUIAutomationElement owner,IUIAutomationElement control){
        ui=client;request=r;window=h;pid=Pid(h);root=owner;element=control;
        framework=control.CurrentFrameworkId;
        automationId=control.CurrentAutomationId;
        runtime=control.GetRuntimeId();
        if(runtime==null||runtime.Length==0)throw new Exception("Missing control identity.");
        document=AncestorDocument();
        url="";
        Scope=framework;
        if(framework=="Chrome"||Browser(r.App)){
            if(document==null)throw new Exception("Select a page control, not browser chrome.");
            url=DocumentUrl(document);
            if(!Uri.TryCreate(url,UriKind.Absolute,out var page)||page.Scheme is not ("https" or "http" or "file")||
                page.UserInfo!=""||(page.IsFile&&page.IsUnc))
                throw new Exception("Unsupported page address.");
            Safety.Page(page);
            Scope=page.IsFile?"Local page · "+page.LocalPath:page.GetLeftPart(UriPartial.Authority);
        }
        Validate();
        // Optional presentation data only. Keep provider calls on the binding worker.
        if(!IsIconic(h))try{
            var rect=control.CurrentBoundingRectangle;
            MarkerBounds=new Box(rect.left,rect.top,rect.right,rect.bottom);
        }catch(System.Runtime.InteropServices.COMException){}
    }
    string DocumentUrl(IUIAutomationElement doc)=>
        (doc.GetCurrentPattern(Value) as IUIAutomationValuePattern)?.CurrentValue??"";
    IUIAutomationElement? AncestorDocument(){
        IUIAutomationElement? doc=null;
        var walker=ui.RawViewWalker;
        var node=element;
        for(int depth=0;node!=null&&depth<100;depth++,node=walker.GetParentElement(node)){
            var native=node.CurrentNativeWindowHandle;
            if(node.CurrentProcessId!=pid)throw new Exception("Outside approved process.");
            if(native!=0&&GetAncestor(native,2)!=window){
                // Chromium parks the rendering HWND under a hidden host while
                // minimized. Require its pinned document and original UIA root.
                if(!IsIconic(window)||framework!="Chrome"||doc==null||Pid(native)!=pid||
                   node.CurrentClassName!="Chrome_RenderWidgetHostHWND"||(renderer!=0&&renderer!=native))
                    throw new Exception("Outside approved window.");
                renderer=native;
            }
            if(ui.CompareElements(node,root)!=0)return doc;
            if(node.CurrentControlType==50032)throw new Exception("Nested window unsupported.");
            if(node.CurrentControlType==Document){
                if(doc!=null)throw new Exception("Embedded documents unsupported.");
                doc=node;
            }
        }
        throw new Exception("Control detached.");
    }
    object Validate(){
        if(ui.AutoSetFocus!=0||element.CurrentIsEnabled==0||element.CurrentIsPassword!=0||
           element.CurrentHasKeyboardFocus!=0||element.CurrentName!=request.Control||
           element.CurrentAutomationId!=automationId||element.CurrentFrameworkId!=framework||
           element.CurrentControlType!=(request.Action=="fill"?Edit:Button)||
           !runtime.SequenceEqual(element.GetRuntimeId())||
           (element.CurrentIsOffscreen!=0&&!IsIconic(window)))
            throw new Exception("Control changed, focused or unavailable.");
        var doc=AncestorDocument();
        if((doc==null)!=(document==null)||(doc!=null&&(ui.CompareElements(doc,document!)==0||
           (url!=""&&DocumentUrl(doc)!=url))))throw new Exception("Approved document changed.");
        if(request.Action=="invoke"&&element.GetCurrentPattern(Invoke) is IUIAutomationInvokePattern button)
            return button;
        if(request.Action=="fill"&&element.GetCurrentPattern(Value) is IUIAutomationValuePattern field&&
           field.CurrentIsReadOnly==0&&field.CurrentValue=="")return field;
        throw new Exception("Requires a supported button or empty writable field.");
    }
    public bool SameRuntime(int[] id)=>runtime.SequenceEqual(id);
    public string Apply(Action commit,Action checkWindow){
        var current=ui.ElementFromHandle(window);
        if(ui.CompareElements(root,current)==0||ui.CompareElements(element,Resolve(ui,current,request))==0)
            throw new Exception("Approved target changed.");
        var pattern=Validate();
        checkWindow();
        commit();
        if(pattern is IUIAutomationInvokePattern button){
            button.Invoke();
            return "Button invoked. Check the app for its result.";
        }
        var field=(IUIAutomationValuePattern)pattern;
        field.SetValue(request.Text);
        for(int i=0;i<40;i++){
            if(field.CurrentValue==request.Text)return "App field filled and verified.";
            System.Threading.Thread.Sleep(25);
        }
        if(BrowserFill)throw new Unverified();
        throw new Exception("Could not verify text.");
    }
}
