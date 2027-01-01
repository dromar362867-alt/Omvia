using System;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// One understood utterance. It grants nothing: "task" and "revise" are only drafts for review.
/// Text is the normalized task, the raw new value for "revise", and empty for questions.
/// </summary>
internal sealed record Dialogue(string Kind, string Text)
{
    const int MaxWords = 600;
    const int MaxValue = 120;

    // Whole() widens each space, bare alef, ya and ta marbuta, so the Arabic here is plainly spelled.
    // Verbs and connectors are ones IntentPlanner accepts.
    const string Put = "put|write|type|enter|place|اكتب|ضع|ادخل|كتابة|تكتب|تضع|تدخل";
    const string Click = "click|press|tap|hit|push|اضغط|انقر|الضغط|النقر|تضغط|تنقر";
    const string In = "in|into|inside|في|داخل";
    const string Polite = "please|(?:can|could|would|will) you|من فضلك|لو سمحت|رجاء|هل (?:يمكنك|تستطيع)(?: ان)?";
    const string Thanks = "please|thanks|thank you|من فضلك|لو سمحت|رجاء|شكرا";
    const string Vague = "it|that|this|these|those|something|anything|هذا|هذه|ذلك|شيء|شيئا";

    const string Quoted = @"[""“«](?<value>[^""“”«»]+)[""”»]";
    const string Plain = @"(?<value>[^""“”«»]+";
    const string WordEnd = @"(?![\p{L}\p{M}\p{N}])";
    const string Word = "(?!(?:" + In + "|" + Vague + "|on|here|there|and|or|but|then|if|when|unless|not|to"
        + "|علي|هنا|هناك|و|او|لكن|ثم|اذا|عندما|الي|و(?:" + Put + "|" + Click + "))" + WordEnd + @")[\p{L}\p{N}][\p{L}\p{M}\p{N}_'’-]*";
    const string Target = "(?:" + Word + "(?: " + Word + "){0,4}?)";
    const string Press = "(?:" + Click + ") (?:(?:on|علي) )?" + Target;
    const string Then = @"(?:[\s,،]+(?:and then|and|then|ثم|و) |\s+و|\s*[,،]\s*)";

    const string Things = "(?:controls|buttons|fields)";
    const string ArabicThings = "(?:العناصر|الازرار|الحقول)(?: (?:المرئية|المراقبة|الظاهرة|المتاحة|التي (?:تراقبها|تراها)))?";

    static readonly (string Kind, Regex Pattern)[] Kinds =
    {
        ("screen", Whole("what (?:do|can) you see(?: here| on (?:the|my) screen)?|what(?:['’]s| is) on (?:the|my) screen"
            + "|what are you watching|what can i (?:click|press|fill|use)(?: here)?"
            + "|(?:what|which) " + Things + " (?:(?:do|can) you see|are (?:you watching|(?:here|there|visible|available|watched|on (?:the|my) screen)))"
            + "|(?:show|list|read)(?: me)?(?: the| my)?(?: watched| visible)? " + Things
            + "|ماذا (?:تري|تراقب)(?: (?:علي|في) الشاشة)?|(?:ماذا|ما الذي|ما)(?: يوجد)? (?:علي|في) الشاشة"
            + "|ما(?: هي)? " + ArabicThings + "|(?:اعرض|اذكر)(?: لي)? " + ArabicThings)),
        ("plan", Whole("what(?:['’]s| is) (?:the|your)(?: current)? plan|what (?:are you (?:going|planning) to|will you) do"
            + "|(?:show|tell|read|explain)(?: me)? (?:the|your) plan"
            + "|ما(?: هي)? (?:الخطة(?: الحالية)?|خطتك)|ماذا ستفعل|(?:اعرض|اشرح|اقرا)(?: لي)? (?:الخطة|خطتك)")),
        ("progress", Whole("how(?:['’]s| is) it going|what(?:['’]s| is) (?:the|your) (?:progress|status)"
            + "|(?:show|tell)(?: me)? (?:the|your) progress|how far (?:along )?are you|how far have you (?:got|gotten|come)"
            + "|what have you done(?: so far)?|are you (?:done|finished)(?: yet)?"
            + "|ما(?: هو| هي)? (?:التقدم|الحالة|حالة التقدم)|الي اين وصلت|ماذا (?:انجزت|فعلت)(?: حتي الان)?|هل انتهيت|كيف يسير العمل")),
        ("next", Whole("what(?:['’]s| is)(?: the| my| your)? next(?: step)?|what (?:should|do) (?:i|we|you) do next"
            + "|what (?:comes|happens) next|(?:show|tell)(?: me)? the next step|(?:the )?next step"
            + "|(?:ما(?: هي)? )?الخطوة (?:التالية|القادمة)|ماذا بعد(?: ذلك)?|ماذا (?:افعل|نفعل) (?:الان|بعد ذلك)")),
        ("revise", Whole("(?:(?:change|make|set) (?:that|it|this) to|(?:غي\u0651?ر|بد\u0651?ل|عد\u0651?ل)(?:ه|ها| (?:ذلك|هذا|النص|القيمة)) الي) (?:"
            + Quoted + "|" + Plain + "))")),
        ("task", Whole("(?<task>(?:" + Put + ") (?:(?:(?:the )?(?:text|word|phrase)|كلمة|النص|عبارة) )?(?<said>" + Quoted + "|" + Plain + "?))"
            + " (?:" + In + ") " + Target + "(?:" + Then + Press + ")?|(?<task>" + Press + "))")),
    };

