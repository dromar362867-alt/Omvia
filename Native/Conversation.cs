using System;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;
using System.Windows.Threading;

/// <summary>Session-only local voice control: it can only stop work, offer a replacement draft or pass on a parsed turn.</summary>
sealed class Conversation : IDisposable
{
    const int MaxDraft = 600;
    const int EchoTailMs = 1000;
    // A misheard stop is harmless, a misheard correction is not.
    const float StopConfidence = 0.3f;
    const float DraftConfidence = 0.6f;

    const string NameWords = "omvia|[أا]ومفيا";
    const string StopWords = "stop|interrupt|توقف|[أا]وقف|قاطع";
    const string CorrectWords = "correct|صح\u0651?ح";
    const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    static readonly Regex Command = new(
        "^(?:(?<name>" + NameWords + @")[\s,،:]+)?(?:(?<stop>" + StopWords + @")[\s.!?؟,،]*|(?:"
        + CorrectWords + @")[\s,،:]+(?<draft>.+))$", Options);
    static readonly Regex MentionsStop = new(@"\b(?:" + StopWords + @")\b", Options);

    readonly Dispatcher _dispatcher;
    readonly Action<string?> _interrupt;
    readonly Action<string> _notice;
    readonly Action<Dialogue>? _turn;
    SpeechRecognitionEngine? _engine;
    SpeechSynthesizer? _voice;
    int _generation;
    long _quietAt;
    bool _spokeStop, _voiceWarned, _disposed;

    public Conversation(Dispatcher dispatcher, Action<string?> interrupt, Action<string> notice, Action<Dialogue>? turn = null)
    {
        _turn = turn;
        _dispatcher = dispatcher;
        _interrupt = interrupt;
        _notice = notice;
    }

    public Action<int>? Level { get; set; }
    public bool Listening => _engine is not null;

    public bool Start(bool requireName)
    {
        _dispatcher.VerifyAccess();
        if (_disposed) return false;
        Stop();

        SpeechRecognitionEngine? engine = null;
        try
        {
            var recognizer = SpeechRecognitionEngine.InstalledRecognizers()
                .FirstOrDefault(r => Matches(r.Culture));
            if (recognizer is null)
            {
                _notice(Prefs.T("No English speech recognizer is installed in Windows.",
                    "لا يوجد محرك عربي للتعرف على الكلام مثبت في Windows."));
                return false;
            }

            var generation = _generation;
            engine = new SpeechRecognitionEngine(recognizer);
            engine.LoadGrammar(new DictationGrammar());
            engine.SetInputToDefaultAudioDevice();
            engine.AudioLevelUpdated += (_, e) => _dispatcher.InvokeAsync(() => {
                if (generation == _generation && Listening) Level?.Invoke(e.AudioLevel);
            });
            engine.SpeechRecognized += (_, e) =>
            {
                var words = e.Result.Text;
                var confidence = e.Result.Confidence;
                _dispatcher.InvokeAsync(() => Hear(generation, words, confidence, requireName), DispatcherPriority.Send);
            };
            // Continuous recognition only completes after a cancel (stale by then) or a failure.
            engine.RecognizeCompleted += (_, _) => _dispatcher.InvokeAsync(() =>
            {
                if (generation != _generation) return;
                Stop();
                _notice(Prefs.T("Listening stopped unexpectedly. Check the microphone.",
                    "توقف الاستماع بشكل غير متوقع. تحقق من الميكروفون."));
            });
            engine.RecognizeAsync(RecognizeMode.Multiple);
            _engine = engine;
            return true;
        }
        catch (Exception)
        {
            _generation++;
            Close(engine);
            _notice(Prefs.T("Could not start listening. Check the microphone and its Windows permission.",
                "تعذر بدء الاستماع. تحقق من الميكروفون وإذنه في Windows."));
            return false;
        }
    }

    public void Stop()
    {
        _dispatcher.VerifyAccess();
        _generation++;
        var engine = _engine;
        _engine = null;
        Close(engine);
        Hush();
    }

