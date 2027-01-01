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
    ComboBox Choice(string label,string[] values,int selected){
        Line(label,14,true);
        var combo=new ComboBox{ItemsSource=values,SelectedIndex=selected,Padding=new Thickness(8),FontSize=14};
        AutomationProperties.SetName(combo,label);body.Children.Add(combo);return combo;
    }
    TextBox Field(string label,string value){
        Line(label,14,true);
        var field=new TextBox{Text=value,Padding=new Thickness(7),FlowDirection=FlowDirection.LeftToRight};
        AutomationProperties.SetName(field,label);body.Children.Add(field);return field;
    }
    CheckBox Toggle(string label,bool value){
        var box=new CheckBox{Content=label,IsChecked=value,Foreground=ink,Margin=new Thickness(0,9,0,2),FontSize=14};
        body.Children.Add(box);return box;
    }
    void Options(){
        var p=Prefs.Current;
        var profile=Choice(T("Approval profile","نمط الموافقة"),[T("Strict","صارم"),T("Balanced","متوازن"),T("Trusted Session","جلسة موثوقة")],p.Profile);
        Line(T("Strict adds Review to every request. Balanced reviews warnings. Trusted Session also lets you opt in to one identical pointer move in the same window and sequence within 20 seconds. Stop revokes it. Blocks always apply.","صارم يطلب مراجعة كل إجراء. متوازن يطلب مراجعة التحذيرات. الجلسة الموثوقة تتيح اختيار تكرار حركة المؤشر نفسها مرة في النافذة والتسلسل نفسيهما خلال ٢٠ ثانية. الإيقاف يلغي الإذن. الحظر دائم."));
        var keys="ABCDEFGHJKMNOQSTUVWXYZ".Select(k=>k.ToString()).ToArray();
        var key=Choice(T("Emergency stop  ·  Ctrl + Alt +","إيقاف طارئ  ·  Ctrl + Alt +"),keys,Array.IndexOf(keys,p.Key));
        var theme=Choice(T("Appearance","المظهر"),[T("System","النظام"),T("Light","فاتح"),T("Dark","داكن")],p.Theme);
        var glass=Toggle(T("Translucent glass","زجاج شفاف"),p.Glass);
        var textOnly=Toggle(T("Block image requests from connected assistants","حظر طلبات الصور من المساعدين المتصلين"),p.TextOnly);
        var reduce=Toggle(T("Reduce motion","تقليل الحركة"),p.Reduce);
        var cyan=Field("Codex  ·  #RRGGBB",p.Codex);
        var orange=Field("Claude  ·  #RRGGBB",p.Claude);
        string command="\""+Environment.ProcessPath+"\" --tray";
        using var current=Registry.CurrentUser.OpenSubKey(startup);
        var original=current?.GetValue("Omvia");
        var start=Toggle(T("Start in the tray with Windows","تشغيل في شريط المهام عند بدء ويندوز"),Equals(original,command));
        start.IsEnabled=!Portable&&(original==null||Equals(original,command));
        Buttons((T("Save settings","حفظ الإعدادات"),()=>{
            if(!ValidColor(cyan.Text)||!ValidColor(orange.Text)){MessageBox.Show(this,T("Use six hex digits, like #2ED4E3.","استخدم ست خانات مثل ‎#2ED4E3"));return;}
            if(start.IsEnabled&&start.IsChecked!=Equals(original,command)){
                try{
                    using var run=Registry.CurrentUser.CreateSubKey(startup);
                    if(!Equals(run.GetValue("Omvia"),original))throw new IOException();
                    if(start.IsChecked==true)run.SetValue("Omvia",command);else run.DeleteValue("Omvia",false);
                }catch(Exception){MessageBox.Show(this,T("Startup setting unavailable.","إعداد التشغيل غير متاح."));return;}
            }
            Save(Prefs.Current with{TextOnly=textOnly.IsChecked==true,Profile=profile.SelectedIndex,Theme=theme.SelectedIndex,Glass=glass.IsChecked==true,Reduce=reduce.IsChecked==true,
                Key=keys[key.SelectedIndex],Codex=cyan.Text,Claude=orange.Text});
        }),(T("Welcome tour","جولة ترحيبية"),()=>Render(0)),(StopAll,()=>Signal("stop")));
    }
    void Timeline(){
        var days=new[]{0,1,7,30};
        var retention=Choice(T("Keep local activity","الاحتفاظ بالنشاط المحلي"),[T("Off","معطل"),T("One day","يوم واحد"),T("7 days","٧ أيام"),T("30 days","٣٠ يومًا")],Array.IndexOf(days,Prefs.Current.Days));
        Line(T("Up to 500 events. Turning this off clears history. Unknown applications appear as Other.","حتى ٥٠٠ حدث. التعطيل يمسح السجل. تظهر التطبيقات غير المعروفة باسم أخرى."));
        Buttons((T("Apply","تطبيق"),()=>{Save(Prefs.Current with{Days=days[retention.SelectedIndex]});Render(5);}),
            (T("Clear history","مسح السجل"),()=>{
                if(MessageBox.Show(this,T("Delete all local activity?","حذف كل النشاط المحلي؟"),"Omvia",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
                    try{Activity.Read(clear:true);Render(5);}catch(Exception){Line(T("Could not clear history.","تعذر المسح."));}
                }
            }),("Refresh",()=>Render(5)));
        try{
            var entries=Activity.Read();
            if(entries.Length==0)Line(T("No activity yet.","لا يوجد نشاط بعد."));
            foreach(var e in entries)Line($"{e.Utc.ToLocalTime():g}   ·   {e.Agent}   ·   {Translate(e.App)}   ·   {Translate(e.Action)}   ·   {Translate(e.Approval)}   ·   {Translate(e.Outcome)}",13);
        }catch(Exception){Line(T("History unavailable.","السجل غير متاح."));}
    }
    void Maintenance(){
        Line(T("Offline update or repair","التحديث أو الإصلاح دون اتصال"),21,true);
        Line(T("Choose an Omvia installer. Compare its version and verify it with a SHA-256 obtained independently from a trusted source. Close Omvia and clients before installing. Keep your previous verified installer for rollback.","اختر مثبّت Omvia وقارن الإصدار وتحقق من بصمة SHA-256 من مصدر موثوق مستقل. أغلق البرنامج والعملاء قبل التثبيت واحتفظ بالمثبّت السابق للرجوع."));
        var digest=Field(T("Expected SHA-256","البصمة المتوقعة"),"");
        var result=Label("",14,true);body.Children.Add(result);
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
    }
}
