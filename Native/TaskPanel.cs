using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;

sealed partial class GlassPanel {
    internal static string Local(string s)=>!Prefs.Current.Arabic?s:s switch{
        "Review"=>"مراجعة","Allow once"=>"سماح مرة","Deny"=>"رفض","Stop"=>"إيقاف","Resume"=>"متابعة",
        "Pause"=>"إيقاف مؤقت","Checklist"=>"الخطوات","Watch app"=>"مشاهدة","Edit instructions"=>"تعديل التعليمات",
        "Send & stop"=>"أرسل وأوقف","Back"=>"رجوع","Stop all"=>"إيقاف الكل","Collapse panel"=>"طي اللوحة",
        "Now"=>"الآن","Next"=>"التالي","Done"=>"تم","Paused"=>"متوقف","Stopped"=>"توقف","Failed"=>"فشل",_=>s};
    public readonly CheckBox Repeat=new(){Visibility=Visibility.Collapsed,Foreground=Brand.Ivory,Margin=new Thickness(2,9,2,4),
        Content=Prefs.T("Allow the next identical move here once within 20 s · Stop revokes","اسمح بالحركة نفسها هنا مرة خلال ٢٠ ثانية · أوقف للإلغاء")};
    readonly long began=Environment.TickCount64;
    readonly TextBlock clock=Ui.Text("0:00",12);
    public void Elapsed(){
        var t=TimeSpan.FromMilliseconds(Environment.TickCount64-began);
        var value=$"{(int)t.TotalMinutes}:{t.Seconds:00}";
        if(clock.Text!=value){clock.Text=value;dock?.Progress();}
    }
    public void Reveal(){
        if(appSlot!=0){dock?.Fold(false);return;}
        if(IsVisible){WindowState=WindowState.Normal;Topmost=true;}
    }
    readonly Button expand=Control("Checklist",82,Tint(20,197,201,176),Brand.Ivory);
    readonly Button guide=Control("Edit instructions",34,Tint(34,197,201,176),Brand.Ivory,
        "M1 10 L10 1 L13 4 L4 13 L0 14 Z M8 3 L11 6");
    readonly Button send=Control("Send & stop",116,Brand.Ivory,Brand.Ink);
    readonly Button back=Control("Back",62,Tint(20,197,201,176),Brand.Ivory);
    readonly StackPanel items=new();
    readonly ScrollViewer list=new(){MaxHeight=178,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    System.Speech.Recognition.SpeechRecognitionEngine? listener;
    readonly Button mic=Control("Dictate",88,Tint(34,197,201,176),Brand.Ivory);
    void StopVoice(){
        var engine=listener;listener=null;
        mic.Content=Prefs.T("Dictate","إملاء");
        AutomationProperties.SetName(mic,(string)mic.Content);
        if(engine==null)return;
        try{engine.RecognizeAsyncCancel();}catch(Exception){}
        try{engine.Dispose();}catch(Exception){}
    }
    void Dictate(){
        if(listener!=null){StopVoice();hint.Text=Prefs.T("Review the draft before sending.","راجع المسودة قبل الإرسال.");return;}
        if(ended||!Editing||!connected)return;
        try{
            var engine=listener=new System.Speech.Recognition.SpeechRecognitionEngine();
            engine.LoadGrammar(new System.Speech.Recognition.DictationGrammar());
            engine.SetInputToDefaultAudioDevice();
            engine.SpeechRecognized+=(_,e)=>Dispatcher.BeginInvoke(()=>{
                if(listener!=engine||ended||!Editing)return;
                var updated=(draft.Text+" "+e.Result.Text).Trim();
                if(updated.Length<=draft.MaxLength)draft.Text=updated;
                else hint.Text=Prefs.T("Draft too long. Check before sending.","المسودة طويلة جدًا. راجع النص.");
            });
            engine.RecognizeCompleted+=(_,e)=>Dispatcher.BeginInvoke(()=>{
                if(listener!=engine)return;
                StopVoice();
                hint.Text=e.Error==null?Prefs.T("Check the draft before sending.","راجع المسودة قبل الإرسال."):
                    Prefs.T("Dictation unavailable. Type instead.","الإملاء غير متاح. اكتب التعليمات.");
            });
            mic.Content=Prefs.T("Stop mic","إيقاف");
            AutomationProperties.SetName(mic,(string)mic.Content);
            hint.Text=Prefs.T("Listening locally · one phrase · ","الاستماع محليًا · عبارة واحدة · ")+engine.RecognizerInfo.Culture.DisplayName;
            engine.RecognizeAsync(System.Speech.Recognition.RecognizeMode.Single);
        }catch(Exception){
            StopVoice();hint.Text=Prefs.T("No Windows recognizer or microphone. Type or use Win + H.","تعذر استخدام الميكروفون. اكتب أو استخدم Win + H.");
        }
    }
    readonly StackPanel editor=new(){Visibility=Visibility.Collapsed};
    readonly TextBox draft=new(){MaxLength=1000,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MinHeight=60,MaxHeight=100,
        Padding=new Thickness(9,6,9,6),BorderThickness=new Thickness(0),FontSize=15,
        Foreground=Brand.Ivory,CaretBrush=Brand.Ivory,Background=Tint(190,10,11,9)};
    readonly TextBlock help=Ui.Text("Ctrl + Enter to send",13);
    readonly TextBlock hint=Ui.Text("",12);
    readonly List<int> registered=new();
    string[] steps=Array.Empty<string>();
    int current;
    int appSlot;
    public void Committing(){
        Status.Text=Prefs.T("Sending","جارٍ الإرسال");
        Pause.Visibility=guide.Visibility=Stop.Visibility=Visibility.Collapsed;
    }
    bool expanded=true,waiting,live,ended,connected;
    public bool Editing=>editor.Visibility==Visibility.Visible;
    public event Action<string>? Command;
    public event Action<string>? Submit;
    public int StepNumber=>current+1;

    readonly TextBlock caution=Ui.Text("",13.5,Brand.Amber);
    public void Warn(string reason){
        if(reason=="")return;
        caution.Text="⚠  "+(!Prefs.Current.Arabic?reason:reason switch{
            _ when reason.StartsWith("Unverified")=>"نص خارجي غير موثوق. تحقق من التطبيق والعنصر والطلب كاملًا. قد ترسل الصفحة البيانات فورًا.",
            _ when reason.StartsWith("A page")=>"قد ترسل الصفحة البيانات أو تغيّر حالتها فورًا. راجع الموقع والعنصر والنص وتأكد أن الاستبدال آمن.",
            _ when reason.StartsWith("Desktop")=>"سيغيّر النقر التركيز ويفعّل زرًا. تحقق من اسمه وموضعه. لا يمكن التراجع هنا.",
            _ when reason.StartsWith("This button")=>"قد يحفظ الزر بيانات أو يغيّر العرض أو يتصل بخدمة. تحقق من أثره.",
            _ when reason.StartsWith("This field")=>"قد يُحفظ النص أو يرسل تلقائيًا. تحقق من القيمة والوجهة.",
            _=>reason});
        caution.Visibility=Visibility.Visible;
        ApprovalLabel("Review");
    }
    public void ApprovalLabel(string label){
        label=Local(label);
        Allow.Content=Allow.ToolTip=label;
        AutomationProperties.SetName(Allow,label);
    }
    UIElement Layout(){
        var layout=new StackPanel();
        layout.Children.Add(row);
        caution.TextWrapping=TextWrapping.Wrap;
        caution.FontWeight=FontWeights.SemiBold;
        caution.Margin=new Thickness(3,6,3,3);
        caution.Visibility=Visibility.Collapsed;
        layout.Children.Add(caution);
        layout.Children.Add(details);
        layout.Children.Add(Repeat);
        clock.Opacity=.9;
        layout.Children.Add(clock);
        list.Content=items;
        list.Margin=new Thickness(0,10,0,0);
        layout.Children.Add(list);
        var line=new DockPanel{Margin=new Thickness(0,8,0,0)};
        DockPanel.SetDock(send,Dock.Right);line.Children.Add(send);
        DockPanel.SetDock(back,Dock.Right);line.Children.Add(back);

        StopVoice();
        mic.ToolTip=Prefs.T("Use the Windows microphone for one phrase","استخدم الميكروفون لعبارة واحدة");
        mic.Click+=(_,_)=>Dictate();
        DockPanel.SetDock(mic,Dock.Left);line.Children.Add(mic);
        editor.IsVisibleChanged+=(_,_)=>{if(!editor.IsVisible)StopVoice();};
        line.Children.Add(help);
        editor.Margin=new Thickness(0,11,0,0);
        var field=new Grid();
        var prompt=Ui.Text(Prefs.T("What should "+agent+" do differently?","ما الذي تريد تغييره؟"),15,Brand.Mist);
        prompt.Margin=new Thickness(12,9,8,0);
        prompt.VerticalAlignment=VerticalAlignment.Top;
        prompt.FontWeight=FontWeights.Normal;
        prompt.IsHitTestVisible=false;
        draft.TextChanged+=(_,_)=>prompt.Visibility=draft.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        var well=new Border{CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1),BorderBrush=Tint(90,197,201,176),Background=draft.Background,Child=draft};
        draft.Background=Brushes.Transparent;
        field.Children.Add(well);field.Children.Add(prompt);
        editor.Children.Add(field);editor.Children.Add(line);
        layout.Children.Add(editor);
        hint.Margin=new Thickness(4,8,0,2);
        hint.FontWeight=FontWeights.Normal;
        hint.TextWrapping=TextWrapping.Wrap;
        layout.Children.Add(hint);
        AutomationProperties.SetName(draft,"Instructions");
        expand.Click+=(_,_)=>ToggleList();
        guide.Click+=(_,_)=>Command?.Invoke("edit");
        back.Click+=(_,_)=>CloseEditor();
        send.Click+=(_,_)=>SendDraft();
        draft.TextChanged+=(_,_)=>send.IsEnabled=!string.IsNullOrWhiteSpace(draft.Text);
        send.IsEnabled=false;
        draft.PreviewKeyDown+=(_,e)=>{
            if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.Control){
                e.Handled=true;SendDraft();
            }
        };
        Pause.ToolTip="Pause   Ctrl+Alt+P";
        Resume.ToolTip="Resume   Ctrl+Alt+R";
        Stop.ToolTip="Stop   Esc";
        guide.ToolTip=Prefs.T("Edit instructions · Ctrl+Alt+I · Win+H to dictate","تعديل التعليمات · Win+H للإملاء");
        expand.ToolTip="Toggle steps   Ctrl+Alt+L";
        return layout;
    }
    void SendDraft(){
        if(Editing&&connected&&!ended&&!string.IsNullOrWhiteSpace(draft.Text))
            Submit?.Invoke(draft.Text.Trim());
    }
    public void OpenEditor(){
        if(ended)return;
        if(appSlot!=0)details.Visibility=Visibility.Collapsed;
        editor.Visibility=Visibility.Visible;
        Allow.IsEnabled=Resume.IsEnabled=false;
        list.Visibility=Visibility.Collapsed;
        expand.IsEnabled=false;
        hint.Visibility=Visibility.Visible;
        hint.Text=Prefs.Current.Arabic?(connected?"الإرسال يوقف الإجراء ويعيد تعليماتك للمساعد. الرجوع يحفظ المسودة.":"عرض تجريبي فقط."):connected?"Send ends this action and returns your note to "+agent+". Back keeps the draft.":
            "Standalone demo. Connect through Codex or Claude Code to send instructions.";
        mic.Visibility=connected?Visibility.Visible:Visibility.Collapsed;
        send.Visibility=connected?Visibility.Visible:Visibility.Collapsed;
        help.Text=connected?Prefs.T("Ctrl + Enter","Ctrl + Enter"):Prefs.T("Preview only","معاينة فقط");
        var host=appSlot==0?this:(Window)dock!;
        host.Activate();
        Dispatcher.BeginInvoke(()=>{
            if(!Editing||ended)return;
            draft.Focus();
            Keyboard.Focus(draft);
            if(!host.IsActive||!draft.IsKeyboardFocusWithin)
                hint.Text="Click the instruction box before typing. The task will stay paused.";
        });
    }
    void CloseEditor(){
        if(appSlot!=0&&!live)details.Visibility=Visibility.Visible;
        StopVoice();
        editor.Visibility=Visibility.Collapsed;
        Allow.IsEnabled=Resume.IsEnabled=expand.IsEnabled=true;
        DrawSteps();
    }
    public void ToggleList(){
        if(Editing||ended)return;
        expanded=!expanded;
        DrawSteps();
    }
    public void Plan(string[] labels,int index,bool link){
        steps=labels;current=index;connected=link;
        DrawSteps();
    }
    public void Advance(int next){
        if(next<=current||next>=steps.Length)return;
        current=next;DrawSteps();
    }
    void DrawSteps(string? final=null){
        if(steps.Length==0||Editing)return;
        expand.Content=(Prefs.Current.Arabic?$"{current+1}/{steps.Length}  ":$"{current+1} of {steps.Length}  ")+(expanded?"⌃":"⌄");
        expand.FontSize=13;
        if(appSlot!=0){
            expand.Content=$"{current+1}/{steps.Length}  "+(expanded?"\u2303":"\u2304");
            expand.FontSize=12;
            expand.ToolTip=expanded?Prefs.T("Hide steps","إخفاء الخطوات"):Prefs.T("Show steps","عرض الخطوات");
        }
        list.Visibility=hint.Visibility=expanded?Visibility.Visible:Visibility.Collapsed;
        hint.Text=Prefs.Current.Arabic?"Ctrl+Alt+P إيقاف مؤقت    Ctrl+Alt+R متابعة    Esc إيقاف":"Ctrl+Alt+P  Pause     Ctrl+Alt+R  Resume     Ctrl+Alt+I  Guide     Ctrl+Alt+L  Steps     Esc  Stop";
        if(appSlot!=0)hint.Text=Prefs.T("App only  ·  Use this panel to control this action.","تطبيق واحد · استخدم هذه اللوحة للتحكم.");
        hint.Text+="   ·   Ctrl+Alt+"+Prefs.Current.Key+" "+Local("Stop");
        if(unavailable!="")hint.Text+="   ·   Unavailable "+unavailable;
        if(!expanded)return;
        items.Children.Clear();
        // Ivory is now, sage is done, amber is paused, coral failed. Each state also has its own word or tick.
        static Color Of(Brush brush)=>((SolidColorBrush)brush).Color;
        var accent=Of(waiting?Brand.Amber:Brand.Ivory);
        var sage=Of(Brand.Sage);
        var separator=new Border{Height=1,Background=Tint(48,197,201,176),Margin=new Thickness(0,0,0,5)};
        items.Children.Add(separator);
        for(int i=0;i<steps.Length;i++){
            bool done=i<current||i==current&&final=="Done",now=i==current&&!done;
            var color=done?sage:now?final=="Failed"?Of(Brand.Coral):accent:Of(Brand.Mist);
            var ink=new SolidColorBrush(color);
            var line=new DockPanel{Margin=new Thickness(10,4,11,4)};
            var mark=Ui.Text(done?"✓":(i+1).ToString(),13,done?Ui.Dark:ink);
            mark.HorizontalAlignment=HorizontalAlignment.Center;
            var badge=new Border{Width=23,Height=23,CornerRadius=new CornerRadius(12),
                BorderBrush=ink,BorderThickness=new Thickness(now?2:1),Background=done?ink:Brushes.Transparent,
                Child=mark,Margin=new Thickness(0,0,12,0)};
            line.Children.Add(badge);
            if(now){
                var tag=Ui.Text(Local(final??(waiting?"Paused":live?"Now":"Next")),13,ink);
                DockPanel.SetDock(tag,Dock.Right);line.Children.Add(tag);
            }
            var text=Ui.Text(steps[i],14.5,i>current?Brand.Mist:Brand.Ivory);
            text.FontWeight=now?FontWeights.SemiBold:FontWeights.Normal;
            text.TextTrimming=TextTrimming.CharacterEllipsis;
            text.Margin=new Thickness(0,0,8,0);
            text.ToolTip=steps[i];
            line.Children.Add(text);
            var box=new Border{CornerRadius=new CornerRadius(11),Child=line,BorderThickness=new Thickness(1),
                Background=now?Tint(24,color.R,color.G,color.B):Brushes.Transparent,
                BorderBrush=now?Tint(72,color.R,color.G,color.B):Brushes.Transparent};
            if(i<steps.Length-1){
                var stem=new Border{Width=1.3,Height=10,HorizontalAlignment=HorizontalAlignment.Left,
                    Margin=new Thickness(22,-5,0,-5),Background=done?Brand.Sage:Tint(110,185,189,166)};
                items.Children.Add(box);items.Children.Add(stem);
            }else items.Children.Add(box);
            if(now)Dispatcher.BeginInvoke(()=>box.BringIntoView());
        }
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint h,int id);
    readonly Dictionary<int,string> actions=new(){{27,"stop"},{'P',"pause"},{'R',"resume"},{'I',"edit"},{'L',"list"},{Prefs.Current.Key[0],"stop"}};
    public void BindKeys(){
        var h=Win.Handle(this);
        HwndSource.FromHwnd(h).AddHook((nint w,int message,nint wp,nint lp,ref bool handled)=>{
            if(message==0x312&&registered.Contains((int)wp)&&!ended){
                handled=true;Command?.Invoke(actions[(int)wp]);
            }
            return 0;
        });
        foreach(var key in actions.Keys)
            if(RegisterHotKey(h,key,key==27?0x4000u:0x4003u,(uint)key))registered.Add(key);
        if(registered.Count!=actions.Count){
            unavailable=string.Join(", ",System.Linq.Enumerable.Select(
                System.Linq.Enumerable.Where(actions.Keys,k=>!registered.Contains(k)),k=>k==27?"Esc (using fallback)":"Ctrl+Alt+"+(char)k));
            DrawSteps();
        }
    }
    string unavailable="";
    public void UnbindKeys(){
        foreach(var key in registered)UnregisterHotKey(Win.Handle(this),key);
        registered.Clear();
    }
    public void EndPlan(string final){
        ended=true;
        StopVoice();
        editor.Visibility=Visibility.Collapsed;
        draft.Clear();
        guide.Visibility=expand.Visibility=Visibility.Collapsed;
        DrawSteps(final);
        hint.Visibility=Visibility.Collapsed;
    }
}