    /// <summary>Speaks a fixed, caller-supplied status. Never pass model, screen or user text.</summary>
    public void Say(string fixedStatus)
    {
        _dispatcher.VerifyAccess();
        if (_disposed || string.IsNullOrWhiteSpace(fixedStatus)) return;
        Hush();

        SpeechSynthesizer? voice = null;
        try
        {
            voice = new SpeechSynthesizer();
            var match = voice.GetInstalledVoices().FirstOrDefault(v => v.Enabled && Matches(v.VoiceInfo.Culture));
            if (match is null)
            {
                Close(voice);
                WarnVoice();
                return;
            }

            voice.SelectVoice(match.VoiceInfo.Name);
            voice.SetOutputToDefaultAudioDevice();
            var current = voice;
            voice.SpeakCompleted += (_, e) =>
            {
                var failed = e.Error is not null;
                _dispatcher.InvokeAsync(() =>
                {
                    if (!ReferenceEquals(_voice, current)) return;
                    Hush();
                    if (failed) WarnVoice();
                });
            };
            _spokeStop = MentionsStop.IsMatch(fixedStatus);
            _voice = voice;
            voice.SpeakAsync(fixedStatus);
        }
        catch (Exception)
        {
            _voice = null;
            Close(voice);
            WarnVoice();
        }
    }

    /// <summary>True for a whole command; a null correction means stop. Stop never needs the name.</summary>
    public static bool Parse(string words, bool requireName, out string? correction)
    {
        correction = null;
        var text = words?.Trim() ?? "";
        if (text.Length is 0 or > MaxDraft + 100 || text.Any(Unsafe)) return false;

        var match = Command.Match(text);
        if (!match.Success) return false;
        if (match.Groups["stop"].Success) return true;
        if (requireName && !match.Groups["name"].Success) return false;

        var draft = match.Groups["draft"].Value.Trim();
        if (draft.Length is 0 or > MaxDraft || !draft.Any(char.IsLetterOrDigit)) return false;
        correction = draft;
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Stop();
        _disposed = true;
    }

    void Hear(int generation, string words, float confidence, bool requireName)
    {
        if (generation != _generation) return;
        var echo = _voice is not null || Environment.TickCount64 < _quietAt;
        if (!Parse(words, requireName, out var correction))
        {
            // Never let an uncertain revision leave an older plan ready for consent.
            if (_turn is null) return;
            var turn = Dialogue.Parse(words, requireName);
            if (turn is null && !Dialogue.AttemptedEdit(words, requireName)) return;
            if (turn != null && !echo && float.IsFinite(confidence) && confidence >= DraftConfidence) _turn(turn);
            else {
                Stop();
                _interrupt(null);
                _notice(Prefs.T("Unclear. Stopped. Watch again.", "غير واضح. تم الإيقاف. راقب مجددًا."));
            }
            return;
        }

        // While our own voice is audible, accept only a stop that it cannot have spoken itself.
        var stop = correction is null;
        if (echo && stop && _spokeStop) return;

        if ((echo && !stop) || !float.IsFinite(confidence) || confidence < (stop ? StopConfidence : DraftConfidence))
        {
            Stop();
            _interrupt(null);
            _notice(Prefs.T("Unclear command. Stopped without changing the draft.", "أمر غير واضح. تم الإيقاف دون تغيير المسودة."));
            return;
        }

        Stop();
        _interrupt(correction);
    }

    void Hush()
    {
        if (_voice is not { } voice) return;
        _voice = null;
        _quietAt = Environment.TickCount64 + EchoTailMs;
        Close(voice);
    }

    void WarnVoice()
    {
        if (_voiceWarned) return;
        _voiceWarned = true;
        _notice(Prefs.T("Spoken status is unavailable. Check the Windows English voice and audio output.",
            "النطق غير متاح. تحقق من الصوت العربي في Windows ومن مخرج الصوت."));
    }

    static bool Matches(CultureInfo? culture) =>
        culture?.TwoLetterISOLanguageName == (Prefs.Current.Arabic ? "ar" : "en");

    // Format covers invisible and bidi override characters.
    internal static bool Unsafe(char c) => char.GetUnicodeCategory(c) is UnicodeCategory.Control or UnicodeCategory.Format
        or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.Surrogate
        or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned;

    static void Close(SpeechRecognitionEngine? engine)
    {
        if (engine is null) return;
        try { engine.RecognizeAsyncCancel(); } catch (Exception) { /* device already gone */ }
        try { engine.Dispose(); } catch (Exception) { /* device already gone */ }
    }

    static void Close(SpeechSynthesizer? voice)
    {
        if (voice is null) return;
        try { voice.SpeakAsyncCancelAll(); } catch (Exception) { /* device already gone */ }
        try { voice.Dispose(); } catch (Exception) { /* device already gone */ }
    }
}
