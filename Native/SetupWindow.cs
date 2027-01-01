using System;
using static Prefs;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

sealed partial class SetupWindow : Window {
    static readonly string root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,".."));
    static Brush ink=new SolidColorBrush(Color.FromRgb(26,34,52));
    static Brush slate=new SolidColorBrush(Color.FromRgb(79,91,114));
    readonly string[] clients={"Codex","Claude","Desktop"};
    readonly TextBlock[] captions=new TextBlock[3];
    readonly Button[] actions=new Button[3];
    readonly TextBlock feedback=Label("Checking local connections…",13);
    readonly StackPanel body=new(){Margin=new Thickness(26,20,26,22)};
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
    static TextBlock Label(string text,double size,bool strong=false){
        return new TextBlock{Text=Translate(text),Foreground=strong?ink:slate,FontSize=size,
            FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,
            VerticalAlignment=VerticalAlignment.Center};
    }
    static Button ActionButton(string text,Action click,bool primary=false){
        var b=new Button{Content=Translate(text),Cursor=System.Windows.Input.Cursors.Hand,Padding=new Thickness(12,7,12,7),
            FontSize=13,FontWeight=FontWeights.SemiBold,BorderThickness=new Thickness(0),
            Foreground=primary?paper:ink,Background=primary?ink:chip,
            Margin=new Thickness(0,2,7,3),VerticalAlignment=VerticalAlignment.Center};
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(15));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Button.PaddingProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        border.AppendChild(content);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
        b.MouseEnter+=(_,_)=>b.Opacity=.8;b.MouseLeave+=(_,_)=>b.Opacity=1;
        b.Click+=(_,_)=>click();return b;
    }
    void Connections(StackPanel dest){
        var intro=Label("Connect your assistants",17,true);
        var heading=new DockPanel{Margin=new Thickness(0,14,0,5)};
        connectAll=ActionButton(T("Connect all","ربط الكل"),()=>_=Run("auto"),true);
        connectAll.IsEnabled=false;
        DockPanel.SetDock(connectAll,Dock.Right);heading.Children.Add(connectAll);
        heading.Children.Add(intro);dest.Children.Add(heading);
        dest.Children.Add(Label(T("Connect one assistant or all ready assistants. Each connection still requires your approval for actions. Skip Claude Desktop if you use the separate Omvia extension.","اربط مساعدًا أو كل المساعدين الجاهزين. تبقى موافقتك مطلوبة للإجراءات. تخطّ Claude Desktop إذا كنت تستخدم إضافة Omvia المستقلة."),14));
        for(int i=0;i<clients.Length;i++){
            int index=i;
            var row=new DockPanel();
            var mark=DropMark.Create(clients[i],30);
            mark.Margin=new Thickness(0,0,14,0);row.Children.Add(mark);
            var guide=ActionButton("Guide",()=>Open("Guide.html"));
            DockPanel.SetDock(guide,Dock.Right);row.Children.Add(guide);
            var action=actions[i]=ActionButton("Checking",()=>{
                var verb=actions[index].Tag as string;
                if(verb is "connect" or "switch")_=Run("auto",clients[index]);
                else if(verb=="disconnect")_=Run("disconnect",clients[index]);
                else _=Run("status");
            },true);
            action.MinWidth=98;action.IsEnabled=false;
            DockPanel.SetDock(action,Dock.Right);row.Children.Add(action);
            var labels=new StackPanel();
            labels.Children.Add(Label(i==0?T("Codex · Use your ChatGPT account","Codex · استخدم حساب ChatGPT"):i==1?"Claude Code":"Claude Desktop",16,true));
            captions[i]=Label("Checking…",13);labels.Children.Add(captions[i]);row.Children.Add(labels);
            dest.Children.Add(new Border{CornerRadius=new CornerRadius(14),Background=card,
                Margin=new Thickness(0,11,0,0),Padding=new Thickness(17,13,7,13),Child=row});
        }
        feedback.Margin=new Thickness(2,9,2,0);
        dest.Children.Add(feedback);
        var options=new WrapPanel{Margin=new Thickness(0,14,0,6)};
        options.Children.Add(ActionButton("Chrome / Edge folder",()=>Open("Browser")));
        options.Children.Add(ActionButton("Export Claude extension",()=>_=Run("extension")));
        var input=new TextBox{MaxLength=4096,MinHeight=54,MaxHeight=105,AcceptsReturn=true,
            TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(7)};
        var manual=new StackPanel();
        manual.Children.Add(Label("Save the prompt in your chat instructions. With the browser extension, select the JSON reply and right-click → Review in Omvia. Or paste it here. Check the target before approving. Never paste secrets.",13));
        manual.Children.Add(input);
        var buttons=new WrapPanel{Margin=new Thickness(0,6,0,4)};
        buttons.Children.Add(ActionButton("Copy prompt",()=>{
            try{
                Clipboard.SetText("Return only one Omvia JSON object, without markdown, like {\"app\":\"chrome\",\"title_contains\":\"Research notes\",\"action\":\"fill\",\"control\":\"Draft\",\"text\":\"Example\"}. Use a Windows process name without .exe, unique title fragment and exact accessible name. Only fill an empty plain field (one line, 120 characters max) or use action invoke on a harmless button and omit text. Ask for missing details. Never guess or request secrets, submissions, approvals or destructive actions. My task is ");
                feedback.Text=T("Prompt copied. Add your task in the chat.","تم النسخ. أضف مهمتك في المحادثة.");
            }catch(Exception){feedback.Text="Clipboard busy. Try again.";}
        }));
        buttons.Children.Add(ActionButton("Review action",()=>_=Run("paste",input.Text),true));
        manual.Children.Add(buttons);
        dest.Children.Add(options);
        dest.Children.Add(new Expander{Header=T("Web chat  ·  Copy prompt or paste one action","محادثة الويب · انسخ التعليمات أو الصق طلبًا واحدًا"),Content=manual,FontSize=14,Foreground=ink});
        var tools=new WrapPanel{Margin=new Thickness(0,18,0,0)};
        tools.Children.Add(ActionButton(T("Repair","إصلاح"),()=>Render(7)));
        tools.Children.Add(ActionButton("Check installation",()=>_=Run("check")));
        tools.Children.Add(ActionButton("Try demo",()=>Open("engine/Omvia.exe")));
        tools.Children.Add(ActionButton("Safety rules",()=>Open("Security.txt")));
        tools.Children.Add(ActionButton("Guide",()=>Open("Guide.html")));
        tools.Children.Add(ActionButton("Credits",()=>Open("Credits.txt")));
        tools.Children.Add(ActionButton("Open logs",()=>{
            try{
                Directory.CreateDirectory(CrashLog.Folder);
                Process.Start(new ProcessStartInfo(CrashLog.Folder){UseShellExecute=true});
            }catch(Exception){feedback.Text="Could not open the diagnostics folder.";}
        }));
        dest.Children.Add(tools);
    }
    void Open(string relative){
        try{
            var path=Path.Combine(root,relative);
            var start=new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=root};
            if(relative.EndsWith(".exe"))start.ArgumentList.Add("--demo");
            Process.Start(start);
        }catch(Exception){feedback.Text="Could not open this item. Run setup again to repair the installation.";}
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
    async Task Run(string operation,string name=""){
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
                feedback.Text="Preparing the local Claude Desktop extension…";
                await Helper(operation);
                var folder=Path.GetFullPath(Path.Combine(CrashLog.Folder,"..","Extensions"));
                Process.Start(new ProcessStartInfo(folder){UseShellExecute=true});
                feedback.Text="Open Omvia.mcpb in Claude Desktop using Settings → Extensions → Install Extension. Update or remove it separately.";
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
            feedback.Text=operation switch{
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
