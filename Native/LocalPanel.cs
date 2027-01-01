using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using static Prefs;

sealed partial class SetupWindow {
    Window? localWindow;
    Action? stopLocal;
    void OpenLocal(){
        if(localWindow!=null){localWindow.Activate();return;}
        var host=localWindow=new Window{Owner=this,Title=T("Omvia · Local agents","أومفيا · مساعدون محليون"),
            Width=Math.Min(1000,SystemParameters.WorkArea.Width),Height=Math.Min(700,SystemParameters.WorkArea.Height),
            MinWidth=Math.Min(440,SystemParameters.WorkArea.Width),MinHeight=Math.Min(340,SystemParameters.WorkArea.Height),
            FlowDirection=FlowDirection,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        Brand.Dress(host,Dark);
        var layout=new StackPanel{Margin=new Thickness(30,22,30,30)};
        var shell=new DockPanel();host.Content=shell;
        var foot=new DockPanel{Margin=new Thickness(24,8,16,8),LastChildFill=false};
        var stopAll=Make(StopAll,()=>Signal("stop"),"Stop");stopAll.Margin=new Thickness(0);
        DockPanel.SetDock(stopAll,Dock.Right);foot.Children.Add(stopAll);
        foot.Children.Add(ActionButton(T("Refresh windows","تحديث النوافذ"),()=>{host.Close();OpenLocal();}));
        var edge=Foot(foot);
        DockPanel.SetDock(edge,Dock.Bottom);shell.Children.Add(edge);
        shell.Children.Add(new ScrollViewer{Content=layout,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        layout.Children.Add(Label(LocalName,28,true));
        layout.Children.Add(Label(T("Use two different windows at once. Finding and filling fields uses no AI quota. Visual previews and markers run one at a time.",
            "استخدم نافذتين مختلفتين معًا. البحث عن الحقول وتعبئتها لا يستهلك رصيد الذكاء الاصطناعي. المعاينات والمؤشرات تعمل منفردة."),14));
        var windows=new List<LocalTarget>();
        foreach(var h in Win.VisibleWindows()){
            try{windows.Add(LocalTarget.Read(h));}catch(Exception){}
        }
        host.Closed+=(_,_)=>{stopLocal?.Invoke();stopLocal=null;localWindow=null;};
        // Side by side, because the two agents work at the same time.
        var pair=new System.Windows.Controls.Primitives.UniformGrid{Margin=new Thickness(-7,0,-7,0)};
        WhenNarrow(host,pair,narrow=>{pair.Columns=narrow?1:2;pair.Rows=narrow?2:1;});
        for(int i=1;i<=2;i++)AddAgent("Local "+i,pair,windows);
        layout.Children.Add(pair);
        var note=Label(T("Optional AI uses Ollama on this PC with gemma3:4b. Install the model separately. Use only a trusted local service. Answers never run as commands.",
            "الذكاء الاصطناعي الاختياري يستخدم Ollama محليًا مع gemma3:4b. ثبّت النموذج منفصلًا. استخدم خدمة محلية موثوقة فقط. الإجابات لا تنفذ أوامر."),13);
        note.Margin=new Thickness(0,16,0,0);layout.Children.Add(note);
        host.Show();
    }
    void AddAgent(string name,Panel layout,List<LocalTarget> windows){
        var stack=new StackPanel();
        var surface=Surface(stack);surface.Margin=new Thickness(7,16,7,0);layout.Children.Add(surface);
        var head=new DockPanel();
        var mark=Brand.Agent(name,22);mark.Margin=new Thickness(0,0,12,0);head.Children.Add(mark);
        head.Children.Add(Label(name,17,true));stack.Children.Add(head);
        var target=new ComboBox{ItemsSource=windows,IsSynchronizedWithCurrentItem=false,Margin=new Thickness(0,12,0,0)};
        AutomationProperties.SetName(target,T("Choose a window","اختر نافذة"));
        stack.Children.Add(target);
        var fields=new ComboBox{Visibility=Visibility.Collapsed,Margin=new Thickness(0,8,0,0)};
        AutomationProperties.SetName(fields,T("Select a field","اختر حقلاً"));stack.Children.Add(fields);
        var prompt=new TextBox{MaxLength=500,TextWrapping=TextWrapping.Wrap,Tag=T("Draft or question","مسودة أو سؤال"),
            Margin=new Thickness(0,8,0,6),MinHeight=66,MaxHeight=110,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var help=T("Choose a window. Type a draft or question here, or use Win + H.","اختر نافذة. اكتب مسودة أو سؤالاً هنا أو استخدم Win + H.");
        AutomationProperties.SetName(prompt,help);stack.Children.Add(prompt);
        var row=new WrapPanel();stack.Children.Add(row);
        var result=Live(help,14);result.Margin=new Thickness(0,8,0,0);stack.Children.Add(result);
        CancellationTokenSource? active=null;
        void Stop()=>active?.Cancel();
        stopLocal+=Stop;
        var stop=Make(T("Stop","إيقاف"),Stop,"Stop");
        stop.IsEnabled=false;
        var actions=new List<Button>();
        target.SelectionChanged+=(_,_)=>{fields.ItemsSource=null;fields.Visibility=Visibility.Collapsed;result.Text=help;};
        async Task Run(string action){
            if(active!=null)return;
            var window=target.SelectedItem as LocalTarget;
            var field=fields.SelectedItem as string;
            var text=prompt.Text.Trim();
            if(window==null&&action!="ask"){result.Text=T("Choose a window first.","اختر نافذة أولاً.");return;}
            if((action=="guide"||action=="fill")&&field==null){
                result.Text=T("Find fields, then select one.","ابحث عن الحقول ثم اختر حقلاً.");return;
            }
            if((action is "fill" or "ask" or "view")&&text.Length==0||action=="fill"&&text.Length>120){
                result.Text=T("Enter a question or a draft of 1–120 characters.","أدخل سؤالاً أو مسودة من ١ إلى ١٢٠ حرفًا.");return;
            }
            using var pending=active=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var token=pending.Token;
            stop.IsEnabled=true;
            target.IsEnabled=fields.IsEnabled=prompt.IsEnabled=false;
            foreach(var button in actions)button.IsEnabled=false;
            result.Text=T("Checking…","جارٍ الفحص…");
            try{
                if(action=="fields"){
                    var list=await Task.Run(window!.Fields,token).WaitAsync(TimeSpan.FromSeconds(10),token);
                    fields.ItemsSource=list;fields.Visibility=list.Count==0?Visibility.Collapsed:Visibility.Visible;
                    if(list.Count==1)fields.SelectedIndex=0;
                    result.Text=list.Count==0?T("No unique named fields. Use a manual draft.","لا توجد حقول فريدة. اكتب المسودة يدويًا."):
                        T("Choose a field above. Show points to it without clicking.","اختر حقلاً بالأعلى. العرض يحدده بدون نقر.");
                    return;
                }
                if(action is "view" or "ask"){
                    result.Text=T("Checking local model…","جارٍ التحقق من النموذج المحلي…");
                    await LocalAgent.CheckModel(token);
                    if(action=="ask"){result.Text=await LocalAgent.Ask(text,null,token);return;}
                }
                if(action=="guide"&&localWindow!=null){
                    localWindow.WindowState=WindowState.Minimized;
                    WindowState=WindowState.Minimized;
                    await Task.Delay(280,token);
                }
                window!.Check();
                var pt=action=="guide"?await Task.Run(()=>window.Point(field!),token).WaitAsync(TimeSpan.FromSeconds(8),token):default;
                window.Check();
                var request=new Request(name,action,window.App,window.Caption,pt.X,pt.Y,
                    Text:action=="fill"?text:"",Control:action=="fill"?field!:"");
                result.Text=T("Review the Omvia panel.","راجع لوحة أومفيا.");
                var response=await LocalAgent.Run(request,token);
                if(response.TryGetProperty("guidance",out var revised)&&revised.GetString() is string replacement){
                    prompt.Text=replacement;
                    result.Text=T("Stopped. Review your revised draft.","تم الإيقاف. راجع المسودة.");return;
                }
                result.Text=response.GetProperty("message").GetString();
                if(action=="view"&&response.GetProperty("ok").GetBoolean()){
                    result.Text=T("Reading the approved crop locally…","جارٍ تحليل الجزء المحدد محليًا…");
                    result.Text=await LocalAgent.Ask(text,response.GetProperty("image").GetString()!,token);
                }
            }catch(OperationCanceledException){result.Text=T("Stopped. Check for partial changes.","توقف. تحقق من التغييرات.");}
            catch(Exception){result.Text=action is "view" or "ask"?
                T("Check Ollama and the local gemma3:4b model. No cloud fallback.","تحقق من Ollama والنموذج المحلي gemma3:4b. لا يوجد تحويل للسحابة."):
                T("Window unavailable or changed. Check the app before continuing.","تغيّرت النافذة أو لم تعد متاحة. تحقق من التطبيق.");}
            finally{
                if(action=="guide"&&localWindow!=null){WindowState=WindowState.Normal;localWindow.WindowState=WindowState.Normal;}
                active=null;stop.IsEnabled=false;
                target.IsEnabled=fields.IsEnabled=prompt.IsEnabled=true;
                foreach(var button in actions)button.IsEnabled=true;
            }
        }
        void Add(string label,string action){
            var button=ActionButton(label,()=>_=Run(action),action=="fields");
            actions.Add(button);row.Children.Add(button);
        }
        Add(T("Find fields","بحث عن حقول"),"fields");Add(T("Show","عرض"),"guide");Add(T("Fill draft","ملء المسودة"),"fill");
        Add(T("Ask locally","اسأل محليًا"),"ask");Add(T("Ask about window","اسأل عن النافذة"),"view");
        row.Children.Add(stop);
    }
}
