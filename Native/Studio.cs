using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using static Prefs;

sealed partial class SetupWindow {
    Window? studio;
    Action? stopStudio;
    static string StudioName=>T("Open workspace","مساحة العمل");
    void OpenStudio()=>OpenStudio(Win.VisibleWindows);
    void OpenStudio(Func<List<nint>> sourcesForWatch,Func<string[]>? windowsNames=null){
        if(studio!=null){studio.WindowState=WindowState.Normal;studio.Activate();return;}
        var host=studio=new Window{Owner=this,Title=T("Omvia · Workspace","أومفيا · مساحة العمل"),
            Width=Math.Min(720,SystemParameters.WorkArea.Width),Height=Math.Min(800,SystemParameters.WorkArea.Height),
            Background=Background,FontFamily=FontFamily,FlowDirection=FlowDirection,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var page=new StackPanel{Margin=new Thickness(23,12,23,10)};
        var shell=new DockPanel();host.Content=shell;
        var heading=new DockPanel();
        heading.Children.Add(new Image{Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Omvia-symbol.png")),Width=40,Margin=new Thickness(0,0,10,0)});
        heading.Children.Add(Label(T("Omvia workspace","مساحة عمل أومفيا"),23,true));page.Children.Add(heading);
        var buildLabel=Label("3.0.0 Beta 2 · M10",13);
        buildLabel.FlowDirection=FlowDirection.LeftToRight;
        buildLabel.Margin=new Thickness(12,0,12,0);
        buildLabel.HorizontalAlignment=HorizontalAlignment.Right;
        heading.Children.Add(buildLabel);
        var shortcuts=Row(page);
        StackPanel Section(string title,string description){
            var group=new StackPanel();
            page.Children.Add(new Border{Background=card,Padding=new Thickness(15,10,15,10),CornerRadius=new CornerRadius(18),
                Margin=new Thickness(0,10,0,0),Child=group});
            group.Children.Add(Label(title,17,true));group.Children.Add(Label(description,13));return group;
        }
        WrapPanel Row(StackPanel group){
            var row=new WrapPanel{Margin=new Thickness(0,6,0,0)};group.Children.Add(row);return row;
        }
        var assist=Section(T("Assistant","المساعد"),T("Choose Listen on / off to start. Say “stop” to interrupt, or “correct” and a new draft. Say “Omvia” first if the name option is on. Stop always works without the name. Voice cannot approve. Watch again after interrupting.",
            "اختر تشغيل / إيقاف الاستماع للبدء. قل «توقف» للمقاطعة، أو «صحح» ثم المسودة الجديدة. ابدأ بكلمة «أومفيا» إذا كان خيار الاسم مفعّلًا. الصوت لا ينفّذ أي إجراء؛ اختر راقب مجددًا بعد المقاطعة."));
        var micState=Label("",14,true);
        var launcher=Section(T("Open an app","افتح تطبيقًا"),T("Search installed apps. Select a supported app and choose Open, or browse All Windows apps. Refresh windows before Watch.",
            "اكتب لتصفية التطبيقات المدعومة المثبتة، وحدد تطبيقًا ثم اختر فتح. بعدها حدّث النوافذ وحدد التطبيق لمراقبته."));
        var search=Input(launcher,T("Search installed apps","ابحث في التطبيقات المثبتة"),60);
        search.ToolTip=AutomationProperties.GetName(search);
        var found=Label(T("Finding installed apps…","البحث عن التطبيقات المثبتة…"),13);launcher.Children.Add(found);
        var apps=new ListBox{MaxHeight=130,FontSize=14,Margin=new Thickness(0,6,0,0),BorderThickness=new Thickness(0),
            Background=System.Windows.Media.Brushes.Transparent,Foreground=ink,Visibility=Visibility.Collapsed};
        AutomationProperties.SetName(apps,T("Installed apps","التطبيقات المثبتة"));launcher.Children.Add(apps);
        var opening=Row(launcher);
        string[]? installed=null;
        var suggestions=Label("",13);
        launcher.Children.Add(suggestions);
        Task<string[]>? names=null;
        async Task ShowMatches(string query){
            suggestions.Text="";
            if(query.Length<2)return;
            try{
                names??=Task.Run(windowsNames??LaunchCatalog.WindowsNames);
                var entries=await names;
                if(search.Text.Trim()!=query||studio!=host)return;
                var matches=entries.Where(n=>n.Contains(query,StringComparison.OrdinalIgnoreCase)).Take(5).ToArray();
                if(matches.Length!=0)suggestions.Text=T("Open manually in All Windows apps","افتح يدويًا من كل تطبيقات Windows")+" · "+string.Join(" · ",matches);
            }catch(Exception){ /* The Windows folder remains available for manual search. */ }
        }
        void Filter(){
            if(installed==null)return;
            var query=search.Text.Trim();
            // New items each time, so a filtered-out app can never stay selected.
            var items=installed.Where(k=>query.Length==0||LaunchCatalog.Matches(k,query))
                .Select(k=>new ListBoxItem{Content=LaunchCatalog.Label(k),Tag=k}).ToArray();
            apps.ItemsSource=items;apps.Visibility=items.Length==0?Visibility.Collapsed:Visibility.Visible;
            _=ShowMatches(query);
            found.Text=items.Length==0?T("No direct launch. Try All Windows apps.","لا يتوفر فتح مباشر. جرّب كل تطبيقات Windows."):T("Apps found · ","التطبيقات · ")+items.Length;
        }
        async Task LoadApps(){
            try{installed=await Task.Run(()=>LaunchCatalog.Search(""));Filter();}
            catch(Exception){found.Text=T("Could not list apps. Try All Windows apps.","تعذر عرض التطبيقات. جرّب كل تطبيقات Windows.");}
        }
        search.TextChanged+=(_,_)=>Filter();
        var watch=Section(T("1   Watch","١   راقب"),T("Choose one open window. Only common control names are listed. No screenshots.","اختر نافذة مفتوحة. تُعرض أسماء العناصر الشائعة فقط دون صور."));
        var windows=new ComboBox{Padding=new Thickness(7),FontSize=14,Margin=new Thickness(0,6,0,0)};
        AutomationProperties.SetName(windows,T("Choose a window","اختر نافذة"));watch.Children.Add(windows);
        var sources=Row(watch);
        var fields=new ComboBox{Padding=new Thickness(7),FontSize=14,Margin=new Thickness(0,5,0,0),Visibility=Visibility.Collapsed};
        AutomationProperties.SetName(fields,T("Visible controls","العناصر المرئية"));watch.Children.Add(fields);
        var guide=Row(watch);
        var follow=new CheckBox{Content=T("Watch for changes locally","متابعة التغييرات محليًا"),Foreground=ink,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(6,0,15,0),ToolTip=T("Updates supported labels only. No images or chat calls.","تحديث أسماء العناصر فقط دون صور أو محادثة.")};
        guide.Children.Add(follow);
        var compose=Section(T("2   Draft or task","٢   مسودة أو مهمة"),T("Type a task like Write “Spring” in Title and choose Watch & suggest. For a single action, Watch first, select a control and type only the draft.","اكتب مهمة مثل اكتب «ربيع» في العنوان واختر راقب واقترح. لإجراء واحد راقب أولًا وحدد العنصر واكتب المسودة فقط."));
        TextBox Input(StackPanel group,string name,int max){
            var box=new TextBox{MaxLength=max,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(9),FontSize=15,
                MinHeight=45,MaxHeight=118,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                BorderThickness=new Thickness(0),Background=System.Windows.Media.Brushes.Transparent,Foreground=ink,CaretBrush=ink};
            var well=new Border{Background=paper,CornerRadius=new CornerRadius(10),Child=box,Margin=new Thickness(0,6,0,0),
                BorderThickness=new Thickness(1),BorderBrush=chip};
            box.GotKeyboardFocus+=(_,_)=>well.BorderBrush=ColorOf(Prefs.Current.Codex);
            box.LostKeyboardFocus+=(_,_)=>well.BorderBrush=chip;
            group.Children.Add(well);
            AutomationProperties.SetName(box,name);return box;
        }
        var prompt=Input(compose,T("Draft or task","مسودة أو مهمة"),600);
        var direct=Row(compose);
        var chat=Section(T("3   Plan offline or with chat","٣   خطط محليًا أو بالمحادثة"),
            T("Try “Suggest steps” offline. Example — Put “Spring” in Title then click Preview. Or check for private text before copying the task and labels to Claude or ChatGPT.","جرّب اكتب “ربيع” في العنوان ثم اضغط معاينة. اقتراح الخطوات محلي. راجع الخصوصية قبل نسخ المهمة والأسماء إلى Claude أو ChatGPT."));
        var send=Row(chat);
        var reply=Input(chat,T("Plan reply","رد الخطة"),4096);
        reply.FlowDirection=FlowDirection.LeftToRight;reply.AcceptsReturn=true;
        var preview=Label("",14,true);
        preview.Visibility=Visibility.Collapsed;
        chat.Children.Add(preview);
        var run=Row(chat);
        // Keep the task, proposal and review together above optional tools.
        foreach(var section in new[]{assist,launcher}){
            var container=(Border)section.Parent;
            page.Children.Remove(container);
            page.Children.Add(container);
        }
        void Jump(string name,StackPanel destination){
            shortcuts.Children.Add(ActionButton(name,()=>((FrameworkElement)destination.Children[0]).BringIntoView(),false));
        }
        Jump(T("Assistant","المساعد"),assist);
        Jump(T("App search","بحث التطبيقات"),launcher);
        var budget=Section(T("Flexible planning","التخطيط المرن"),
            T("Try Suggest steps first. For other tasks, reserve up to 5 prompt copies per assistant here. Higher balance goes first. No account access. Local mode needs 3 GiB free for Gemma 1B or 6 for 4B.",
              "جرّب اقتراح الخطوات أولًا. للمهام الأخرى حدّد حتى ٥ نسخ لكل مساعد. الأولوية للرصيد الأكبر. لا وصول للحساب. الوضع المحلي يحتاج ٣ جيجابايت لنموذج Gemma 1B أو ٦ لنموذج 4B."));
        var choices=Row(budget);
        ComboBox Number(WrapPanel row,string name,int first,int count){
            row.Children.Add(Label(name,14));
            var box=new ComboBox{ItemsSource=Enumerable.Range(first,count),SelectedIndex=0,Width=58,Margin=new Thickness(6,0,14,0)};
            AutomationProperties.SetName(box,name);row.Children.Add(box);return box;
        }
        var claude=Number(choices,"Claude",0,6);
        var codex=Number(choices,"Codex",0,6);
        var local=new CheckBox{Content=T("Local only · Gemma","محلي فقط · Gemma"),IsChecked=true,Foreground=ink,VerticalAlignment=VerticalAlignment.Center};
        choices.Children.Add(local);
        var route=Row(budget);
        var library=Section(T("Reusable steps","خطوات قابلة لإعادة الاستخدام"),
            T("Keep a proposal in a slot for this session. Remember saves just these control names under your Windows account. Recall replaces the session slot. Forget clears both.",
              "احتفظ بالمقترح في خانة للجلسة. تذكّر يحفظ أسماء العناصر فقط بحساب Windows. الاستعادة تستبدل خانة الجلسة والنسيان يمسح النسختين."));
        Jump(T("Budgets","الأرصدة"),budget);
        Jump(T("Saved steps","الخطوات المحفوظة"),library);
        var slots=Row(library);
        var slot=Number(slots,T("Slot","خانة"),1,3);
        var workflows=new Workflow?[3];
        var summary=Label("",14,true);library.Children.Add(summary);
        library.Children.Add(Label(T("New values in field order, separated by | without spaces around it","قيم جديدة بترتيب الحقول، افصلها بعلامة | دون مسافات حولها"),13));
        var values=Input(library,T("Fresh values","قيم جديدة"),483);
        var reuse=Row(library);
        var status=Label(T("Ready · Nothing shared","جاهز · لم تتم مشاركة شيء"),14,true);
        status.Margin=new Thickness(0,10,0,6);var strip=new DockPanel{Margin=new Thickness(18,6,18,6)};
        DockPanel.SetDock(strip,Dock.Bottom);shell.Children.Add(strip);
        micState.Margin=new Thickness(0,0,10,0);
        strip.Children.Add(micState);
        var emergency=ActionButton(StopAll,()=>Signal("stop"),true);
        DockPanel.SetDock(emergency,Dock.Right);strip.Children.Add(emergency);
        status.Margin=new Thickness(12,0,12,0);status.MaxHeight=80;status.TextTrimming=TextTrimming.CharacterEllipsis;
        var scroll=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var back=ActionButton(T("Back to task","العودة للمهمة"),scroll.ScrollToTop,false);
        strip.Children.Add(back);
        strip.Children.Add(status);
        shell.Children.Add(scroll);
        var bottom=Row(page);
        // Session memory contains no transcript. A proposal can be referenced only until it changes.
        int completedHere=0, reviewing=0;
        string? reviewField=null;
        string lastCompleted="";
        TaskCard? cardNow=null;
        Observation? watched=null;
        // Clear the human-readable mapping on any edit, including a new card.
        reply.TextChanged+=(_,_)=>{
            preview.Text="";preview.Visibility=Visibility.Collapsed;
            if(cardNow==null||reply.Text.Length==0)return;
            try{
                var steps=cardNow.DecodeReply(reply.Text).Sequence!;
                preview.Text=string.Join("\n",steps.Select((s,i)=>$"{i+1}. "+(s.Action=="fill"
                    ?T($"Fill {s.Control} with “{s.Text}”",$"اكتب «{s.Text}» في {s.Control}")
                    :T($"Press {s.Control}",$"اضغط {s.Control}"))));
                preview.Visibility=Visibility.Visible;
            }catch(Exception){/* Incomplete replies have no preview. Review validates again. */}
        };
        CancellationTokenSource? current=null;
        SpeechRecognitionEngine? mic=null;
        SpeechSynthesizer? speech=null;
        Conversation voice=null!;
        Window? compact=null;
        string? stopNote=null;
        void ShowMic(){
            var text=mic!=null?T("● Dictating","● إملاء"):voice.Listening?T("● Listening","● الاستماع يعمل"):T("○ Microphone off","○ الميكروفون متوقف");
            micState.Text=text;
            if(compact?.FindName("MicState") is TextBlock small)small.Text=text;
        }
        void Quiet(){try{speech?.SpeakAsyncCancelAll();}catch(Exception){}}
        bool VoiceBusy(){
            if(!voice.Listening){voice.Stop();return false;}
            status.Text=T("Turn listening off first.","أوقف الاستماع أولًا.");return true;
        }
        void Progress(string text){
            if(!Prefs.Current.SpeakProgress)return;
            Quiet();try{voice.Say(text);}catch(Exception){}
        }
        void Listen(){
            if(voice.Listening){voice.Stop();status.Text=T("Microphone off","الميكروفون متوقف");}
            else{
                StopMic();Quiet();
                status.Text=voice.Start(Prefs.Current.RequireName)
                    ?T("Listening · Say “stop” or “correct” and a draft · Esc to end","الاستماع يعمل · قل «توقف» أو «صحح» ثم المسودة · Esc للإنهاء")
                    :T("Listening is unavailable. Use Interrupt or type a draft.","الاستماع غير متاح. استخدم مقاطعة أو اكتب مسودة.");
            }
            ShowMic();
        }
        void Interrupt(string? correction){
            var words=correction?.Trim();
            bool staged=words is {Length:>0 and <=600};
            // Set first: cancelling may run the stopped task's catch block synchronously.
            stopNote=staged?T("Stopped. Review the corrected draft and any partial changes, then choose Watch again.","تم الإيقاف. راجع المسودة المصححة وأي تغييرات جزئية، ثم اختر راقب مجددًا.")
                :T("Stopped. Check for partial changes, then choose Watch again.","تم الإيقاف. تحقق من أي تغييرات جزئية، ثم اختر راقب مجددًا.");
            Signal("stop");Reset();
            if(staged)prompt.Text=words!;
            status.Text=stopNote;
        }
        void Teach(){
            if(current!=null){status.Text=T("Stop the current action before teaching.","أوقف الإجراء الحالي قبل التعليم.");return;}
            StopMic();voice.Stop();Quiet();ShowMic();OpenTeaching(host);
        }
        void ToggleCompact(){
            if(compact!=null){
                compact.Close();
                if(host.WindowState==WindowState.Minimized)host.WindowState=WindowState.Normal;
                host.Activate();return;
            }
            var small=compact=Floating(host,prompt,status,Listen,()=>Interrupt(null),()=>Signal("stop"),Teach,ToggleCompact,verb=>_=Run(verb));
            small.PreviewKeyDown+=Keys;
            small.Closed+=(_,_)=>{compact=null;StopMic();voice.Stop();ShowMic();};
            ShowMic();small.Show();small.Activate();
        }
        void Keys(object sender,KeyEventArgs e){
            if(e.Key==Key.Escape&&!e.Handled){e.Handled=true;Signal("stop");}
            if(e.Key==Key.F8&&!e.IsRepeat&&current==null){e.Handled=true;Dictate();}
            var key=e.Key==Key.System?e.SystemKey:e.Key; // WPF reports F10 as a system key.
            if(key==Key.F9+Prefs.Current.Shortcut&&!e.IsRepeat&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;ToggleCompact();}
        }
        void StopMic(){
            var old=mic;mic=null;ShowMic();
            try{old?.RecognizeAsyncCancel();old?.Dispose();}catch(Exception){}
        }
        var monitor=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        bool sampling=false;
        monitor.Tick+=async (_,_)=>{
            if(sampling||current!=null||cardNow is not TaskCard previous||!host.IsVisible||host.WindowState==WindowState.Minimized)return;
            sampling=true;
            try{
                var latest=await Task.Run(()=>ControlMap.Capture(previous.Target)).WaitAsync(TimeSpan.FromSeconds(5));
                if(current!=null||!monitor.IsEnabled||previous!=cardNow)return;
                bool same=latest.Same(watched!);
                monitor.Interval=TimeSpan.FromSeconds(same?Math.Min(8,monitor.Interval.TotalSeconds+2):2);
                if(same)return;
                Reset();
                status.Text=Changed();
            }catch(Exception){
                if(previous==cardNow&&current==null&&monitor.IsEnabled){
                    Reset();status.Text=T("Watch stopped. Check the window.","توقفت المتابعة. تحقق من النافذة.");
                }
            }finally{sampling=false;}
        };
        follow.Checked+=(_,_)=>{monitor.Interval=TimeSpan.FromSeconds(2);monitor.Start();};
        follow.Unchecked+=(_,_)=>monitor.Stop();
        void Stop(){
            follow.IsChecked=false;monitor.Stop();
            current?.Cancel();drawing?.Close();Reset();StopMic();voice.Stop();Quiet();ShowMic();
        }
        var controls=new List<Button>();
        Request[] Proposed(){
            try{return cardNow?.DecodeReply(reply.Text).Sequence??[];}
            catch(Exception){return [];}
        }
        void Answer(string summary,string detail=""){
            status.Text=summary+(Prefs.Current.BriefAnswers?"":detail);
            Progress(summary);
        }
        void Turn(Dialogue turn){
            if(turn.Kind=="progress"){
                Answer(T($"Completed here: {completedHere}.",$"المكتمل هنا: {completedHere}."),
                    (lastCompleted.Length>0?T(" Last plan · "," آخر خطة · ")+lastCompleted:"")+
                    (reviewing>0?T(" Review in progress."," المراجعة جارية."):""));return;
            }
            if(turn.Kind is "task" or "revise"){
                var steps=Proposed();
                var field=current!=null?reviewField:steps is [{Action:"fill"} one]?one.Control:null;
                if(turn.Kind=="revise"&&field==null){
                    if(current!=null)Interrupt(null);
                    else {Reset();voice.Stop();ShowMic();}
                    status.Text=T("No single field to revise. Watch again and name the field.","لا يوجد حقل واحد للتعديل. راقب مجددًا وسمّ الحقل.");return;
                }
                string task=turn.Kind=="task"?turn.Text:T($"Write “{turn.Text}” in {field}",$"اكتب «{turn.Text}» في {field}");
                if(current!=null){Interrupt(task);return;}
                // Rotate even when repeating identical words. Never reuse a reply or run from speech.
                reply.Clear();
                if(cardNow!=null)cardNow=new(cardNow.Target,cardNow.Labels);
                prompt.Text=task;
                _=Run("suggest");return;
            }
            if(current!=null){
                Answer(reviewing>0?T($"Reviewing {reviewing} steps. Check the panel.",$"تجري مراجعة {reviewing} خطوات. تحقق من اللوحة."):
                    T("Checking the window.","جارٍ فحص النافذة."));return;
            }
            // Only read-only questions may reach this path. "plan" in Run starts consent.
            if(turn.Kind=="plan")_=Run("planInfo");
            else if(turn.Kind is "screen" or "next")_=Run(turn.Kind);
        }
        voice=new Conversation(Dispatcher,Interrupt,text=>{status.Text=text;ShowMic();},Turn);
        ShowMic();
        void Silence(){StopMic();voice.Stop();Quiet();ShowMic();}
        host.StateChanged+=(_,_)=>{if(host.WindowState==WindowState.Minimized)Silence();};
        host.IsVisibleChanged+=(_,_)=>{if(!host.IsVisible)Silence();};
        stopStudio=Stop;
        host.Closed+=(_,_)=>{compact?.Close();Stop();voice.Dispose();speech?.Dispose();stopStudio=null;studio=null;};
        host.PreviewKeyDown+=Keys;
        string Changed()=>T("Controls changed. Check partial edits, Watch again and request new steps for remaining work.",
            "تغيرت العناصر. راجع التعديلات، ثم راقب مجددًا واطلب خطوات جديدة لما تبقى.");
        void Reset(bool keepProgress=false){
            if(!keepProgress){completedHere=0;lastCompleted="";}
            follow.IsChecked=false;cardNow=null;watched=null;fields.ItemsSource=null;fields.Visibility=Visibility.Collapsed;reply.Clear();
        }
        void Refresh(){
            Reset();
            var list=new List<LocalTarget>();
            foreach(var h in sourcesForWatch())try{list.Add(LocalTarget.Read(h));}catch(Exception){}
            windows.ItemsSource=list;
            status.Text=T("Select a window or open Practice to start.","حدّد نافذة أو افتح تجربة للبدء.");
        }
        windows.SelectionChanged+=(_,_)=>{Reset();prompt.Clear();values.Clear();};
        void Invalidate(){
            if(cardNow!=null)cardNow=new(cardNow.Target,cardNow.Labels);
            reply.Clear();
        }
        void ShowSlot(){
            summary.Text=workflows[slot.SelectedIndex] is {} flow?string.Join(" → ",flow.Labels):T("Empty session slot","خانة جلسة فارغة");
        }
        ShowSlot();
        slot.SelectionChanged+=(_,_)=>{values.Clear();Invalidate();ShowSlot();};
        values.TextChanged+=(_,_)=>Invalidate();
        claude.SelectionChanged+=(_,_)=>{if(current==null)Invalidate();};
        codex.SelectionChanged+=(_,_)=>{if(current==null)Invalidate();};
        local.Click+=(_,_)=>Invalidate();
        prompt.TextChanged+=(_,_)=>Invalidate();

        void Add(WrapPanel row,string title,string verb,bool primary=false){
            var button=ActionButton(title,()=>_=Run(verb),primary);row.Children.Add(button);controls.Add(button);
        }
        void Dictate(){
            if(mic!=null){StopMic();status.Text=T("Microphone off","الميكروفون متوقف");return;}
            if(VoiceBusy())return;
            try{
                speech?.SpeakAsyncCancelAll();
                var engine=mic=new SpeechRecognitionEngine();
                engine.LoadGrammar(new DictationGrammar());engine.SetInputToDefaultAudioDevice();
                engine.RecognizeCompleted+=(_,e)=>Dispatcher.BeginInvoke(()=>{
                    if(mic!=engine)return;
                    var words=e.Error==null&&!e.Cancelled?e.Result?.Text:null;
                    StopMic();
                    if(!string.IsNullOrWhiteSpace(words)&&words.Length<=600)prompt.Text=words;
                    status.Text=string.IsNullOrWhiteSpace(words)?T("No speech captured.","لم يتم التعرف على كلام."):T("Review the words before continuing.","راجع الكلمات قبل المتابعة.");
                });
                engine.RecognizeAsync(RecognizeMode.Single);ShowMic();
                status.Text=T("Listening for one phrase · Esc to stop","الاستماع لعبارة واحدة · Esc للإيقاف");
            }catch(Exception){StopMic();status.Text=T("Type or use Win + H in the task box.","اكتب أو استخدم Win + H.");}
        }
        string Recovery(string reason,int completed){
            var advice=reason switch{
                RoundState.Stale or "Plan window changed."=>Changed(),
                _ when reason.Contains("empty",StringComparison.OrdinalIgnoreCase)=>
                    T("Leave existing text intact. Check earlier edits, then Watch and request only unfinished steps.","اترك النص الموجود كما هو. راجع التغييرات ثم راقب واطلب الخطوات المتبقية فقط."),
                _ when reason.StartsWith("Busy.",StringComparison.Ordinal)=>
                    T("Check active panels. Wait for work to end, then verify the window before a new Watch.","راجع اللوحات النشطة. انتظر انتهاء العمل وتحقق من النافذة قبل مراقبتها مجددًا."),
                _ when reason.StartsWith("Denied",StringComparison.Ordinal)||reason.StartsWith("Stop",StringComparison.Ordinal)=>
                    T("Stopped. Check earlier edits. Nothing will resume.","توقف العمل. راجع التعديلات السابقة. لن يُستأنف التنفيذ."),
                _=>T("Check for partial changes. Stop if unsure.","راجع التغييرات الجزئية. توقف عند الشك.")
            };
            return T($"Completed {completed}. ",$"اكتمل {completed}. ")+advice+" "+reason;
        }
        async Task Run(string verb){
            if(current!=null)return;
            if(verb=="mic"){Dictate();return;}
            StopMic();stopNote=null;
            bool acting=verb is "direct" or "plan",succeeded=false;
            using var life=current=new CancellationTokenSource(TimeSpan.FromMinutes(6));
            var token=life.Token;
            foreach(var b in controls)b.IsEnabled=false;
            budget.IsEnabled=library.IsEnabled=search.IsEnabled=apps.IsEnabled=follow.IsEnabled=windows.IsEnabled=fields.IsEnabled=prompt.IsEnabled=reply.IsEnabled=false;
            bool hidden=false;
            try{
                int index=slot.SelectedIndex;
                if(verb is "remember" or "recall" or "forget"){
                    Silence();Invalidate();values.Clear();
                    if(verb=="remember"){
                        var flow=workflows[index]??throw new FormatException();
                        if(MessageBox.Show(host,string.Join("\n",flow.Labels),
                            T($"Save or replace slot {index+1} on disk?",$"حفظ أو استبدال الخانة {index+1} على القرص؟"),
                            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes){
                            status.Text=T("Nothing saved.","لم يتم الحفظ.");return;
                        }
                        token.ThrowIfCancellationRequested();
                        flow.Remember(index+1);
                    }else if(verb=="recall"){
                        workflows[index]=null;ShowSlot();
                        workflows[index]=Workflow.Recall(index+1);
                    }else{
                        workflows[index]=null;ShowSlot();Workflow.Forget(index+1);
                    }
                    ShowSlot();
                    status.Text=verb switch{
                        "remember"=>T("Saved control names only.","حُفظت أسماء العناصر فقط."),
                        "recall"=>T("Loaded names. Check them and enter fresh values.","راجع الأسماء المستعادة وأدخل قيمًا جديدة."),
                        _=>T("Slot cleared.","تم مسح الخانة.")};
                    return;
                }
                if(verb=="refresh"){Refresh();return;}
                if(verb=="practice"){
                    using var practice=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        System.IO.Path.Combine(AppContext.BaseDirectory,"OmviaPractice.exe"),Prefs.Current.Arabic?"--ar":""){UseShellExecute=false});
                    if(practice==null)throw new InvalidOperationException();
                    for(int i=0;i<40;i++){
                        await Task.Delay(100,token);practice.Refresh();
                        if(practice.MainWindowHandle!=0)break;
                    }
                    token.ThrowIfCancellationRequested();
                    Refresh();
                    windows.SelectedItem=windows.Items.Cast<LocalTarget>().FirstOrDefault(w=>w.ProcessId==practice.Id);
                    status.Text=windows.SelectedItem==null
                        ?T("Practice not selected. Refresh windows and check the target.","لم تُحدّد التجربة. حدّث النوافذ وتحقق من الهدف.")
                        :T("Try Write “Spring” in Title and choose Watch & suggest.","جرّب اكتب «ربيع» في العنوان ثم اختر راقب واقترح.");
                    return;
                }
                if(verb=="speak"){if(VoiceBusy())return;speech??=new SpeechSynthesizer();speech.SpeakAsyncCancelAll();speech.SpeakAsync(status.Text);return;}
                if(verb=="paste"){
                    reply.Clear();
                    var pasted=Clipboard.GetText();
                    if(string.IsNullOrWhiteSpace(pasted)){status.Text=T("No text on the clipboard. Copy the chat reply first.","لا يوجد نص منسوخ. انسخ رد المحادثة أولًا.");return;}
                    if(pasted.Length>4096){status.Text=T("The copied text is too long. Copy only the chat reply.","النص المنسوخ طويل جدًا. انسخ رد المحادثة فقط.");return;}
                    reply.Text=pasted;
                    status.Text=T("Reply pasted. Check it, then choose Review plan.","تم لصق الرد. تحقق منه ثم اختر مراجعة الخطة.");return;
                }
                if(verb is "calculator" or "notepad" or "whatsapp" or "apps" or "desktop" or "open"){
                    // Only catalog or fixed keys are sent, never the search text.
                    var key=verb=="open"?(apps.SelectedItem as ListBoxItem)?.Tag as string:verb;
                    if(key==null){status.Text=T("Select an app first.","حدد تطبيقًا أولًا.");return;}
                    var draftBeforeLaunch=prompt.Text;
                    Reset();windows.ItemsSource=null;
                    prompt.Text=draftBeforeLaunch;apps.SelectedIndex=-1;
                    var launch=await LocalAgent.Run(new("Local 1","open",key),token);
                    token.ThrowIfCancellationRequested();
                    if(!launch.GetProperty("ok").GetBoolean()){
                        status.Text=launch.GetProperty("message").GetString();return;
                    }
                    status.Text=T("Check the visible result.","تحقق من النتيجة الظاهرة.")+T(" Choose Refresh windows and select a window before Watch."," اختر تحديث النوافذ وحدد نافذة قبل المراقبة.");return;
                }
                if(windows.SelectedItem is not LocalTarget target){status.Text=T("Select a window first.","اختر نافذة أولًا.");return;}
                status.Text=T("Checking the window…","التحقق من النافذة…");
                if(acting)Progress(T("Checking","جارٍ التحقق"));
                var seen=await Task.Run(()=>ControlMap.Capture(target),token).WaitAsync(TimeSpan.FromSeconds(10),token);
                token.ThrowIfCancellationRequested();
                var labels=seen.Labels;
                if(verb=="quick" && watched!=null && !seen.Same(watched)){
                    Reset();status.Text=Changed();return;
                }
                if(verb is "watch" or "quick"){
                    var resume=follow.IsChecked;Reset(true);
                    if(labels.Length==0){Reset();status.Text=T("No supported labels. Try a different window.","لم نجد أسماء مدعومة. جرّب نافذة أخرى.");return;}
                    watched=seen;cardNow=new(target,labels);follow.IsChecked=resume;
                    fields.ItemsSource=labels;fields.Visibility=Visibility.Visible;fields.SelectedIndex=Math.Max(0,Array.FindIndex(labels,s=>s.StartsWith("Field · ")));
                    if(verb=="watch"){
                        status.Text=T("Controls found locally · ","عناصر محلية · ")+labels.Length;return;
                    }
                    // Explicit local proposal only. Review still captures the target again.
                    verb="suggest";
                }
                var card=cardNow;
                if(card==null||watched==null||!seen.Same(watched)){
                    Reset(card==null);status.Text=card==null?T("Choose Watch to get the current controls.","اختر راقب لتحديث العناصر."):Changed();return;
                }
                if(verb=="draw"){
                    using var lease=new ActionLease(Environment.ProcessId);
                    lease.Acquire(new("Local 1","draw"));
                    lease.OpenSignals();
                    Silence();Reset();hidden=true;compact?.Hide();host.Hide();Hide();
                    await Task.Delay(250,token);
                    target.Check();
                    if(!Win.SetForegroundWindow(target.Handle))throw new InvalidOperationException();
                    await Task.Delay(200,token);
                    var check=await Task.Run(()=>ControlMap.Capture(target),token).WaitAsync(TimeSpan.FromSeconds(5),token);
                    token.ThrowIfCancellationRequested();
                    if(!seen.Same(check)||Win.GetForegroundWindow()!=target.Handle)throw new InvalidOperationException();
                    if(lease.Stop.WaitOne(0)||lease.Pause.WaitOne(0))throw new OperationCanceledException();
                    DrawOver(this,seen,()=>Signal("stop"),lease,token);
                    token.ThrowIfCancellationRequested();
                    status.Text=T("Drawing closed. Watch again.","أُغلق الرسم. راقب مجددًا.");return;
                }
                if(verb=="screen"){
                    var count=labels.Count(x=>x.StartsWith("Field · ",StringComparison.Ordinal));
                    Answer(T($"{count} fields and {labels.Length-count} buttons.",$"{count} حقول و{labels.Length-count} أزرار."),
                        " "+string.Join(" · ",labels.Select(x=>x.Split(" · ").Last())));return;
                }
                if(verb is "planInfo" or "next"){
                    var steps=Proposed();
                    if(steps.Length==0)Answer(T("Describe a task to suggest steps.","صف مهمة لاقتراح خطوات."));
                    else Answer(verb=="next"?T("Review the first step.","راجع الخطوة الأولى."):
                        T($"{steps.Length} proposed steps.",$"{steps.Length} خطوات مقترحة."),
                        " "+string.Join(" → ",steps.Take(verb=="next"?1:steps.Length).Select(x=>x.Control)));
                    return;
                }
                if(verb=="keep"){
                    workflows[index]=Workflow.Capture(card,reply.Text);
                    values.Clear();Invalidate();ShowSlot();
                    status.Text=T("Steps kept for this session only.","الخطوات محفوظة لهذه الجلسة فقط.");return;
                }
                if(verb=="reuse"){
                    var flow=workflows[index]??throw new FormatException();
                    string fresh=values.Text;
                    prompt.Clear();values.Clear();Invalidate();
                    reply.Text=flow.Bind(cardNow!,fresh);
                    run.BringIntoView();
                    status.Text=T("Fresh proposal. Check every step.","مقترح جديد. راجع كل خطوة.");return;
                }
                if(verb=="suggest"){
                    reply.Clear();
                    try{
                        reply.Text=IntentPlanner.Suggest(card,prompt.Text);
                        Answer(T("Check each proposed control and value before Review plan.","تحقق من كل عنصر وقيمة قبل مراجعة الخطة.")," "+string.Join(" → ",Proposed().Select(x=>x.Control)));
                        run.BringIntoView();
                    }catch(InvalidOperationException error){Reset();Silence();status.Text=error.Message;}
                    return;
                }
                string provider="";
                if(verb=="route"){
                    bool offline=local.IsChecked==true;
                    long ram=offline?(long)new Microsoft.VisualBasic.Devices.ComputerInfo().AvailablePhysicalMemory:0;
                    provider=PlannerRoute.Choose(offline,ram,claude.SelectedIndex,codex.SelectedIndex);
                    if(provider==""){
                        Invalidate();
                        status.Text=offline?T("Too little free memory. Stopped.","الذاكرة المتاحة غير كافية. تم الإيقاف."):
                            T("Both copy budgets are zero. Stopped.","رصيد النسخ صفر للمساعدين. تم الإيقاف.");return;
                    }
                    verb=offline?"model":"copy";
                }
                if(verb is "copy" or "model"){
                    Silence();
                    Invalidate();card=cardNow!;
                    var balance=provider=="Claude"?claude:codex;
                    async Task<bool> StillCurrent(){
                        var latest=await Task.Run(()=>ControlMap.Capture(target),token).WaitAsync(TimeSpan.FromSeconds(10),token);
                        token.ThrowIfCancellationRequested();
                        if(cardNow==card&&seen.Same(latest))return true;
                        Reset();status.Text=Changed();return false;
                    }
                    var words=prompt.Text.Trim();
                    if(provider!="")Safety.Recognized(words);
                    var task=verb=="copy"?card.ChatPrompt(words):card.Prompt(words);
                    if(verb=="copy"){
                        var answer=MessageBox.Show(host,task,provider+" "+T("Copy this exact prompt?","نسخ هذا الطلب؟"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No);
                        token.ThrowIfCancellationRequested();
                        if(answer==MessageBoxResult.Yes){
                            if(!await StillCurrent())return;
                            Clipboard.SetText(task);
                            if(provider!="")balance.SelectedIndex--;
                            status.Text=provider!=""?T($"Paste once in {provider}. Check the reply here.",$"ألصق مرة في {provider}. راجع الرد هنا."):T("Paste in Claude or ChatGPT. Copy the reply, then choose Paste reply here.","ألصق الطلب في Claude أو ChatGPT. انسخ الرد ثم اختر لصق الرد هنا.");
                        }else status.Text=T("Nothing copied.","لم يُنسخ شيء.");
                    }else{
                        var model=provider==""?"gemma3:4b":provider;
                        if(MessageBox.Show(host,task,model+" · "+T("Send to local Gemma?","إرسال إلى Gemma المحلي؟"),
                            MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes){
                            status.Text=T("Nothing sent.","لم يُرسل شيء.");return;
                        }
                        token.ThrowIfCancellationRequested();
                        await LocalAgent.CheckModel(token,model);
                        if(!await StillCurrent())return;
                        var suggestion=await LocalAgent.Ask(task,null,token,model);
                        token.ThrowIfCancellationRequested();
                        if(!await StillCurrent())return;
                        card.DecodeReply(suggestion);
                        reply.Text=suggestion;
                        status.Text=T("Local suggestion ready. Check it before review.","اقتراح محلي جاهز. راجعه أولًا.");
                    }
                    return;
                }
                Request action;
                if(verb=="plan"){
                    action=card.DecodeReply(reply.Text);
                }else{
                    var label=labels[fields.SelectedIndex];
                    bool button=label.StartsWith("Button · ",StringComparison.Ordinal);
                    var control=label[(button?9:8)..];
                    if(verb=="guide"){
                        // Never listen while both indicators are hidden.
                        voice.Stop();hidden=true;compact?.Hide();host.Hide();Hide();
                        await Task.Delay(300,token);
                        var point=await Task.Run(()=>target.Point(control,button),token).WaitAsync(TimeSpan.FromSeconds(6),token);
                        action=new("Local 1","guide",target.App,target.Caption,point.X,point.Y);
                    }else{
                        if(button&&!string.IsNullOrWhiteSpace(prompt.Text)){
                            status.Text=T("Clear the draft before requesting a button.","امسح النص أولًا لاستخدام الزر.");return;
                        }
                        action=new("Local 1",button?"invoke":"fill",target.App,target.Caption,Text:prompt.Text.Trim(),Control:control);
                    }
                }
                token.ThrowIfCancellationRequested();target.Check();
                if(acting){
                    var pending=action.Sequence??[action];
                    reviewing=pending.Length;
                    reviewField=pending is [{Action:"fill"} only]?only.Control:null;
                    Reset(true);
                }
                status.Text=T("Review each request on the Omvia panel.","راجع كل طلب في لوحة أومفيا.");
                if(acting)Progress(T("Ready for review","جاهز للمراجعة"));
                var response=acting?await Program.ReviewWorkspace(action,seen,token):await LocalAgent.Run(action,token);
                token.ThrowIfCancellationRequested();
                succeeded=response.GetProperty("ok").GetBoolean();
                status.Text=response.GetProperty("message").GetString();
                if(acting&&succeeded){
                    completedHere+=reviewing;
                    lastCompleted=string.Join(" → ",(action.Sequence??[action]).Select(x=>x.Control));
                }
                if(acting&&succeeded)
                    status.Text+=T(" Check the result. Choose Watch for a fresh card before continuing.",
                        " تحقق من النتيجة واختر راقب للحصول على بطاقة جديدة قبل المتابعة.");
                if(response.TryGetProperty("guidance",out var revised)&&revised.GetString() is string text)prompt.Text=text;
                if(!succeeded){
                    Reset();
                    if(acting)status.Text=Recovery(status.Text??"",response.GetProperty("completed").GetInt32());
                }
            }catch(Exception e) when(e is OperationCanceledException||token.IsCancellationRequested){status.Text=stopNote??T("Stopped. Check for partial changes.","تم الإيقاف. تحقق من أي تغييرات.");}
            catch(Exception){
                Reset();
                status.Text=verb switch{
                    "remember" or "recall" or "forget"=>T("Storage unavailable or empty. Check the slot before continuing.","التخزين غير متاح أو فارغ. تحقق من الخانة."),
                    "keep" or "reuse"=>T("Check the proposal, slot, exact controls and fresh values. Watch again.","تحقق من المقترح والخانة والعناصر والقيم الجديدة وراقب مجددًا."),
                    "draw"=>T("Drawing unavailable. Keep the window fully visible and still, finish other actions and Watch again.","تعذر الرسم. أبقِ النافذة ظاهرة وثابتة وأنهِ المهام ثم راقب مجددًا."),
                    "paste"=>T("Could not read the clipboard. Try Paste reply again.","تعذرت قراءة الحافظة. اختر لصق الرد مجددًا."),
                    "plan"=>T("Check the OMVIA line, IDs and steps, with no extra text. Inspect any partial changes.","تحقق من سطر OMVIA والأرقام والخطوات دون نص إضافي، ومن أي تغييرات جزئية."),
                    "calculator" or "notepad" or "whatsapp" or "apps" or "desktop" or "open"=>T("Could not confirm the request. Check the desktop, then choose Refresh windows.","تعذر تأكيد الطلب. تحقق من سطح المكتب ثم اختر تحديث النوافذ."),
                    "model"=>T("Check the task and selected local Ollama model. Stopped.","راجع المهمة ونموذج Ollama المحلي المحدد. تم الإيقاف."),
                    _=>T("Check the window and input. Stop if the result is unclear.","افحص النافذة والنص. توقف إذا كانت النتيجة غير واضحة.")};
            }finally{
                if(hidden&&studio==host){Show();host.Show();host.Activate();compact?.Show();}
                if(acting&&studio==host){
                    if(!succeeded){Reset();scroll.ScrollToTop();}
                    reviewing=0;reviewField=null;
                    if(!succeeded)voice.Stop();
                    ShowMic();
                    if(!token.IsCancellationRequested&&host.IsVisible&&host.WindowState!=WindowState.Minimized)Progress(succeeded?T("Finished","انتهى"):T("Failed","لم يكتمل"));
                }
                current=null;foreach(var b in controls)b.IsEnabled=true;
                budget.IsEnabled=library.IsEnabled=search.IsEnabled=apps.IsEnabled=follow.IsEnabled=windows.IsEnabled=fields.IsEnabled=prompt.IsEnabled=reply.IsEnabled=true;
            }
        }
        var talk=Row(assist);
        talk.Children.Add(ActionButton(T("Listen on / off","تشغيل / إيقاف الاستماع"),Listen,true));
        talk.Children.Add(ActionButton(T("Interrupt","مقاطعة"),()=>Interrupt(null),false));
        talk.Children.Add(ActionButton(T("Compact view","عرض مصغّر"),ToggleCompact,false));
        talk.Children.Add(ActionButton(T("Teach","تعليم"),Teach,false));
        assist.Children.Add(Label(T("After Watch, ask “What do you see?” or say Write “Spring” in Title, then “Change that to Summer”. Only local phrases are supported.",
            "بعد المراقبة اسأل «ماذا ترى؟» أو قل اكتب «ربيع» في العنوان ثم «غير ذلك إلى صيف». عبارات محلية محدودة."),13));
        var question=Input(assist,T("Ask locally","اسأل محليًا"),599);
        void Ask(){
            var turn=Dialogue.Parse(question.Text,false);
            if(turn==null){if(current!=null)Interrupt(null);else Reset();status.Text=T("Try a question about controls, the plan or progress.","جرّب سؤالًا عن العناصر أو الخطة أو التقدم.");return;}
            question.Clear();Turn(turn);
        }
        question.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Ask();}};
        var questions=Row(assist);
        questions.Children.Add(ActionButton(T("Ask locally","اسأل محليًا"),Ask,true));
        questions.Children.Add(ActionButton(T("Progress","التقدم"),()=>Turn(new("progress",""))));
        Add(questions,T("Current plan","الخطة الحالية"),"planInfo");
        var options=new StackPanel();
        assist.Children.Add(new Expander{Header=T("Assistant preferences","تفضيلات المساعد"),Content=options,Foreground=ink,FontSize=14,Margin=new Thickness(0,8,0,0)});
        ComboBox Choice(string name,int index,params string[] items){
            var box=new ComboBox{ItemsSource=items,SelectedIndex=index,Padding=new Thickness(7),FontSize=14,Margin=new Thickness(0,4,0,0)};
            AutomationProperties.SetName(box,name);options.Children.Add(Label(name,13));options.Children.Add(box);return box;
        }
        CheckBox Option(string name,bool on){
            var box=new CheckBox{Content=name,IsChecked=on,Foreground=ink,Margin=new Thickness(0,8,0,0)};options.Children.Add(box);return box;
        }
        var pace=Choice(T("Pace","السرعة"),Prefs.Current.Pace,T("Standard","عادية"),T("Steady","متأنية"),T("Slow","بطيئة"));
        var shortcut=Choice(T("Compact view shortcut","اختصار العرض المصغّر"),Prefs.Current.Shortcut,"F9","F10","F11");
        var named=Option(T("Require “Omvia” except for stop","اشتراط «أومفيا» إلا للإيقاف"),Prefs.Current.RequireName);
        var brief=Option(T("Short answers without control names","إجابات موجزة دون أسماء العناصر"),Prefs.Current.BriefAnswers);
        var spoken=Option(T("Speak generic progress only","نطق حالة التقدم العامة فقط"),Prefs.Current.SpeakProgress);
        Row(options).Children.Add(ActionButton(T("Save preferences","حفظ التفضيلات"),()=>{
            if(current!=null)return;
            Silence();
            try{
                Prefs.Save(Prefs.Current with{BriefAnswers=brief.IsChecked==true,Pace=pace.SelectedIndex,Shortcut=shortcut.SelectedIndex,RequireName=named.IsChecked==true,SpeakProgress=spoken.IsChecked==true});
                status.Text=T("Preferences saved. Listening is off.","تم حفظ التفضيلات. الاستماع متوقف.");
            }catch(Exception){status.Text=T("Could not save preferences. Try again.","تعذر حفظ التفضيلات. حاول مجددًا.");}
        },false));
        Add(opening,T("Open","فتح"),"open",true);Add(opening,T("All Windows apps","كل تطبيقات Windows"),"apps");Add(opening,T("Show desktop","إظهار سطح المكتب"),"desktop");
        Add(sources,T("Watch","راقب"),"watch",true);Add(sources,T("Practice","تجربة"),"practice");Add(sources,T("Refresh windows","تحديث النوافذ"),"refresh");
        Add(sources,T("Open Notepad","افتح المفكرة"),"notepad");Add(sources,T("Calculator","الحاسبة"),"calculator");Add(sources,"WhatsApp","whatsapp");
        Add(guide,T("Draw over app","ارسم فوق التطبيق"),"draw");
        Add(guide,T("Guide me","أرشدني"),"guide",true);
        Add(direct,T("Watch & suggest","راقب واقترح"),"quick",true);
        Add(direct,T("Do selected action","نفّذ الإجراء المحدد"),"direct",true);Add(direct,T("Dictate · F8","إملاء · F8"),"mic");
        Add(send,T("Suggest steps","اقترح خطوات"),"suggest",true);
        Add(send,T("Copy for free chat","نسخ للمحادثة المجانية"),"copy");Add(send,T("Plan locally · Ollama","خطة محلية · Ollama"),"model");
        Add(run,T("Paste reply","لصق الرد"),"paste");Add(run,T("Review plan","مراجعة الخطة"),"plan",true);
        Add(route,T("Plan by budget","خطط حسب الرصيد"),"route",true);
        Add(slots,T("Keep steps","احتفظ بالخطوات"),"keep");
        Add(slots,T("Remember","تذكّر"),"remember");Add(slots,T("Recall","استعادة"),"recall");Add(slots,T("Forget","نسيان"),"forget");
        Add(reuse,T("Propose again","اقترح مجددًا"),"reuse",true);
        Add(bottom,T("Read status aloud","قراءة الحالة"),"speak");
        Refresh();host.Show();_=LoadApps();
    }
}
