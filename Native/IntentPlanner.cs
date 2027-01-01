using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

// Offline suggestions from the reviewed labels only. Every word must be understood;
// anything left over, including a negation or condition, refuses the whole request.
internal static class IntentPlanner {
    // Arabic in these patterns is spelled as Fold leaves it: no hamza on letters, ة as ه, ى as ي.
    // "Add", "insert" and "append" are absent on purpose: a fill requires an empty field.
    const string Put="put|write|type|enter|place|اكتب|ضع|ادخل|كتابه|تكتب|تضع|تدخل";
    const string Set="set|make|change|update|fill(?: in| out)?|اجعل|املا|اضبط|تجعل|تملا|تضبط";
    const string Click="click|press|tap|hit|push|اضغط|انقر|الضغط|النقر|تضغط|تنقر";
    const string Verb=Put+"|"+Set+"|"+Click;
    const string In="in|into|inside|on|to|under|as|for|في|داخل|ضمن|الي";
    const string And=",|and|then|also|next|finally|after that|afterwards|و|ثم|بعد ذلك|بعدها|ايضا|اخيرا";
    const string Polite="please|kindly|(?:can|could|would|will) you|i want(?: you)? to|i (?:would|d) like(?: you)? to|"+
        "من فضلك|لو سمحت|رجاء|ارجوك|ارجو ان|اريدك? ان|هل (?:يمكنك|تستطيع)(?: ان)?";
    const string Thanks="please|thanks|thank you|من فضلك|لو سمحت|رجاء|شكرا|شكرا لك";
    const string Target=@"(?<target>#\d+|[^#]+?)";
    const string Value=@"#(?<value>\d+)";