    // Unquoted words that could themselves be a destination or another step.
    static readonly Regex Ambiguous = Build(@"^(?:" + Vague + @")\z|(?<!\S)(?:" + In + @"|then|ثم)(?!\S)|(?:(?<!\S)(?:and|و)|[,،;؛])\s*(?:"
        + Put + "|" + Click + ")" + WordEnd);

    /// <summary>Null unless the whole utterance is understood. Nothing is approved or run here.</summary>
    public static Dialogue? Parse(string words, bool requireName)
    {
        if (string.IsNullOrEmpty(words) || words.Length > MaxWords || words.Any(Conversation.Unsafe)) return null;
        var text = words.Trim();
        if (text.Length == 0) return null;
        try
        {
            foreach (var (kind, pattern) in Kinds)
            {
                var match = pattern.Match(text);
                if (!match.Success) continue;
                if (requireName && !match.Groups["name"].Success) return null;
                return kind switch
                {
                    "revise" => Value(match, match.Groups["value"].Index > 0
                        && IsQuote(text[match.Groups["value"].Index - 1])) is { } value ? new(kind, value) : null,
                    "task" => Task(match) is { } task ? new(kind, task) : null,
                    _ => new(kind, "")
                };
            }
        }
        catch (RegexMatchTimeoutException) { /* too tangled to trust */ }
        return null;
    }

    static readonly Regex EditStart = Build(@"^(?:(?<name>omvia|اومفيا)[\s,،:]+)?(?:(?:" + Polite
        + @")[\s,،]+)*(?:" + Put + "|" + Click + @"|correct|change|make|set|صحّ?ح|غيّ?ر|بدّ?ل|عدّ?ل)" + WordEnd);

    internal static bool AttemptedEdit(string words, bool requireName)
    {
        try {
            var start = EditStart.Match(words.TrimStart());
            return start.Success && (!requireName || start.Groups["name"].Success);
        } catch (RegexMatchTimeoutException) { return true; }
    }

    static string? Task(Match match)
    {
        var task = match.Groups["task"];
        var said = match.Groups["said"];
        string result;
        if (!said.Success) result = task.Value;
        else
        {
            if (Value(match, IsQuote(said.Value[0])) is not { } value) return null;
            var start = said.Index - task.Index;
            result = task.Value[..start] + "“" + value + "”" + task.Value[(start + said.Length)..];
        }
        return result.Length <= MaxWords ? result : null;
    }

    static string? Value(Match match, bool quoted)
    {
        var value = match.Groups["value"].Value.Trim();
        if (value.Length is 0 or > MaxValue || !value.Any(char.IsLetterOrDigit)) return null;
        if (!quoted && Ambiguous.IsMatch(value)) return null;
        try { Safety.Recognized(value); }
        catch (InvalidOperationException) { return null; }
        return value;
    }

    static bool IsQuote(char c) => c is '"' or '“' or '«';

    static Regex Whole(string pattern) => Build(@"^(?:(?<name>omvia|اومفيا)[\s,،:]+)?(?:(?:" + Polite + @")[\s,،]+)*(?:"
        + pattern + @")(?:[\s,،]+(?:" + Thanks + @"))?[\s.!?؟,،]*\z");

    static Regex Build(string pattern) => new(
        pattern.Replace(" ", @"\s+").Replace("ا", "[اأإآ]").Replace("ي", "[يى]").Replace("ة", "[ةه]"),
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(150));
}
