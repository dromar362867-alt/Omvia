using System;
using System.Threading;
using System.Windows.Automation;

// One approved scroll step or zoom change through UI Automation. Never simulates input.
// The caller owns Safety, window guards, approval and the overall timeout.
sealed class Navigation {
    sealed class Refused(string message):Exception(message);
    readonly record struct State(string Id,ControlType Type,System.Windows.Rect Rect,Win.Box Window,double Now,double Low,double High);
    readonly nint hwnd;
    readonly uint pid;
    readonly string action,control;
    readonly int value;
    readonly BasePattern pattern;
    readonly State state;
    public string Description {get;}

    public static Navigation Resolve(nint hwnd,uint pid,string action,string control,int value){
        try{return new(hwnd,pid,action,control,value);}
        catch(Exception error) when(error is not Refused){
            // Provider errors can carry app content, so they are not passed on.
            throw new Refused("Control unavailable. Nothing was changed.");
        }
    }

    Navigation(nint hwnd,uint pid,string action,string control,int value){
        bool allowed=action switch{
            "scroll"=>value is 1 or -1,
            "drag"=>value is >=0 and <=100&&control is "Zoom" or "Magnification" or "تكبير",
            _=>false
        };
        if(!allowed||string.IsNullOrWhiteSpace(control))throw new Refused("Unsupported navigation request.");
        (this.hwnd,this.pid,this.action,this.control,this.value)=(hwnd,pid,action,control,value);
        bool scroll=action=="scroll";

        if(Win.Pid(hwnd)!=pid)throw new Refused("Target window changed.");
        var window=Win.Bounds(hwnd);
        var root=AutomationElement.FromHandle(hwnd);
        Condition type=scroll
            ?new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.List),
                new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Pane))
            :new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Slider);
        var found=root.FindAll(TreeScope.Descendants,new AndCondition(type,
            new PropertyCondition(AutomationElement.NameProperty,control),
            new PropertyCondition(scroll?AutomationElement.IsScrollPatternAvailableProperty:AutomationElement.IsRangeValuePatternAvailableProperty,true)));
        if(found.Count!=1)throw new Refused("Expected exactly one matching control.");

        var element=found[0];
        var info=element.Current;
        var rect=info.BoundingRectangle;
        if(info.ProcessId!=pid||info.Name!=control||!info.IsEnabled||info.IsOffscreen||info.IsPassword||
           element.GetRuntimeId() is not {Length:>0} id)
            throw new Refused("Control is not available for navigation.");
        // Positive comparisons so an empty or NaN rectangle is refused.
        if(!(rect.Width>0&&rect.Height>0&&rect.Left>=window.Left&&rect.Top>=window.Top&&
             rect.Right<=window.Right&&rect.Bottom<=window.Bottom))
            throw new Refused("Control is outside the target window.");

        var parent=TreeWalker.RawViewWalker.GetParent(element);
        for(int i=0;i<100&&parent!=null&&!parent.Equals(root);i++){
            if(parent.Current.ControlType==ControlType.Document)throw new Refused("Controls inside documents are not supported.");
            parent=TreeWalker.RawViewWalker.GetParent(parent);
        }
        if(parent==null||!parent.Equals(root))throw new Refused("Control does not belong to the target window.");

        double now,low,high;
        if(scroll){
            var scroller=(ScrollPattern)element.GetCurrentPattern(ScrollPattern.Pattern);
            var current=scroller.Current;
            (now,low,high)=(current.VerticalScrollPercent,current.VerticalViewSize,100);
            if(!current.VerticallyScrollable||now is not (>=0 and <=100)||low is not (>0 and <100))
                throw new Refused("Control cannot scroll vertically.");
            if(value>0?now>=100:now<=0)throw new Refused("Control is already at that end.");
            pattern=scroller;
            Description=Prefs.Current.Arabic?$"تمرير {control} صفحة {(value>0?"لأسفل":"لأعلى")}":$"Scroll \"{control}\" {(value>0?"down":"up")} one page";
        }else{
            var range=(RangeValuePattern)element.GetCurrentPattern(RangeValuePattern.Pattern);
            var current=range.Current;
            (now,low,high)=(current.Value,current.Minimum,current.Maximum);
            if(current.IsReadOnly||!double.IsFinite(low)||!double.IsFinite(high)||!(low<high&&now>=low&&now<=high))
                throw new Refused("Slider has no usable range.");
            if(value<low||value>high)throw new Refused("Value is outside the slider range.");
            pattern=range;
            Description=Prefs.Current.Arabic?$"تغيير {control} من {now:0.##} إلى {value}":$"Set \"{control}\" from {now:0.##} to {value} (range {low:0.##} to {high:0.##})";
        }
        state=new(string.Join(".",id),info.ControlType,rect,window,now,low,high);
    }

    public string Apply(Action beforeCommit){
        var fresh=Resolve(hwnd,pid,action,control,value);
        if(fresh.state!=state)throw new Refused("The approved control changed. Nothing was sent.");
        beforeCommit();
        try{
            if(fresh.pattern is ScrollPattern scroller)
                scroller.ScrollVertical(value>0?ScrollAmount.LargeIncrement:ScrollAmount.LargeDecrement);
            else ((RangeValuePattern)fresh.pattern).SetValue(value);
            // Allow one layout pass and read back once. Never replay a dispatch.
            Thread.Sleep(180);
            if(fresh.Reached())return action=="scroll"?"Scroll verified.":"Slider value verified.";
        }catch(Exception){}
        throw new Refused("Sent once, but the result could not be verified. Check the app before trying again.");
    }

    bool Reached(){
        if(pattern is not ScrollPattern scroller)return ((RangeValuePattern)pattern).Current.Value==value;
        double now=scroller.Current.VerticalScrollPercent;
        // NoScroll is -1 and must not pass as upward movement.
        return now is >=0 and <=100&&(value>0?now>state.Now:now<state.Now);
    }
}
