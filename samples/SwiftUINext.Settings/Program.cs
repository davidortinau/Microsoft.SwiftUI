using System.Globalization;
using System.Runtime.CompilerServices;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

public static class Program
{
    public static void Main()
    {
        Console.WriteLine($"SwiftUI Next settings: RuntimeFeature.IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported}");
        var screen = new SettingsScreen(new QuizSettingsStore());
#if __MACOS__
        screen.StartSelfCheck();
#endif
        NextApplication.Run(screen.Root);
        GC.KeepAlive(screen);
    }
}

// The SentenceStudio Voice & Quiz settings form (QuizSettingsView.cs) on SwiftUI Next.
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed partial class SettingsScreen : Component
{
    private readonly QuizSettingsStore _store;
    private QuizSettings? _draft;
    private (string Id, string Name)[] _voices = [];
    private bool _voiceLoading;
    private int _voiceGeneration;
    private string? _feedback;

    public SettingsScreen(QuizSettingsStore store) => _store = store;

    protected override Element Body() => new Navigation("native.settings.navigation")
    {
        Title = "Settings",
        Children =
        [
            new List("native.settings.list")
            {
                Children =
                [
                    new Button("native.settings.quiz.open")
                    {
                        Action = Open,
                        Children = [new HStack("native.settings.quiz.open.row") { Children = [new Text("native.settings.quiz.open.title") { Value = "Voice & Quiz" }, new Spacer("native.settings.quiz.open.spacer"), new Symbol("native.settings.quiz.open.chevron") { Name = "chevron.right" }] }],
                    },
                    new Caption("native.settings.quiz.summary") { Value = Summary(_store.Read()) },
                ],
            },
        ],
        Destination = _draft is { } draft ? QuizForm(draft) : null,
        Dismissed = _ => SetState(() => { _draft = null; _feedback = null; ++_voiceGeneration; _voiceLoading = false; }),
    };

    private Element QuizForm(QuizSettings quiz)
    {
        var voice = new List<Element>
        {
            new Picker("native.settings.quiz.voice-language")
            {
                Title = "Language",
                Options = QuizSettings.Languages.Select(language => new PickerOption { Value = language, Title = language }).ToArray(),
                Selection = quiz.VoiceLanguage,
                Changed = SelectVoiceLanguage,
            },
        };
        if (_voiceLoading)
            voice.Add(new Progress("native.settings.quiz.voices.loading") { Title = "Loading..." });
        else if (_voices.Length > 0 || quiz.VoiceId.Length > 0)
            voice.Add(new Picker("native.settings.quiz.voice")
            {
                Title = "Voice",
                Options = (_voices.Length == 0 ? [(quiz.VoiceId, "Current voice")] : _voices)
                    .Select(option => new PickerOption { Value = option.Id, Title = option.Name }).ToArray(),
                Selection = quiz.VoiceId,
                Changed = value => Edit(draft => draft with { VoiceId = value }),
            });
        voice.Add(new VStack("native.settings.quiz.direction.group")
        {
            Children =
            [
                new Text("native.settings.quiz.direction.label") { Value = "Prompt Language" },
                new Picker("native.settings.quiz.direction")
                {
                    Title = "Prompt Language",
                    Style = "segmented",
                    Options =
                    [
                        new PickerOption { Value = "TargetToNative", Title = "Target language" },
                        new PickerOption { Value = "NativeToTarget", Title = "Native language" },
                        new PickerOption { Value = "Mixed", Title = "Mixed" },
                    ],
                    Selection = quiz.Direction,
                    Changed = value => Edit(draft => draft with { Direction = value }),
                },
                new Caption("native.settings.quiz.direction.help") { Value = "Choose which side of the vocab card is shown as the prompt." },
            ],
        });
        voice.Add(Switch("native.settings.quiz.autoplay", "Autoplay Audio", quiz.AutoplayAudio, value => draft => draft with { AutoplayAudio = value }));
        voice.Add(Switch("native.settings.quiz.mnemonics", "Show Mnemonics", quiz.ShowMnemonics, value => draft => draft with { ShowMnemonics = value }));

        var duration = DurationTitle(quiz.AutoAdvanceSeconds);
        var last = new List<Element>
        {
            new VStack("native.settings.quiz.duration.group")
            {
                Children =
                [
                    new Text("native.settings.quiz.duration.label") { Value = duration },
                    new Slider("native.settings.quiz.duration")
                    {
                        Title = duration, Minimum = 1, Maximum = 10, Value = quiz.AutoAdvanceSeconds,
                        Changed = raw => Edit(draft => draft with { AutoAdvanceSeconds = QuizSettings.SnapDuration(raw) }),
                    },
                ],
            },
            new ActionButton("native.settings.quiz.save") { Title = "Save Preferences", Symbol = "checkmark.circle", IsEnabled = !_voiceLoading, Action = Save },
        };
        if (_feedback is { } feedback)
            last.Add(new Caption("native.settings.quiz.feedback") { Value = feedback });

        return new Form("native.settings.quiz")
        {
            Title = "Voice & Quiz",
            Children =
            [
                new Section("native.settings.quiz.section.voice") { Children = voice.ToArray() },
                new Section("native.settings.quiz.section.modalities")
                {
                    Title = "Prompt Modalities",
                    Children =
                    [
                        Switch("native.settings.quiz.text", "Text", quiz.TextPrompt, value => draft => draft with { TextPrompt = value }),
                        Switch("native.settings.quiz.audio", "Audio", quiz.AudioPrompt, value => draft => draft with { AudioPrompt = value }),
                        Switch("native.settings.quiz.photo", "Photo", quiz.PhotoPrompt, value => draft => draft with { PhotoPrompt = value }),
                        new Caption("native.settings.quiz.modalities.help") { Value = "Choose which cues to show for the prompt. If a photo isn't available, the quiz falls back to text." },
                    ],
                },
                new Section("native.settings.quiz.section.save") { Children = last.ToArray() },
            ],
        };
    }

    private Toggle Switch(string key, string title, bool isOn, Func<bool, Func<QuizSettings, QuizSettings>> change) =>
        new(key) { Title = title, IsOn = isOn, Changed = value => Edit(change(value)) };

    private void Open()
    {
        var settings = _store.Read();
        SetState(() => { _draft = settings; _voices = []; _feedback = null; });
        LoadVoices(settings.VoiceLanguage);
    }

    private void Edit(Func<QuizSettings, QuizSettings> change)
    {
        if (_draft is { } draft)
            SetState(() => { _draft = change(draft); _feedback = null; });
    }

    private void SelectVoiceLanguage(string language)
    {
        if (_draft is null || !QuizSettings.Languages.Contains(language))
            return;
        SetState(() => { _draft = _draft with { VoiceLanguage = language, VoiceId = "" }; _voices = []; _feedback = null; });
        LoadVoices(language);
    }

    private void LoadVoices(string language)
    {
        var generation = ++_voiceGeneration;
        SetState(() => _voiceLoading = true);
        _ = Task.Run(async () =>
        {
            var voices = await _store.LoadVoicesAsync(language);
            DispatchQueue.MainQueue.DispatchAsync(() =>
            {
                if (generation != _voiceGeneration || _draft?.VoiceLanguage != language)
                    return;
                SetState(() =>
                {
                    _voices = voices;
                    _voiceLoading = false;
                    if (_draft is { } draft && !voices.Any(voice => voice.Id == draft.VoiceId))
                        _draft = draft with { VoiceId = voices[0].Id };
                });
            });
        });
    }

    private void Save()
    {
        if (_draft is not { } draft || _voiceLoading)
            return;
        var saved = _store.Save(draft);
        Console.WriteLine($"QUIZ_SAVED {saved}");
        SetState(() =>
        {
            _feedback = saved.TextPrompt != draft.TextPrompt ? "At least one prompt modality is required." : "Preferences saved.";
            _draft = saved;
        });
    }

    private static string DurationTitle(double seconds) =>
        string.Format(CultureInfo.CurrentCulture, "Auto-Advance Duration: {0} s", seconds.ToString("0.#", CultureInfo.CurrentCulture));

    private static string Summary(QuizSettings s) =>
        $"{s.VoiceLanguage} · {s.VoiceId} · {s.Direction} · autoplay {On(s.AutoplayAudio)} · mnemonics {On(s.ShowMnemonics)} · text {On(s.TextPrompt)} audio {On(s.AudioPrompt)} photo {On(s.PhotoPrompt)} · {s.AutoAdvanceSeconds:0.#} s";

    private static string On(bool value) => value ? "on" : "off";
}
