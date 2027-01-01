using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using static Prefs;

sealed partial class SetupWindow {
    Window? studio;
    Action? stopStudio;
    Action<bool>? viewStudio;
    static string StudioName=>T("Open workspace","مساحة العمل");
    static string Example=>T("Put “Spring” in Title then click Preview","اكتب “ربيع” في العنوان ثم اضغط معاينة");
    void OpenStudio()=>OpenStudio(Win.VisibleWindows);
    void QuickTask()=>OpenStudio(Win.VisibleWindows,null,true);
    void OpenStudio(Func<List<nint>> sourcesForWatch,Func<string[]>? windowsNames=null,bool quickly=false){
        if(studio!=null){viewStudio?.Invoke(quickly);return;}
        var area=SystemParameters.WorkArea;
        var host=studio=new Window{Owner=this,Title=T("Omvia · Workspace","أومفيا · مساحة العمل"),
            Width=Math.Min(1040,area.Width),Height=Math.Min(780,area.Height),MinWidth=Math.Min(520,area.Width),MinHeight=Math.Min(360,area.Height),
            FlowDirection=FlowDirection,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        Brand.Dress(host,Dark);
        var page=new StackPanel{Margin=new Thickness(36,24,36,0),MaxWidth=800};
        var scroll=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var shell=new DockPanel();host.Content=shell;
        var (rail,jumps,corner,light)=Rail(host);
        DockPanel.SetDock(rail,Dock.Left);shell.Children.Add(rail);
        page.Children.Add(Label(T("What would you like done?","ماذا تريد أن تنجز؟"),30,true));
        page.Children.Add(Label(T("Choose a window, describe the task and check each step. Nothing runs without your approval.",
            "اختر نافذة وصف المهمة وراجع كل خطوة. لا يُنفّذ شيء دون موافقتك."),15));
        StackPanel Section(string title,string description){
            var group=new StackPanel();page.Children.Add(Surface(group));
            group.Children.Add(Label(title,17,true));
            if(description!="")group.Children.Add(Label(description,13));
            return group;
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
        search.Tag=AutomationProperties.GetName(search);
        var found=Label(T("Finding installed apps…","البحث عن التطبيقات المثبتة…"),13);launcher.Children.Add(found);
        var apps=new ListBox{MaxHeight=190,Margin=new Thickness(0,6,0,0),Visibility=Visibility.Collapsed};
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
        var composer=Section(T("Your task","مهمتك"),"");
        var windows=new ComboBox{IsSynchronizedWithCurrentItem=false,Margin=new Thickness(0,12,0,0)};
        AutomationProperties.SetName(windows,T("Choose a window","اختر نافذة"));composer.Children.Add(windows);
        var sources=Row(composer);
        TextBox Input(StackPanel group,string name,int max){
            var box=new TextBox{MaxLength=max,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0),
                MinHeight=46,MaxHeight=130,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            group.Children.Add(box);
            AutomationProperties.SetName(box,name);return box;
        }
        var prompt=Input(composer,T("Draft or task","مسودة أو مهمة"),600);
        prompt.MinHeight=84;prompt.Tag=Example;
        var direct=Row(composer);
        // Single-control tools appear only after Watch has found something to use them on.
        var manual=new StackPanel();composer.Children.Add(manual);
        manual.Children.Add(Rule());
        manual.Children.Add(Label(T("Or use one control. Select it here and type only its text above. Names come from the window itself, never a screenshot.",
            "أو استخدم عنصرًا واحدًا. حدده هنا واكتب نصه فقط بالأعلى. الأسماء من النافذة نفسها دون لقطة شاشة."),13));
        var fields=new ComboBox{Margin=new Thickness(0,10,0,0),Visibility=Visibility.Collapsed};
        AutomationProperties.SetName(fields,T("Visible controls","العناصر المرئية"));manual.Children.Add(fields);
        manual.SetBinding(VisibilityProperty,new Binding("Visibility"){Source=fields});
        var guide=Row(manual);
        var follow=new CheckBox{Content=T("Watch for changes locally","متابعة التغييرات محليًا"),VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(4,4,16,4),ToolTip=T("Updates supported labels only. No images or chat calls.","تحديث أسماء العناصر فقط دون صور أو محادثة.")};

        var chat=Section(T("Proposed steps","الخطوات المقترحة"),"");
        string nothing=T("Steps appear here before anything runs.","تظهر الخطوات هنا قبل تنفيذ أي شيء.");
        var empty=Label(nothing,14);chat.Children.Add(empty);
        var preview=Label("",15,true);
        preview.LineHeight=25;preview.Margin=new Thickness(0,8,0,0);
        preview.Visibility=Visibility.Collapsed;
        chat.Children.Add(preview);
        var run=Row(chat);
        chat.Children.Add(Rule());
        chat.Children.Add(Label(T("Suggest steps works offline. For other wording, copy the task and control names to Claude or ChatGPT after checking them for private text.",
            "اقتراح الخطوات محلي دون اتصال. للصياغات الأخرى راجع الخصوصية ثم انسخ المهمة وأسماء العناصر إلى Claude أو ChatGPT."),13));
        var send=Row(chat);
        var more=new System.Windows.Controls.Primitives.ToggleButton{Content=T("Plan text","نص الخطة"),Margin=new Thickness(0,8,0,0)};
        more.SetResourceReference(StyleProperty,"Disclosure");chat.Children.Add(more);
        var plain=new StackPanel{Visibility=Visibility.Collapsed};chat.Children.Add(plain);
        more.Checked+=(_,_)=>plain.Visibility=Visibility.Visible;
        more.Unchecked+=(_,_)=>plain.Visibility=Visibility.Collapsed;
        var reply=Input(plain,T("Plan reply","رد الخطة"),4096);
        reply.FlowDirection=FlowDirection.LeftToRight;reply.AcceptsReturn=true;
        // Keep the task, proposal and review together above optional tools.
        foreach(var section in new[]{assist,launcher}){
            var container=(Border)section.Parent;
            page.Children.Remove(container);
            page.Children.Add(container);
        }
        var places=new List<(Button Item,FrameworkElement Card)>();
        double Offset(FrameworkElement card)=>card.TranslatePoint(new Point(),page).Y+page.Margin.Top;
        void Jump(string name,string icon,StackPanel section){
            var card=(FrameworkElement)section.Parent;
            places.Add((Nav(jumps,name,icon,()=>{
                scroll.ScrollToVerticalOffset(Offset(card)-20);
                // Settle first, so moving focus does not fight the scroll.
                scroll.UpdateLayout();
                card.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            }),card));
        }
        places.Add((Nav(jumps,T("Back to task","العودة للمهمة"),"M4,16 L5,12 L14,3 L17,6 L8,15 Z",()=>{
            scroll.ScrollToTop();scroll.UpdateLayout();prompt.Focus();
        }),(FrameworkElement)composer.Parent));
        scroll.ScrollChanged+=(_,_)=>{
            var at=places[0].Item;
            foreach(var (item,card) in places)if(Offset(card)<=scroll.VerticalOffset+60)at=item;
            foreach(var (item,_) in places)Here(item,item==at);
        };
        Jump(T("Assistant","المساعد"),"M10,3 A2.5,2.5 0 0 1 12.5,5.5 V9.5 A2.5,2.5 0 0 1 7.5,9.5 V5.5 A2.5,2.5 0 0 1 10,3 Z M4.5,9.5 A5.5,5.5 0 0 0 15.5,9.5 M10,15 V18",assist);
        Jump(T("App search","بحث التطبيقات"),"M13,8.5 A4.5,4.5 0 1 1 4,8.5 A4.5,4.5 0 1 1 13,8.5 M12,12 L17,17",launcher);
        var budget=Section(T("Flexible planning","التخطيط المرن"),
            T("Try Suggest steps first. For other tasks, reserve up to 5 prompt copies per assistant here. Higher balance goes first. No account access. Local mode needs 3 GiB free for Gemma 1B or 6 for 4B.",
              "جرّب اقتراح الخطوات أولًا. للمهام الأخرى حدّد حتى ٥ نسخ لكل مساعد. الأولوية للرصيد الأكبر. لا وصول للحساب. الوضع المحلي يحتاج ٣ جيجابايت لنموذج Gemma 1B أو ٦ لنموذج 4B."));
        var choices=Row(budget);
        ComboBox Number(WrapPanel row,string name,int first,int count){
            row.Children.Add(Label(name,14));
            var box=new ComboBox{ItemsSource=Enumerable.Range(first,count),SelectedIndex=0,Width=76,Margin=new Thickness(8,4,18,4)};
            AutomationProperties.SetName(box,name);row.Children.Add(box);return box;
        }
        var claude=Number(choices,"Claude",0,6);
        var codex=Number(choices,"Codex",0,6);
        var local=new CheckBox{Content=T("Local only · Gemma","محلي فقط · Gemma"),IsChecked=true,VerticalAlignment=VerticalAlignment.Center};
        choices.Children.Add(local);
        var route=Row(budget);
        var library=Section(T("Reusable steps","خطوات قابلة لإعادة الاستخدام"),
            T("Keep a proposal in a slot for this session. Remember saves just these control names under your Windows account. Recall replaces the session slot. Forget clears both.",
              "احتفظ بالمقترح في خانة للجلسة. تذكّر يحفظ أسماء العناصر فقط بحساب Windows. الاستعادة تستبدل خانة الجلسة والنسيان يمسح النسختين."));
        Jump(T("Budgets","الأرصدة"),"M4,16 V11 M10,16 V4 M16,16 V8",budget);
        Jump(T("Saved steps","الخطوات المحفوظة"),"M5,3 H15 V17 L10,13 L5,17 Z",library);
        var slots=Row(library);
        var slot=Number(slots,T("Slot","خانة"),1,3);
        var workflows=new Workflow?[3];
        var summary=Label("",14,true);library.Children.Add(summary);
        library.Children.Add(Label(T("New values in field order, separated by | without spaces around it","قيم جديدة بترتيب الحقول، افصلها بعلامة | دون مسافات حولها"),13));
        var values=Input(library,T("Fresh values","قيم جديدة"),483);
        var reuse=Row(library);
        // Room below the last card lets every section reach the top of the page.
        var tail=new Border();page.Children.Add(tail);
        scroll.SizeChanged+=(_,_)=>tail.Height=Math.Max(36,scroll.ActualHeight-((FrameworkElement)library.Parent).ActualHeight-20);
        var status=Live(T("Ready · Nothing shared","جاهز · لم تتم مشاركة شيء"),14,true);
        var strip=new DockPanel{Margin=new Thickness(24,8,16,8)};
        var edge=Foot(strip);
        DockPanel.SetDock(edge,Dock.Bottom);shell.Children.Add(edge);
        micState.TextWrapping=TextWrapping.NoWrap;
        strip.Children.Add(micState);
        var emergency=Make(StopAll,()=>Signal("stop"),"Stop");emergency.Margin=new Thickness(0);
        DockPanel.SetDock(emergency,Dock.Right);strip.Children.Add(emergency);
        status.Margin=new Thickness(18,0,18,0);status.MaxHeight=80;status.TextTrimming=TextTrimming.CharacterEllipsis;
        status.SetBinding(ToolTipProperty,new Binding("Text"){Source=status});
        strip.Children.Add(status);
        shell.Children.Add(scroll);
        // Session memory contains no transcript. A proposal can be referenced only until it changes.
        int completedHere=0, reviewing=0;
        string? reviewField=null;
        string lastCompleted="";
        TaskCard? cardNow=null;
        Observation? watched=null;
        // Clear the human-readable mapping on any edit, including a new card.
        reply.TextChanged+=(_,_)=>{
            preview.Text="";preview.Visibility=Visibility.Collapsed;empty.Visibility=Visibility.Visible;
            empty.Text=reply.Text.Length==0?nothing:cardNow==null?T("Choose Watch before adding a plan.","اختر راقب قبل إضافة خطة."):
                T("No readable steps yet. Check the plan text below.","لا توجد خطوات مقروءة بعد. راجع نص الخطة بالأسفل.");
            if(reply.Text.Length!=0)more.IsChecked=true;
            if(cardNow==null||reply.Text.Length==0)return;
            try{
                var steps=cardNow.DecodeReply(reply.Text).Sequence!;
                preview.Text=string.Join("\n",steps.Select((s,i)=>$"{i+1}. "+(s.Action=="fill"
                    ?T($"Fill {s.Control} with “{s.Text}”",$"اكتب «{s.Text}» في {s.Control}")
                    :T($"Press {s.Control}",$"اضغط {s.Control}"))));
                preview.Visibility=Visibility.Visible;empty.Visibility=Visibility.Collapsed;
                // Readable steps replace the raw text unless it is being edited.
                if(!reply.IsKeyboardFocused)more.IsChecked=false;
            }catch(Exception){/* Incomplete replies have no preview. Review validates again. */}
        };
        CancellationTokenSource? current=null;
        SpeechRecognitionEngine? mic=null;
        SpeechSynthesizer? speech=null;
        Conversation voice=null!;
        Island? compact=null;
        Win.Pt? anchor=null;
        LocalTarget? islandTarget=null;
        bool rechecking=false;
        void SuspendIsland(){
            follow.IsChecked=false;
            if(rechecking)current?.Cancel();
            ShowMic();
        }
        void ResumeIsland(){
            if(islandTarget==null||current!=null||compact?.IsVisible!=true)return;
            if(!islandTarget.Equals(windows.SelectedItem)){islandTarget=null;ShowMic();return;}
            _=Run("island");
        }
        void PermitIsland(bool allow){
            if(allow&&current!=null)return;
            islandTarget=allow?windows.SelectedItem as LocalTarget:null;
            if(islandTarget==null){
                SuspendIsland();
                status.Text=allow?T("Choose a window first.","اختر نافذة أولًا."):T("Local Watch off.","المراقبة المحلية متوقفة.");
                return;
            }
            ResumeIsland();
        }
        string? stopNote=null;
        void ShowMic(){
            var text=mic!=null?T("● Dictating","● إملاء"):voice.Listening?T("● Listening","● الاستماع يعمل"):T("○ Microphone off","○ الميكروفون متوقف");
            micState.Text=text;
            if(compact?.FindName("MicState") is TextBlock small)small.Text=text;
            bool active=current!=null||mic!=null||voice.Listening;
            light(active);
            compact?.Display(current!=null,mic!=null||voice.Listening,
                (follow.IsChecked==true&&watched!=null)||(rechecking&&islandTarget!=null),islandTarget!=null);
        }
        // Listening and following need a visible indicator in one of the two views.
        bool Shown()=>compact?.IsVisible==true||host.IsVisible&&host.WindowState!=WindowState.Minimized;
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
        // One session, two views. Only the visible window changes.
        void View(bool quick){
            if(!quick){
                compact?.Close();host.Show();
                if(host.WindowState==WindowState.Minimized)host.WindowState=WindowState.Normal;
                host.Activate();return;
            }
            if(compact!=null){compact.Show();compact.Activate();compact.Wake();return;}
            var small=compact=Floating(host,prompt,status,Listen,()=>Interrupt(null),()=>Signal("stop"),Teach,ToggleCompact,verb=>_=Run(verb),windows,preview,PermitIsland,ResumeIsland,SuspendIsland,anchor);
            small.PreviewKeyDown+=Keys;
            small.Closed+=(_,_)=>{anchor=small.Anchor;compact=null;SuspendIsland();StopMic();voice.Stop();ShowMic();};
            ShowMic();small.Show();small.Activate();
            host.Hide();
            // The tray brings the dashboard back once setup is finished.
            if(Prefs.Current.Ready)Hide();
        }
        void ToggleCompact()=>View(compact==null);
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
            if(sampling||current!=null||cardNow is not TaskCard previous||!Shown())return;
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
            islandTarget=null;follow.IsChecked=false;monitor.Stop();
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
        voice.Level=level=>compact?.Meter(level);
        ShowMic();
        void Silence(){StopMic();voice.Stop();Quiet();ShowMic();}
        host.StateChanged+=(_,_)=>{if(host.WindowState==WindowState.Minimized)Silence();};
        host.IsVisibleChanged+=(_,_)=>{if(!Shown())Silence();};
        stopStudio=Stop;viewStudio=View;
        host.Closed+=(_,_)=>{compact?.Close();Stop();voice.Dispose();speech?.Dispose();stopStudio=null;viewStudio=null;studio=null;};
        host.PreviewKeyDown+=Keys;
        string Changed()=>T("Controls changed. Check partial edits, Watch again and request new steps for remaining work.",
            "تغيرت العناصر. راجع التعديلات، ثم راقب مجددًا واطلب خطوات جديدة لما تبقى.");
        void Reset(bool keepProgress=false){
            if(!keepProgress){completedHere=0;lastCompleted="";}
            if(!keepProgress)islandTarget=null;
            follow.IsChecked=false;cardNow=null;watched=null;fields.ItemsSource=null;fields.Visibility=Visibility.Collapsed;reply.Clear();
            ShowMic();
        }
        void Refresh(){
            Reset();
            var list=new List<LocalTarget>();
            foreach(var h in sourcesForWatch())try{list.Add(LocalTarget.Read(h));}catch(Exception){}
            windows.ItemsSource=list;
            status.Text=T("Select a window or open Practice to start.","حدّد نافذة أو افتح تجربة للبدء.");
        }
        windows.SelectionChanged+=(_,_)=>{Reset();if(compact==null)prompt.Clear();values.Clear();};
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
                engine.AudioLevelUpdated+=(_,e)=>Dispatcher.InvokeAsync(()=>{if(mic==engine)compact?.Meter(e.AudioLevel);});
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
            rechecking=verb=="island";
            var token=life.Token;ShowMic();
            foreach(var b in controls)b.IsEnabled=false;
            budget.IsEnabled=library.IsEnabled=search.IsEnabled=apps.IsEnabled=follow.IsEnabled=windows.IsEnabled=fields.IsEnabled=prompt.IsEnabled=reply.IsEnabled=false;
            bool hidden=false,homeUp=false,hostUp=false;
            void Away(){
                homeUp=IsVisible;hostUp=host.IsVisible;hidden=true;
                compact?.Hide();host.Hide();Hide();
            }
            try{
                int index=slot.SelectedIndex;
                if(verb is "remember" or "recall" or "forget"){
                    Silence();Invalidate();values.Clear();
                    if(verb=="remember"){
                        var flow=workflows[index]??throw new FormatException();
                        if(!Confirm(host,T($"Save or replace slot {index+1} on disk?",$"حفظ أو استبدال الخانة {index+1} على القرص؟"),
                            string.Join("\n",flow.Labels),T("Save","حفظ"))){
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
                if(verb=="island"){
                    if(compact?.IsVisible!=true||islandTarget!=target||!target.Equals(windows.SelectedItem))return;
                    if(watched!=null&&!seen.Same(watched)){Reset();status.Text=Changed();return;}
                    if(labels.Length==0){Reset();status.Text=T("No supported controls.","لا توجد عناصر مدعومة.");return;}
                    if(watched==null){
                        watched=seen;cardNow=new(target,labels);
                        fields.ItemsSource=labels;fields.Visibility=Visibility.Visible;
                        fields.SelectedIndex=Math.Max(0,Array.FindIndex(labels,s=>s.StartsWith("Field · ")));
                    }
                    follow.IsChecked=true;
                    status.Text=T("Watching locally · ","مراقبة محلية · ")+labels.Length;
                    return;
                }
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
                    Silence();Reset();Away();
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
                        bool agreed=Confirm(host,(provider+" "+T("Copy this exact prompt?","نسخ هذا الطلب؟")).Trim(),task,T("Copy","نسخ"));
                        token.ThrowIfCancellationRequested();
                        if(agreed){
                            if(!await StillCurrent())return;
                            Clipboard.SetText(task);
                            if(provider!="")balance.SelectedIndex--;
                            status.Text=provider!=""?T($"Paste once in {provider}. Check the reply here.",$"ألصق مرة في {provider}. راجع الرد هنا."):T("Paste in Claude or ChatGPT. Copy the reply, then choose Paste reply here.","ألصق الطلب في Claude أو ChatGPT. انسخ الرد ثم اختر لصق الرد هنا.");
                        }else status.Text=T("Nothing copied.","لم يُنسخ شيء.");
                    }else{
                        var model=provider==""?"gemma3:4b":provider;
                        if(!Confirm(host,model+" · "+T("Send to local Gemma?","إرسال إلى Gemma المحلي؟"),task,T("Send locally","إرسال محليًا"))){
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
                        Silence();Away();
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
                if(hidden&&studio==host){
                    if(homeUp)Show();
                    if(hostUp){host.Show();host.Activate();}
                    compact?.Show();
                }
                if(acting&&studio==host){
                    if(!succeeded){Reset();scroll.ScrollToTop();}
                    reviewing=0;reviewField=null;
                    if(!succeeded)voice.Stop();
                    ShowMic();
                    if(!token.IsCancellationRequested&&Shown())Progress(succeeded?T("Finished","انتهى"):T("Failed","لم يكتمل"));
                }
                rechecking=false;current=null;foreach(var b in controls)b.IsEnabled=true;
                if(studio==host)ShowMic();
                budget.IsEnabled=library.IsEnabled=search.IsEnabled=apps.IsEnabled=follow.IsEnabled=windows.IsEnabled=fields.IsEnabled=prompt.IsEnabled=reply.IsEnabled=true;
            }
        }
        var talk=Row(assist);
        talk.Children.Add(ActionButton(T("Listen on / off","تشغيل / إيقاف الاستماع"),Listen,true));
        talk.Children.Add(ActionButton(T("Interrupt","مقاطعة"),()=>Interrupt(null),false));
        Nav(corner,T("Compact view","عرض مصغّر"),"M3,5 H17 V11 H3 Z M7,15 H13",ToggleCompact);
        Nav(corner,T("Teach","تعليم"),"M3,4 H17 V13 H3 Z M10,13 V17 M6,17 H14 M6,10 Q8,5 10,8.5 T14,7",Teach);
        Nav(corner,Dashboard,"M3,9 L10,3 L17,9 M5,8 V17 H15 V8",()=>OpenPage(Prefs.Current.Ready?3:0));
        var buildLabel=Label("3.0.0 Beta 3 · M11",12);
        buildLabel.FlowDirection=FlowDirection.LeftToRight;buildLabel.HorizontalAlignment=HorizontalAlignment.Left;
        buildLabel.Margin=new Thickness(14,10,0,0);corner.Children.Add(buildLabel);
        WhenNarrow(host,buildLabel,narrow=>buildLabel.Visibility=narrow?Visibility.Collapsed:Visibility.Visible);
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
        assist.Children.Add(new Expander{Header=T("Assistant preferences","تفضيلات المساعد"),Content=options,Margin=new Thickness(0,8,0,0)});
        ComboBox Choice(string name,int index,params string[] items){
            var box=new ComboBox{ItemsSource=items,SelectedIndex=index,Margin=new Thickness(0,4,0,10)};
            AutomationProperties.SetName(box,name);options.Children.Add(Label(name,13));options.Children.Add(box);return box;
        }
        CheckBox Option(string name,bool on){
            var box=new CheckBox{Content=name,IsChecked=on,Margin=new Thickness(0,8,0,0)};options.Children.Add(box);return box;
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
        Add(opening,T("Open Notepad","افتح المفكرة"),"notepad");Add(opening,T("Calculator","الحاسبة"),"calculator");Add(opening,"WhatsApp","whatsapp");
        Add(sources,T("Refresh windows","تحديث النوافذ"),"refresh");Add(sources,T("Practice","تجربة"),"practice");
        Add(direct,T("Watch & suggest","راقب واقترح"),"quick",true);
        Add(direct,T("Watch","راقب"),"watch");Add(direct,T("Dictate · F8","إملاء · F8"),"mic");
        Add(guide,T("Do selected action","نفّذ الإجراء المحدد"),"direct",true);
        Add(guide,T("Guide me","أرشدني"),"guide");
        Add(guide,T("Draw over app","ارسم فوق التطبيق"),"draw");
        guide.Children.Add(follow);
        Add(run,T("Review plan","مراجعة الخطة"),"plan",true);Add(run,T("Paste reply","لصق الرد"),"paste");
        Add(send,T("Suggest steps","اقترح خطوات"),"suggest");
        Add(send,T("Copy for free chat","نسخ للمحادثة المجانية"),"copy");Add(send,T("Plan locally · Ollama","خطة محلية · Ollama"),"model");
        Add(route,T("Plan by budget","خطط حسب الرصيد"),"route",true);
        Add(slots,T("Keep steps","احتفظ بالخطوات"),"keep");
        Add(slots,T("Remember","تذكّر"),"remember");Add(slots,T("Recall","استعادة"),"recall");Add(slots,T("Forget","نسيان"),"forget");
        Add(reuse,T("Propose again","اقترح مجددًا"),"reuse",true);
        Add(questions,T("Read status aloud","قراءة الحالة"),"speak");
        // Enter asks for a local proposal, never for approval.
        prompt.KeyDown+=(_,e)=>{
            if(e.Key==Key.Enter&&!e.IsRepeat&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;_=Run("quick");}
        };
        Refresh();
        if(quickly){
            // The quick window is owned by the workspace, which stays hidden until it is asked for.
            new System.Windows.Interop.WindowInteropHelper(host).EnsureHandle();View(true);
        }else host.Show();
        _=LoadApps();
    }
}
