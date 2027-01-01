using System;
using static Prefs;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

sealed partial class SetupWindow : Window {
    static readonly string root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
    readonly string[] clients={"Codex","Claude","Desktop"};
    readonly TextBlock[] captions=new TextBlock[3];
    readonly Button[] actions=new Button[3];
    readonly TextBlock feedback=Live("Checking local connections…",13);
    readonly StackPanel body=new(){Margin=new Thickness(36,10,36,36),MaxWidth=760};
    bool busy;
    Button connectAll=null!;
    static readonly string[] displayNames={"Codex","Claude Code","Claude Desktop"};
    static bool DesktopRunning(){
        foreach(var process in Process.GetProcessesByName("Claude")){
            using(process){
                try{
                    // Claude Code also ships a claude.exe console client.
                    var path=process.MainModule?.FileName;
                    if(process.MainWindowHandle!=0||path==null||
                       path.Contains(@"\WindowsApps\Claude_",StringComparison.OrdinalIgnoreCase)||
                       path.Contains(@"\AnthropicClaude\",StringComparison.OrdinalIgnoreCase)||
                       path.Contains(@"\AppData\Local\Claude\",StringComparison.OrdinalIgnoreCase))return true;
                }catch(InvalidOperationException){}
                catch(System.ComponentModel.Win32Exception){return true;}
            }
        }
        return false;
    }
    async Task<string> ConnectSelected(string selected){
        var results=new System.Collections.Generic.List<string>();
        for(int i=0;i<clients.Length;i++){
            string client=clients[i];
            if(selected!=""&&client!=selected)continue;
            if(actions[i].Tag is not string verb||verb is not ("connect" or "switch"))continue;
            string label=displayNames[i];
            if(client=="Desktop"&&DesktopRunning()){
                results.Add(T("Quit Claude Desktop, then click Connect.","أغلق Claude Desktop ثم اختر ربط."));
                continue;
            }
            feedback.Text=T("Connecting ","جارٍ ربط ")+label+"…";
            try{
                // Only execute the operation shown on the row. The helper checks
                // the registration again and refuses to overwrite custom settings.
                await Helper(verb,client);
                results.Add(T("Restart ","أعد تشغيل ")+label+".");
            }catch(Exception){
                results.Add(label+T(" could not connect. Check Repair."," تعذر الربط. راجع الإصلاح."));
            }
        }
        return string.Join("  ",results);
    }
    static TextBlock Label(string text,double size,bool strong=false)=>Word(new TextBlock(),text,size,strong);
    // Changes are announced to screen readers.
    static TextBlock Live(string text,double size,bool strong=false){
        var line=Word(new LiveText(),text,size,strong);
        AutomationProperties.SetLiveSetting(line,AutomationLiveSetting.Polite);return line;
    }
    static TextBlock Word(TextBlock line,string text,double size,bool strong){
        line.Text=Translate(text);line.FontSize=size;line.TextWrapping=TextWrapping.Wrap;
        line.VerticalAlignment=VerticalAlignment.Center;
        line.SetResourceReference(TextBlock.ForegroundProperty,strong?"Ink":"Slate");
        if(size>=24)line.FontFamily=Brand.Display;
        else if(strong)line.FontWeight=FontWeights.SemiBold;
        else line.LineHeight=Math.Round(size*1.5);
        if(strong&&size>=17)AutomationProperties.SetHeadingLevel(line,size>=24?AutomationHeadingLevel.Level1:AutomationHeadingLevel.Level2);
        return line;
    }
    static Button ActionButton(string text,Action click,bool primary=false)=>Make(text,click,primary?"Primary":"Quiet");
    static Button Make(string text,Action click,string style){
        var b=new Button{Content=Translate(text),Margin=new Thickness(0,4,8,4)};
        b.SetResourceReference(StyleProperty,style);
        b.Click+=(_,_)=>click();return b;
    }
    static Border Surface(UIElement content)=>new Pane{Padding=new Thickness(20),Margin=new Thickness(0,16,0,0),Child=content};
    // The strip under every page that keeps Stop in view.
    static Border Foot(UIElement content){
        var strip=new Border{BorderThickness=new Thickness(0,1,0,0),Child=content};
        strip.SetResourceReference(Border.BackgroundProperty,"Pane");
        strip.SetResourceReference(Border.BorderBrushProperty,"Rim");
        return strip;
    }
    static Border Rule(){
        var line=new Border{Height=1,Margin=new Thickness(0,14,0,14)};
        line.SetResourceReference(Border.BackgroundProperty,"Line");return line;
    }
    // Refusal is the default answer. Enter, Esc and closing the window all mean no.
    static bool Confirm(Window owner,string title,string text,string yes){
        var ask=new Window{Title=title,Width=Math.Min(560,SystemParameters.WorkArea.Width),MaxHeight=SystemParameters.WorkArea.Height*.85,
            SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,FlowDirection=owner.FlowDirection,
            WindowStartupLocation=owner.IsVisible?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen};
        if(owner.IsVisible)ask.Owner=owner;
        Brand.Dress(ask,Dark);
        var layout=new DockPanel{Margin=new Thickness(26,20,26,18)};
        var heading=Label(title,18,true);DockPanel.SetDock(heading,Dock.Top);layout.Children.Add(heading);
        var row=new WrapPanel{Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(row,Dock.Bottom);layout.Children.Add(row);
        var refuse=Make(T("No, go back","لا، رجوع"),()=>{},"Primary");
        refuse.IsCancel=refuse.IsDefault=true;
        row.Children.Add(refuse);
        row.Children.Add(Make(yes,()=>ask.DialogResult=true,"Quiet"));
        // Assigned directly: what is approved must never pass through the phrase table.
        var exact=Label("",14);exact.Text=text;exact.SetResourceReference(TextBlock.ForegroundProperty,"Ink");
        var sheet=new Pane{Padding=new Thickness(16,12,12,12),Margin=new Thickness(0,12,0,0),
            Child=new ScrollViewer{Content=exact,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        // Opaque, so nothing behind the window can affect what is being approved.
        sheet.SetResourceReference(Border.BackgroundProperty,"Card");layout.Children.Add(sheet);
        ask.Content=layout;
        ask.Loaded+=(_,_)=>refuse.Focus();
        return ask.ShowDialog()==true;
    }
    void Connections(StackPanel dest){
        var intro=Label("Connect your assistants",19,true);
        var heading=new DockPanel{Margin=new Thickness(0,30,0,4)};
        connectAll=ActionButton(T("Connect all","ربط الكل"),()=>_=Run("auto"),true);
        connectAll.IsEnabled=false;connectAll.Margin=new Thickness(12,0,0,0);
        DockPanel.SetDock(connectAll,Dock.Right);heading.Children.Add(connectAll);
        heading.Children.Add(intro);dest.Children.Add(heading);
        dest.Children.Add(Label(T("Connect one assistant or all ready assistants. Each connection still requires your approval for actions. Skip Claude Desktop if you use the separate Omvia extension.","اربط مساعدًا أو كل المساعدين الجاهزين. تبقى موافقتك مطلوبة للإجراءات. تخطّ Claude Desktop إذا كنت تستخدم إضافة Omvia المستقلة."),14));
        var list=new StackPanel();dest.Children.Add(Surface(list));
        for(int i=0;i<clients.Length;i++){
            int index=i;
            if(i>0)list.Children.Add(Rule());
            var row=new DockPanel();
            var mark=Brand.Agent(clients[i],28);
            mark.Margin=new Thickness(0,0,16,0);row.Children.Add(mark);
            var guide=Make("Guide",()=>Open("Guide.html"),"Ghost");
            guide.Margin=new Thickness(4,0,0,0);
            DockPanel.SetDock(guide,Dock.Right);row.Children.Add(guide);
            var action=actions[i]=ActionButton("Checking",()=>{
                var verb=actions[index].Tag as string;
                if(verb is "connect" or "switch")_=Run("auto",clients[index]);
                else if(verb=="disconnect")_=Run("disconnect",clients[index]);
                else _=Run("status");
            });
            action.MinWidth=104;action.IsEnabled=false;action.Margin=new Thickness(12,0,0,0);
            DockPanel.SetDock(action,Dock.Right);row.Children.Add(action);
            var labels=new StackPanel();
            labels.Children.Add(Label(i==0?T("Codex · Use your ChatGPT account","Codex · استخدم حساب ChatGPT"):i==1?"Claude Code":"Claude Desktop",15,true));
            captions[i]=Label("Checking…",13);labels.Children.Add(captions[i]);row.Children.Add(labels);
            list.Children.Add(row);
        }
        var input=new TextBox{MaxLength=4096,MinHeight=64,MaxHeight=130,AcceptsReturn=true,Margin=new Thickness(0,10,0,0),
            TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        AutomationProperties.SetName(input,T("JSON reply from your chat","رد JSON من المحادثة"));
        var manual=new StackPanel();
        manual.Children.Add(Label("Save the prompt in your chat instructions. With the browser extension, select the JSON reply and right-click → Review in Omvia. Or paste it here. Check the target before approving. Never paste secrets.",13));
        manual.Children.Add(input);
        var buttons=new WrapPanel{Margin=new Thickness(0,8,0,0)};
        buttons.Children.Add(ActionButton("Copy prompt",()=>{
            try{
                Clipboard.SetText("""Return one Omvia JSON object without markdown. Example {"app":"chrome","title_contains":"Research notes","steps":[{"action":"fill","control":"Draft","text":"Example"},{"action":"invoke","control":"Preview"}]}. Use a process name without .exe and unique title fragment. Up to 4 distinct controls in one window. Only fill known empty fields (120 characters each). Optional final low-risk button only. No sending, credentials, approvals, destructive or sensitive actions. Ask about missing details. My task is """);
                feedback.Text=T("Prompt copied. Add your task in the chat.","تم النسخ. أضف مهمتك في المحادثة.");
            }catch(Exception){feedback.Text=T("Clipboard busy. Try again.","الحافظة مشغولة. حاول مجددًا.");}
        }));
        buttons.Children.Add(ActionButton("Review action",()=>_=Run("paste",input.Text),true));
        manual.Children.Add(buttons);
        dest.Children.Add(new Expander{Header=T("Free chat  ·  Copy prompt or paste a plan","محادثة مجانية · انسخ التعليمات أو الصق خطة"),Content=manual,Margin=new Thickness(0,16,0,0)});
        var tools=new WrapPanel();
        tools.Children.Add(ActionButton("Check installation",()=>_=Run("check")));
        tools.Children.Add(ActionButton(T("Repair","إصلاح"),()=>Render(7)));
        tools.Children.Add(ActionButton("Chrome / Edge folder",()=>Open("Browser")));
        tools.Children.Add(ActionButton("Export Claude extension",()=>_=Run("extension")));
        tools.Children.Add(ActionButton("Try demo",()=>Open("engine/Omvia.exe")));
        tools.Children.Add(ActionButton("Safety rules",()=>Open("Security.txt")));
        tools.Children.Add(ActionButton("Guide",()=>Open("Guide.html")));
        tools.Children.Add(ActionButton("Credits",()=>Open("Credits.txt")));
        tools.Children.Add(ActionButton("Open logs",()=>{
            try{
                Directory.CreateDirectory(CrashLog.Folder);
                Process.Start(new ProcessStartInfo(CrashLog.Folder){UseShellExecute=true});
            }catch(Exception){feedback.Text=T("Could not open the diagnostics folder.","تعذر فتح مجلد التشخيص.");}
        }));
        dest.Children.Add(new Expander{Header=T("Setup, guides and diagnostics","الإعداد والأدلة والتشخيص"),Content=tools});
    }
    void Open(string relative){
        try{
            var path=Path.Combine(root,relative);
            var start=new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=root};
            if(relative.EndsWith(".exe"))start.ArgumentList.Add("--demo");
            Process.Start(start);
        }catch(Exception){feedback.Text=T("Could not open this item. Run setup again to repair the installation.","تعذر فتح هذا العنصر. أعد تشغيل المثبّت لإصلاح التثبيت.");}
    }
    internal static async Task<string> Helper(string command,string name=""){
        var info=new ProcessStartInfo(Path.Combine(root,"runtime/python.exe")){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=root,
            RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,
            StandardInputEncoding=new System.Text.UTF8Encoding(false),
            StandardOutputEncoding=System.Text.Encoding.UTF8,
            ArgumentList={"-I","-B",Path.Combine(root,"connect.py"),command,command=="paste"?"":name}};
        using var p=Process.Start(info)??throw new IOException();
        if(command=="paste")await p.StandardInput.WriteAsync(name);
        p.StandardInput.Close();
        var output=p.StandardOutput.ReadToEndAsync();
        var errors=p.StandardError.ReadToEndAsync();
        await p.WaitForExitAsync();
        await errors;
        if(p.ExitCode!=0)throw new IOException();
        return (await output).Trim();
    }
    async Task Run(string operation,string name="",string? note=null){
        if(busy)return;
        if(operation=="disconnect"&&name=="Desktop"&&DesktopRunning()){
            feedback.Text=T("Quit Claude Desktop before disconnecting.","أغلق Claude Desktop قبل قطع الاتصال.");return;
        }
        busy=true;connections.IsEnabled=false;
        feedback.Text=T("Working…","جارٍ التنفيذ…");
        try{
            if(operation=="paste"){
                feedback.Text=await Helper(operation,name);
                return;
            }
            if(operation=="extension"){
                feedback.Text=T("Preparing the local Claude Desktop extension…","جارٍ تجهيز إضافة Claude Desktop المحلية…");
                await Helper(operation);
                var folder=Path.GetFullPath(Path.Combine(CrashLog.Folder,"..","Extensions"));
                Process.Start(new ProcessStartInfo(folder){UseShellExecute=true});
                feedback.Text=T("Open Omvia.mcpb in Claude Desktop using Settings → Extensions → Install Extension. Update or remove it separately.",
                    "افتح Omvia.mcpb في Claude Desktop من Settings ثم Extensions ثم Install Extension. حدّثها أو أزلها بشكل منفصل.");
                return;
            }
            string summary="";
            if(operation=="auto")summary=await ConnectSelected(name);
            else if(operation!="status")await Helper(operation,name);
            var states=(await Helper("status")).Split('\n');
            for(int i=0;i<clients.Length;i++){
                var (caption,button,verb)=states[i].Trim() switch{
                    "connected"=>("Connected to this installation","Disconnect","disconnect"),
                    "available"=>("Ready to connect","Connect","connect"),
                    "source"=>(T("Connect replaces the development link with this copy","الربط يستبدل اتصال التطوير بهذه النسخة"),"Connect","switch"),
                    "missing"=>(i==2?"Open Claude Desktop once or see guide":"Install the client CLI and refresh","Refresh","status"),
                    "custom"=>("A different configuration uses this name","Refresh","status"),
                    "orphan"=>("Registered but client CLI not found","Refresh","status"),
                    _=>("Unable to read client settings","Refresh","status")};
                captions[i].Text=Translate(caption);actions[i].Content=Translate(button);actions[i].Tag=verb;actions[i].IsEnabled=true;
            }
            connectAll.IsEnabled=Array.Exists(actions,a=>a.Tag is "connect" or "switch");
            RefreshTray();
            if(page==2)Render(2);
            feedback.Text=note??operation switch{
                "auto"=>summary,
                "check"=>"Passed. Both local bridges, all five tools and window checks responded. No desktop input was sent.",
                "status"=>"Reopen the client after connecting. You can close this window while your assistants work.",
                _=>"Settings updated. Restart "+name+" to apply the change."};
        }catch(Exception error){
            CrashLog.Write("setup-helper",error);
            feedback.Text="Could not complete the check or change. Refresh to check status, then see the guide for troubleshooting.";
        }finally{feedback.Text=Translate(feedback.Text);busy=false;connections.IsEnabled=true;}
    }
}
