sealed partial class SetupWindow {
    static string Translate(string s)=>!Prefs.Current.Arabic?s:s switch{
        "Refresh"=>"تحديث","Connect your assistants"=>"ربط المساعدين","Connect"=>"ربط","Disconnect"=>"قطع الاتصال","Switch"=>"تبديل",
        "Checking"=>"فحص","Checking…"=>"جارٍ الفحص…","Checking local connections…"=>"جارٍ فحص الاتصالات المحلية…",
        "Connect once for native Windows actions. Fully quit Claude Desktop before changing its settings. Each action still needs approval."=>"اربط المساعد مرة واحدة. أغلق Claude Desktop تمامًا قبل تعديل إعداداته. راجع كل طلب قبل السماح.",
        "Codex · ChatGPT Free or paid"=>"Codex · حساب مجاني أو مدفوع","Ready to connect"=>"جاهز للربط",
        "Connected to this installation"=>"متصل بهذه النسخة","Previous or development connection"=>"اتصال سابق أو نسخة تطوير",
        "Open Claude Desktop once or see guide"=>"افتح Claude Desktop مرة أو راجع الدليل","Install the client CLI and refresh"=>"ثبّت أداة العميل ثم حدّث القائمة",
        "A different configuration uses this name"=>"إعداد آخر يستخدم هذا الاسم","Registered but client CLI not found"=>"مسجل لكن أداة العميل غير موجودة",
        "Unable to read client settings"=>"تعذرت قراءة إعدادات العميل","Chrome / Edge folder"=>"مجلد Chrome / Edge",
        "Export Claude extension"=>"تصدير إضافة Claude","Copy prompt"=>"نسخ التعليمات","Review action"=>"مراجعة الإجراء",
        "Check installation"=>"فحص التثبيت","Try demo"=>"جرّب العرض","Safety rules"=>"قواعد الأمان","Guide"=>"الدليل",
        "Credits"=>"المساهمون","Open logs"=>"التشخيص","Working…"=>"جارٍ التنفيذ…",
        "Reopen the client after connecting. You can close this window while your assistants work."=>"أعد فتح العميل بعد ربطه. يمكنك إغلاق هذه النافذة أثناء العمل.",
        "Passed. Both local bridges, all five tools and window checks responded. No desktop input was sent."=>"نجح فحص الاتصال والأدوات الخمس والنوافذ دون إرسال أي إدخال.",
        "Could not complete the check or change. Refresh to check status, then see the guide for troubleshooting."=>"تعذر الفحص أو التغيير. حدّث الحالة ثم راجع الدليل.",
        "Other"=>"أخرى","demo"=>"تجربة","note"=>"كتابة","move"=>"تحريك","click"=>"نقر","invoke"=>"زر","fill"=>"تعبئة",
        "None"=>"دون إذن","Allowed"=>"مسموح","Repeat"=>"تكرار","Reviewed"=>"تمت المراجعة","Denied"=>"مرفوض","Completed"=>"اكتمل",
        "Stopped"=>"توقف","Failed"=>"فشل","Blocked"=>"محظور","Unavailable"=>"غير متاح",
        _ when s.StartsWith("Save the prompt")=>"احفظ التعليمات في المحادثة، ثم حدّد رد JSON واختر المراجعة في Omvia أو الصقه هنا. تحقق من الهدف ولا تلصق أسرارًا.",
        _ when s.StartsWith("Settings updated")=>"تم التحديث. أعد تشغيل العميل لتطبيق التغيير.",
        _=>s};
}