    static readonly TimeSpan limit=TimeSpan.FromMilliseconds(150);
    static readonly Regex quoted=new(@"""[^""]*""|“[^“”]*”|«[^«»]*»");
    static readonly Regex joined=new($@"(?<!\S)و(?=(?:{Verb}|{Polite}|{And})(?!\S))|(?<=#\d+ )و(?=\p{{L}})",RegexOptions.CultureInvariant,limit);
    static readonly Regex breaks=new(
        $@"(?<=#\d+)(?: (?:{And}))+ |(?: (?:{And}))+ (?=(?:(?:{Polite})(?: ,)? )*(?:(?:{Verb}) |#))",RegexOptions.CultureInvariant,limit);
    static readonly Regex courtesy=new($@"^(?:(?:{Polite})(?: |\z))+|(?:(?: ,)*(?:^| )(?:{Thanks}))+\z",RegexOptions.CultureInvariant,limit);
    static readonly Regex step=new(
        $@"^(?:(?<verb>{Put}) (?:(?:(?:the )?(?:text|word|phrase)|كلمه|النص|عباره) )?{Value} (?:{In}) {Target}"+
        $@"|(?<verb>{Put}) (?:{In}) {Target} {Value}"+
        $@"|(?<verb>{Set}) {Target}(?: (?:to|as|with|الي|ب|ك|ل))? {Value}"+
        $@"|(?:{Click})(?: (?:on|علي))? {Target})\z",RegexOptions.CultureInvariant,limit);

    static readonly string[][] concepts=new[]{
        new[]{"title","subject","heading","headline","topic","task title","task name","اسم المهمة","عنوان المهمة","عنوان","موضوع"},
        new[]{"notes","note","draft","description","details","body","ملاحظات","ملاحظة","مسودة","وصف","تفاصيل"},
        new[]{"search","find","query","lookup","search query","search term","عبارة البحث","بحث","ابحث"},
        new[]{"comment","comments","remarks","تعليق","تعليقات"},
        new[]{"message","رسالة"},
        new[]{"preview","معاينة"},
        new[]{"count","عد","عدد"},
        new[]{"refresh","reload","تحديث"}
    }.Select(group=>group.Select(Core).ToArray()).ToArray();

    public static string Suggest(TaskCard card,string task){
        try{return Parse(card,task);}
        catch(RegexMatchTimeoutException){throw Unclear();}
    }
    static string Parse(TaskCard card,string task){
        if(string.IsNullOrWhiteSpace(task)||task.Length>600)
            throw Fail("Describe the task in 1 to 600 characters.","اكتب المهمة في 1 إلى 600 حرف.");
        if(Regex.IsMatch(task,@"[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]"))throw Unclear();
        var values=new List<string>();
        string masked=quoted.Replace(task,match=>{
            values.Add(match.Value[1..^1]);
            return $" #{values.Count-1} ";
        });
        if(masked.IndexOfAny(['"', '“','”','«','»'])>=0)throw Unclear();
        string text=Fold(masked).Trim(' ',',');
        // An extra # would let typed text pose as a quoted value.
        if(!Regex.IsMatch(text,@"^[\p{L}\p{N} ,#]+\z")||text.Count(c=>c=='#')!=values.Count)throw Unclear();
        text=joined.Replace(Regex.Replace(text,"^(?:first|اولا)(?: ,)? ",""),"و ");

        var used=new HashSet<int>();
        var lines=new List<string>{"OMVIA "+card.Id};
        var texts=new List<string>();
        string verb="";
        bool button=false;
        foreach(var clause in breaks.Split(text)){
            string part=courtesy.Replace(clause,"");
            if(part=="")throw Unclear();
            var match=step.Match(part);
            // "Put A in title and B in notes" carries its verb forward.
            if(!match.Success&&verb!="")match=step.Match(verb+" "+part);
            if(!match.Success)throw Unclear();
            if(button)throw Fail("Put the button last, after all the fields.","اجعل الضغط على الزر آخر خطوة بعد تعبئة الحقول.");
            verb=match.Groups["verb"].Value;
            button=verb=="";
            string target=match.Groups["target"].Value;
            if(target[0]=='#')target=values[int.Parse(target[1..])];
            int id=Resolve(card,target,!button);
            if(!used.Add(id))throw Fail("Use each field or button only once.","استخدم كل حقل أو زر مرة واحدة فقط.");
            if(used.Count>4)throw Fail("Use up to four steps at a time.","استخدم أربع خطوات كحد أقصى في كل مرة.");
            string value=button?"":values[int.Parse(match.Groups["value"].Value)];
            if(!button){
                try{Safety.Recognized(value);}
                catch(InvalidOperationException){
                    throw Fail("Use a non-private sample without instructions or sensitive details.",
                        "استخدم مثالًا غير خاص دون تعليمات أو بيانات حساسة.");
                }
            }
            texts.Add(value);
            lines.Add(button?$"{id}":$"{id} {value}");
        }
        if(used.Count==0)throw Unclear();

        string reply=string.Join("\n",lines);
        try{
            // Comparing texts catches any value that decoding would trim or alter.
            if(card.DecodeReply(reply).Sequence is not {} steps||!steps.Select(s=>s.Text).SequenceEqual(texts))
                throw new FormatException();
        }catch(Exception error) when(error is FormatException or InvalidOperationException or JsonException){
            throw Fail("This plan did not pass the safety check. Use one plain line of up to 120 characters per field, without links, secrets or outer spaces, and only permitted controls.",
                "لم تجتز الخطة فحص الأمان. استخدم سطرًا عاديًا واحدًا حتى 120 حرفًا لكل حقل، دون روابط أو أسرار أو مسافات في الطرفين، ومع العناصر المسموحة فقط.");
        }
        return reply;
    }

    static int Resolve(TaskCard card,string target,bool field){
        string prefix=field?"Field · ":"Button · ";
        var choices=card.Labels
            .Select((label,i)=>(Name:label.StartsWith(prefix,StringComparison.Ordinal)?label[prefix.Length..]:"",Id:i+1))
            .Where(choice=>field||Concept(choice.Name) is "preview" or "count" or "refresh").ToArray();
        // Exact name, then the name without filler words, then its meaning.
        foreach(var form in new Func<string,string>[]{Key,Core,Concept}){
            string wanted=form(target);
            if(wanted=="")continue;
            var hits=choices.Where(choice=>form(choice.Name)==wanted).ToArray();
            if(hits.Length==1)return hits[0].Id;
            if(hits.Length>1)throw Fail("More than one control matches. Use the exact name shown on the card.",
                "يوجد أكثر من عنصر مطابق. استخدم الاسم الظاهر في البطاقة كما هو.");
        }
        throw field
            ?Fail("No field on this card matches. Use a field name shown on the card.","لا يوجد حقل مطابق في هذه البطاقة. استخدم اسم حقل ظاهرًا فيها.")
            :Fail("No matching button. Only Preview, Count or Refresh shown on the card can be used.","لا يوجد زر مطابق. يمكن استخدام المعاينة أو العد أو التحديث فقط إذا ظهر الزر في البطاقة.");
    }

    static string Fold(string s){
        // Normalize throws on broken Unicode, so replace it with a character the parser refuses.
        s=Regex.Replace(s,@"[\p{Cs}\p{Cn}]","\uFFFD").Normalize(NormalizationForm.FormKD).ToLowerInvariant();
        s=Regex.Replace(s,@"[\p{M}\u0640]","").Replace('ة','ه').Replace('ى','ي');
        s=Regex.Replace(s,@"[,.;!?،؛؟\r\n]+"," , ");
        return Regex.Replace(s,@"[\s:_\-/()'’*]+"," ").Trim();
    }
    static string Key(string s)=>Regex.Replace(Fold(s),@"[^\p{L}\p{N}]+"," ").Trim();
    static string Core(string s)=>Regex.Replace(Regex.Replace(Key(s),
        @"^(?:(?:the|a|an|my|this|حقل|خانه|مربع|زر) )+|(?: (?:text field|text box|field|box|input|button))+\z",""),
        @"(?<!\S)ال(?=\S{2})","");
    static string Concept(string s){
        string core=Core(s);
        return concepts.FirstOrDefault(group=>group.Contains(core))?[0]??"";
    }
    static InvalidOperationException Unclear()=>Fail(
        "I could not understand every part. Try: put \"Spring\" in the title, then click Preview. Quote the text, and say only what to do.",
        "لم أفهم كل أجزاء الطلب. جرّب: اكتب \"ربيع\" في العنوان ثم اضغط معاينة. ضع النص بين علامتي تنصيص واذكر المطلوب فقط.");
    static InvalidOperationException Fail(string english,string arabic)=>new(Prefs.T(english,arabic));
}
