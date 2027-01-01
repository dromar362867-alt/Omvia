using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;
using static Prefs;

sealed partial class SetupWindow {
    const string startup=@"Software\Microsoft\Windows\CurrentVersion\Run";
    void Caption(string label){
        Line(label,14,true);((FrameworkElement)into.Children[^1]).Margin=new Thickness(0,16,0,6);
    }
    ComboBox Choice(string label,string[] values,int selected){
        Caption(label);
        var combo=new ComboBox{ItemsSource=values,SelectedIndex=selected};
        AutomationProperties.SetName(combo,label);into.Children.Add(combo);return combo;
    }
    TextBox Field(string label,string value){
        Caption(label);
        var field=new TextBox{Text=value,FlowDirection=FlowDirection.LeftToRight};
        AutomationProperties.SetName(field,label);into.Children.Add(field);return field;
    }
    CheckBox Toggle(string label,bool value){
        var box=new CheckBox{Content=label,IsChecked=value,Margin=new Thickness(0,16,0,0)};
        into.Children.Add(box);return box;
    }
    void Options(){
        var p=Prefs.Current;
        into=Group(T("Approval and safety","الموافقة والأمان"));
        var profile=Choice(T("Approval profile","نمط الموافقة"),[T("Strict","صارم"),T("Balanced","متوازن"),T("Trusted Session","جلسة موثوقة")],p.Profile);
        Line(T("Strict adds Review to every request. Balanced reviews warnings. Trusted Session also lets you opt in to one identical pointer move in the same window and sequence within 20 seconds. Stop revokes it. Blocks always apply.","صارم يطلب مراجعة كل إجراء. متوازن يطلب مراجعة التحذيرات. الجلسة الموثوقة تتيح اختيار تكرار حركة المؤشر نفسها مرة في النافذة والتسلسل نفسيهما خلال ٢٠ ثانية. الإيقاف يلغي الإذن. الحظر دائم."),13);
        var keys="ABCDEFGHJKMNOQSTUVWXYZ".Select(k=>k.ToString()).ToArray();
        var key=Choice(T("Emergency stop  ·  Ctrl + Alt +","إيقاف طارئ  ·  Ctrl + Alt +\u200E"),keys,Array.IndexOf(keys,p.Key));
        var textOnly=Toggle(T("Block image requests from connected assistants","حظر طلبات الصور من المساعدين المتصلين"),p.TextOnly);

        into=Group(T("Look and motion","المظهر والحركة"));
        var theme=Choice(T("Appearance","المظهر"),[T("System","النظام"),T("Light","فاتح"),T("Dark","داكن")],p.Theme);
        var glass=Toggle(T("Translucent glass","زجاج شفاف"),p.Glass);
        var reduce=Toggle(T("Reduce motion","تقليل الحركة"),p.Reduce);
        var cyan=Field("Codex  ·  #RRGGBB",p.Codex);
        var orange=Field("Claude  ·  #RRGGBB",p.Claude);

        into=Group(T("Windows startup","بدء ويندوز"));
        string command="\""+Environment.ProcessPath+"\" --tray";
        using var current=Registry.CurrentUser.OpenSubKey(startup);
        var original=current?.GetValue("Omvia");
        var start=Toggle(T("Start in the tray with Windows","تشغيل في شريط المهام عند بدء ويندوز"),Equals(original,command));
        start.IsEnabled=!Portable&&(original==null||Equals(original,command));

        into=body;
        Buttons((T("Save settings","حفظ الإعدادات"),()=>{
            void Wrong(TextBox field){
                feedback.Text=T("Use six hex digits, like #2ED4E3.","استخدم ست خانات مثل ‎#2ED4E3");field.Focus();
            }
            if(!ValidColor(cyan.Text)){Wrong(cyan);return;}
            if(!ValidColor(orange.Text)){Wrong(orange);return;}
            if(start.IsEnabled&&start.IsChecked!=Equals(original,command)){
                try{
                    using var run=Registry.CurrentUser.CreateSubKey(startup);
                    if(!Equals(run.GetValue("Omvia"),original))throw new IOException();
                    if(start.IsChecked==true)run.SetValue("Omvia",command);else run.DeleteValue("Omvia",false);
                }catch(Exception){feedback.Text=T("Startup setting unavailable. Nothing was saved.","إعداد التشغيل غير متاح. لم يُحفظ شيء.");return;}
            }
            Save(Prefs.Current with{TextOnly=textOnly.IsChecked==true,Profile=profile.SelectedIndex,Theme=theme.SelectedIndex,Glass=glass.IsChecked==true,Reduce=reduce.IsChecked==true,
                Key=keys[key.SelectedIndex],Codex=cyan.Text,Claude=orange.Text},T("Settings saved.","تم حفظ الإعدادات."));
        }),(T("Welcome tour","جولة ترحيبية"),()=>Render(0)));
    }
    void Timeline(){
        var days=new[]{0,1,7,30};
        into=Group(T("History on this device","السجل على هذا الجهاز"));
        var retention=Choice(T("Keep local activity","الاحتفاظ بالنشاط المحلي"),[T("Off","معطل"),T("One day","يوم واحد"),T("7 days","٧ أيام"),T("30 days","٣٠ يومًا")],Array.IndexOf(days,Prefs.Current.Days));
        Line(T("Up to 500 events. Turning this off clears history. Unknown applications appear as Other.","حتى ٥٠٠ حدث. التعطيل يمسح السجل. تظهر التطبيقات غير المعروفة باسم أخرى."),13);
        Buttons((T("Apply","تطبيق"),()=>Save(Prefs.Current with{Days=days[retention.SelectedIndex]},T("Settings saved.","تم حفظ الإعدادات."))),
            (T("Clear history","مسح السجل"),()=>{
                if(Confirm(this,T("Clear history","مسح السجل"),T("Delete all local activity?","حذف كل النشاط المحلي؟"),T("Delete","حذف"))){
                    try{Activity.Read(clear:true);Render(5);}catch(Exception){feedback.Text=T("Could not clear history.","تعذر المسح.");}
                }
            }),("Refresh",()=>Render(5)));
        into=body;
        try{
            var entries=Activity.Read();
            if(entries.Length==0){Line(T("No activity yet.","لا يوجد نشاط بعد."),15);return;}
            var list=new StackPanel();body.Children.Add(Surface(list));
            foreach(var e in entries){
                if(list.Children.Count>0)list.Children.Add(Rule());
                var row=new DockPanel();
                var mark=Brand.Agent(e.Agent,20);mark.Margin=new Thickness(0,0,14,0);row.Children.Add(mark);
                var time=Label($"{e.Utc.ToLocalTime():g}",13);time.Margin=new Thickness(14,0,0,0);
                DockPanel.SetDock(time,Dock.Right);row.Children.Add(time);
                var words=new StackPanel();
                words.Children.Add(Label($"{Translate(e.Action)}   ·   {Translate(e.App)}",14,true));
                words.Children.Add(Label($"{e.Agent}   ·   {Translate(e.Approval)}   ·   {Translate(e.Outcome)}",13));
                row.Children.Add(words);list.Children.Add(row);
            }
        }catch(Exception){Line(T("History unavailable.","السجل غير متاح."),15);}
    }
    void Maintenance(){
        into=Group(T("Offline update or repair","التحديث أو الإصلاح دون اتصال"));
        Line(T("Choose an Omvia installer. Compare its version and verify it with a SHA-256 obtained independently from a trusted source. Close Omvia and clients before installing. Keep your previous verified installer for rollback.","اختر مثبّت Omvia وقارن الإصدار وتحقق من بصمة SHA-256 من مصدر موثوق مستقل. أغلق البرنامج والعملاء قبل التثبيت واحتفظ بالمثبّت السابق للرجوع."));
        var digest=Field(T("Expected SHA-256","البصمة المتوقعة"),"");
        var result=Live("",14,true);result.Margin=new Thickness(0,10,0,0);
        digest.TextChanged+=(_,_)=>result.Text="";
        Buttons((T("Verify installer","تحقق من المثبّت"),async ()=>{
            var picker=new OpenFileDialog{Filter="Omvia|Omvia-Setup-*-x64.exe"};
            if(picker.ShowDialog(this)!=true)return;
            try{
                var expected=digest.Text.Trim();
                result.Text="";
                using var file=File.OpenRead(picker.FileName);
                var actual=Convert.ToHexString(await SHA256.HashDataAsync(file));
                var info=FileVersionInfo.GetVersionInfo(picker.FileName);
                if(expected!=digest.Text.Trim()||!actual.Equals(expected,StringComparison.OrdinalIgnoreCase)||info.ProductName!="Omvia")throw new IOException();
                var v=new Version(info.FileMajorPart,info.FileMinorPart,info.FileBuildPart);
                result.Text=Path.GetFileName(picker.FileName)+"  ·  "+v+"  ·  "+(v>new Version(2,0,2)?T("Update","تحديث"):v==new Version(2,0,2)?T("Repair","إصلاح"):T("Rollback","رجوع"))+"  ·  "+T("Hash matches","البصمة مطابقة");
            }catch(Exception){result.Text=T("Verification failed. Do not install.","فشل التحقق. لا تثبّت الملف.");}
        }),("Guide",()=>Open("Guide.html")));
        into.Children.Add(result);
    }
}
