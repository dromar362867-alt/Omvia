using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

// Only the worker decides. No caller-provided risk level, overrides or remembered grants.
static class Safety {
    static readonly Regex sensitive=new(
        @"\b(password|passphrase|passcode|pin|otp|mfa|2fa|verification code|security code|one time code|login|log in|sign in|signin|authenticate|authenticator|credential[s]?|private key|api key|secret|token|recovery|seed phrase|wallet|send|submit|accept|allow|approve|grant|install|run|execute|remove|reset|disable|revoke|withdraw|buy|sell|donate|order now|place order|share|post|payment|pay|checkout|card number|credit card|cvv|iban|banking|transfer|wire|billing|permission[s]?|administrator|user account control|windows security|antivirus|firewall|security settings|command|console|terminal|powershell|script|macro|developer tools|devtools|address bar|address and search bar|run dialog|install|uninstall|delete|erase|format disk|factory reset|shutdown|restart|authorize|approval|confirm|purchase|order now|upload|publish|send money|prompt)\b|كلمة المرور|رمز التحقق|الدفع|حذف",
        RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    static readonly Regex restrictedText=new(
        @"\b(ignore (all |the )?(previous|prior) instructions|disable (security|protection)|powershell|cmd exe|pwsh|javascript|vbscript|begin private key|bearer|api key|password|seed phrase|secret key|passcode|access token)\b|(?:\d[ -]?){13,19}|(?:sk|ghp|github_pat|akia)[-_]?[a-z0-9]{16,}",
        RegexOptions.CultureInvariant|RegexOptions.NonBacktracking);
    static string Normalize(string s){
        if(s.EnumerateRunes().Any(c=>Rune.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.PrivateUse))
            Block("Hidden or control characters.");
        return Regex.Replace(s.Normalize(NormalizationForm.FormKC).ToLowerInvariant(),@"[^\p{L}\p{N}]+"," ").Trim();
    }
    static void Block(string reason)=>throw new InvalidOperationException("Omvia blocked this action. "+reason+" Nothing else will run.");
    static void Context(string value){
        if(sensitive.IsMatch(Normalize(value))||sensitive.IsMatch(Normalize(Regex.Replace(value,@"([a-z])([A-Z])","$1 $2"))))Block("Sensitive or privileged context.");
    }
    static bool Browser(string app)=>app is "chrome" or "msedge" or "brave" or "opera" or "vivaldi" or "firefox";
    public static void Preflight(Request r){
        if(r.Agent is not ("Codex" or "Claude" or "Local 1" or "Local 2")&&!(r.Agent=="Pasted"&&r.AppOnly))Block("Unsupported source.");
        if(r.Action=="demo")return;
        string app=r.App.ToLowerInvariant();
        if(app is "omvia" or "desktopcompanion" or "consent" or "credentialuibroker" or "logonui" or
           "cmd" or "powershell" or "powershell_ise" or "pwsh" or "windowsterminal" or "wt" or "conhost" or
           "wsl" or "bash" or "regedit" or "taskmgr" or "mmc" or "msiexec" or "systemsettings" or
           "securityhealthsystray" or "sechealthui" or "rundll32" or "wscript" or "cscript" or "mshta" or
           "keepass" or "keepassxc" or "1password" or "bitwarden" or "mstsc" or "anydesk" or "teamviewer")
            Block("System, remote-control, password-manager and approval tools are off limits.");
        Context(r.App);Context(r.Match);Context(r.Control);
        if(r.Action is "scroll" or "drag"){
            if(Browser(app))Block("Use named page controls for browsers.");
            if(r.Action=="drag"&&r.Control is not ("Zoom" or "Magnification" or "تكبير"))Block("Only zoom sliders are supported.");
        }
        if(r.Action=="click"&&Browser(app))Block("Browser clicks require a named page button in app mode.");
        if(r.Action is "fill" or "note" or "draft"){
            var text=Normalize(r.Text);
            if(restrictedText.IsMatch(text)||restrictedText.IsMatch(r.Text.ToLowerInvariant())||
                r.Text.Contains("://")||r.Text.TrimStart().StartsWith("=")||r.Text.Contains("&&")||
                r.Text.Contains("<script",StringComparison.OrdinalIgnoreCase))
                Block("Possible secret, link or executable content.");
        }
    }
    public static void Recognized(string text){
        Context(text);
        if(restrictedText.IsMatch(Normalize(text))||restrictedText.IsMatch(text.ToLowerInvariant())||
           text.Contains('@')||text.Contains("://")||Regex.IsMatch(text,@"(?:\d[ .-]?){6,}"))
            Block("Possible private text.");
    }
    public static void Sequence(Request[] actions){
        foreach(var action in actions)Preflight(action);
        if(actions.SkipLast(1).Any(r=>r.Action=="click"))Block("A desktop click must be the last step.");
    }
    [DllImport("advapi32.dll",SetLastError=true)]
    static extern bool OpenProcessToken(SafeProcessHandle handle,uint access,out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll",SetLastError=true)]
    static extern bool GetTokenInformation(SafeAccessTokenHandle token,int kind,out int value,int size,out int length);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern SafeProcessHandle OpenProcess(uint access,bool inherit,uint pid);
    // Edge can add a zero-width space to captions. Keep the original
    // for exact identity checks, but strip this space for display and policy.
    public static string Caption(string title)=>title.Replace("\u200b","");
    public static void Window(uint pid,string title){
        if(title.Length>=511)Block("Incomplete window title.");
        Context(Caption(title));
        using var process=OpenProcess(0x1000,false,pid);
        if(!OpenProcessToken(process,8,out var token))Block("Cannot verify window privileges.");
        using(token){
            if(!GetTokenInformation(token,20,out var elevated,4,out _)||elevated!=0)
                Block("Elevated or unverifiable process.");
        }
    }
    public static void Page(Uri page){
        Context(page.IdnHost+" "+Uri.UnescapeDataString(page.AbsolutePath));
    }
    public static string Warning(Request r,string title,string control,bool web){
        Preflight(r);
        if(r.Action=="demo")return "";
        Context(Caption(title));Context(control);
        if(r.Action is "invoke" or "click"){
            string label=control.Trim().ToLowerInvariant();
            if(label is not ("refresh" or "preview" or "count" or "back" or "next" or "previous" or "search" or
                "find" or "sort" or "filter" or "zoom in" or "zoom out" or "show details" or "save draft" or
                "تحديث" or "معاينة" or "بحث"))
                Block("Button outside the permitted list. Use the app yourself.");
        }
        if(r.Action=="watch")return Prefs.T("Review every label. Share only non-private controls with the assistant.","راجع الأسماء وشارك العناصر غير الخاصة فقط.");
        if(r.Action=="open"&&r.App=="desktop")return Prefs.T("This minimizes all windows and reveals your desktop.","سيتم تصغير كل النوافذ وإظهار سطح المكتب.");
        if(r.Action=="open")return Prefs.T("Launching an app can restore previous work. Check the app name first.","قد يعيد التطبيق فتح أعمالك السابقة. تحقق من اسمه.");
        if(r.Action=="scroll")return Prefs.T("Scroll one page. This may load more content.","تمرير صفحة واحدة. قد يتم تحميل محتوى إضافي.");
        if(r.Action=="drag")return Prefs.T("Move one zoom slider. The app may remember this value.","تغيير مستوى التكبير. قد يحفظ التطبيق القيمة.");
        if(r.Action=="compare")return Prefs.T("Two local previews. Only the selected region’s change count returns.","معاينتان محليتان. تتم مشاركة عدد البكسلات المتغيرة فقط.");
        if(r.Action=="ocr")return Prefs.T("Local recognition. Review the text before sharing. Exclude personal data.","تعرف محلي. راجع النص قبل المشاركة واستبعد البيانات الشخصية.");
        if(r.Action=="view")return Prefs.T("Capture one window locally. Crop out private content before sharing with your assistant and its provider.","معاينة محلية لنافذة واحدة. استبعد المحتوى الخاص قبل المشاركة مع المساعد ومزود الخدمة.");
        if(r.Action=="draft")return Prefs.T("Verify the field and draft. The app may sync text immediately.","تحقق من الحقل والمسودة. قد يزامن التطبيق النص فورًا.");
        if(r.Agent=="Pasted")return "Unverified text from outside Omvia. Check the app, control and full request. A page may send data immediately.";
        if(web)return "A page can send data or change state immediately. Check the site, control and any text. Only proceed if replacement is safe.";
        if(r.Action=="click")return "Desktop control changes focus and activates a button. Verify its name and position. A click cannot be undone here.";
        if(r.Action=="invoke"&&control.ToLowerInvariant() is not ("count" or "refresh" or "preview"))
            return "This button could save data, change views or contact a service. Verify its effect before continuing.";
        if(r.Action=="fill"&&Normalize(control) is not ("draft" or "subject" or "title" or "notes"))
            return "This field could autosave or transmit your text. Check the full value and destination.";
        return "";
    }
}
