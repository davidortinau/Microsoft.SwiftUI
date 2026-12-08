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
        var store = new QuizSettingsStore();
#if __MACOS__
        if (MacSplitProbe.TryRun())
            return;
        if (G8SelfCheck.TryRun())
            return;
        if (G1MacDriver.TryRun())
            return;
        var screen = new SettingsScreen(store, embedded: false);
        screen.StartSelfCheck();
        NextApplication.Run(screen.Root);
        GC.KeepAlive(screen);
#else
        // UI tests pass -NextScreen styling (and -NextTheme <id>) to show the theme system sample.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "styling")
        {
            var styling = new StylingScreen(Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextTheme"));
            NextApplication.Run(styling.Root);
            GC.KeepAlive(styling);
            return;
        }
        // UI tests pass -NextScreen slice2 to show the slice 2 control sample instead of the shell.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "slice2")
        {
            var slice2 = new Slice2Screen();
            NextApplication.Run(slice2.Root);
            GC.KeepAlive(slice2);
            return;
        }
        // UI tests pass -NextScreen controls or -NextScreen web to show the .7 control samples.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "controls")
        {
            var controls = new ControlsScreen();
            NextApplication.Run(controls.Root);
            GC.KeepAlive(controls);
            return;
        }
        // -NextScreen parity shows the .9 SentenceStudio parity items.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "parity")
        {
            var parity = new ParityScreen();
            NextApplication.Run(parity.Root);
            GC.KeepAlive(parity);
            return;
        }

        // -NextScreen vocab shows the slice 6 Vocabulary and Minimal Pairs sample.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "vocab")
        {
            var vocab = new VocabScreen();
            NextApplication.Run(vocab.Root);
            GC.KeepAlive(vocab);
            return;
        }
        // -NextScreen p10 shows the .10 SentenceStudio parity items.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p10")
        {
            var p10 = new Parity10Screen();
            NextApplication.Run(p10.Root);
            GC.KeepAlive(p10);
            return;
        }
        // -NextScreen p11 shows the .11 SentenceStudio items (file import, scroll closes the keyboard).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p11")
        {
            var p11 = new Parity11Screen();
            NextApplication.Run(p11.Root);
            GC.KeepAlive(p11);
            return;
        }
        // -NextScreen p12 shows the .12 SentenceStudio item (Sheet.Dismissed after a C# close).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p12")
        {
            var p12 = new Parity12Screen();
            NextApplication.Run(p12.Root);
            GC.KeepAlive(p12);
            return;
        }
        // -NextScreen p13 shows the .13 SentenceStudio items (Text line limit, Toggle labels hidden).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p13")
        {
            var p13 = new Parity13Screen();
            NextApplication.Run(p13.Root);
            GC.KeepAlive(p13);
            return;
        }
        // -NextScreen p14 shows the .14 SentenceStudio items (Form button hit area, tab badge, blocking overlay).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p14")
        {
            var p14 = new Parity14Screen();
            NextApplication.Run(p14.Root);
            GC.KeepAlive(p14);
            return;
        }
        // -NextScreen p15 shows the .15 SentenceStudio items (bootstrap button with a fixed size, text and button line limits).
        // -NextScreen p15board shows the Matching board (flexible heights and a capped width).
        var screen15 = Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen");
        if (screen15 == "p15" || screen15 == "p15board")
        {
            var p15 = new Parity15Screen(screen15 == "p15board");
            NextApplication.Run(p15.Root);
            GC.KeepAlive(p15);
            return;
        }
        // -NextScreen p16 shows the Matching board on a titled VStack page; p16scroll shows it in a Scroll and a VGrid.
        if (screen15 == "p16" || screen15 == "p16scroll")
        {
            var p16 = new Parity16Screen(screen15 == "p16scroll");
            NextApplication.Run(p16.Root);
            GC.KeepAlive(p16);
            return;
        }
        // -NextScreen p17fill/p17round/p17split/p17a11y/p17hstack/p17header show the .17 SentenceStudio reports.
        if (screen15 is "p17fill" or "p17round" or "p17split" or "p17a11y" or "p17hstack" or "p17header")
        {
            var p17 = new Parity17Screen(screen15);
            NextApplication.Run(p17.Root);
            GC.KeepAlive(p17);
            return;
        }
        // -NextScreen p24controls shows the slice 1 control gaps (field labels, tints, progress, slider).
        if (screen15 is "p24controls")
        {
            var p24 = new Parity24Screen();
            NextApplication.Run(p24.Root);
            GC.KeepAlive(p24);
            return;
        }
        // -NextScreen p26lineheight shows LineHeight on buttons and text inputs.
        if (screen15 is "p26lineheight")
        {
            var p26 = new Parity26Screen();
            NextApplication.Run(p26.Root);
            GC.KeepAlive(p26);
            return;
        }
        // -NextScreen p28ids / p28split / p28toolbar show container identifiers and the text toolbar
        // button color (.35).
        if (screen15 is "p28ids" or "p28split" or "p28toolbar")
        {
            var p28 = new Parity28Screen(screen15["p28".Length..]);
            NextApplication.Run(p28.Root);
            GC.KeepAlive(p28);
            return;
        }
        // -NextScreen p36order shows the .36 modifier-order probes O1-O6; p36tap the onTapGesture probes.
        if (screen15 is "p36order" or "p36tap")
        {
            var p36 = new Parity36Screen(screen15 is "p36tap");
            NextApplication.Run(p36.Root);
            GC.KeepAlive(p36);
            return;
        }
        // -NextScreen p39counters: the G1/G2 update-scope and interop counters probe.
        if (screen15 is "p39counters")
        {
            var p39 = new Parity39Screen();
            NextApplication.Run(p39.Root);
            GC.KeepAlive(p39);
            return;
        }
        // -NextScreen p41: G8a NativeView (size, update and release of an app-made UIView).
        if (screen15 is "p41")
        {
            var p41 = new Parity41Screen();
            NextApplication.Run(p41.Root);
            GC.KeepAlive(p41);
            return;
        }
        // -NextScreen p42: G8b Swift extension ABI (a kind registered by a separate Swift framework).
        if (screen15 is "p42")
        {
            var p42 = new Parity42Screen();
            NextApplication.Run(p42.Root);
            GC.KeepAlive(p42);
            return;
        }
        // -NextScreen p40: the BaristaNotes .40 gaps (navigation titles, tab and map accessibility, map camera).
        if (screen15 is "p40")
        {
            var p40 = new Parity40Screen();
            NextApplication.Run(p40.Root);
            GC.KeepAlive(p40);
            return;
        }
        // -NextScreen g1list/g1form/g1stack: G1 update scope in containers; g3identity/g3selection: G3 identity across updates.
        if (screen15 is "g1list" or "g1form" or "g1stack")
        {
            var g1 = new ScopeIdentity1Screen(screen15[2..]);
            NextApplication.Run(g1.Root);
            GC.KeepAlive(g1);
            return;
        }
        if (screen15 is "g3identity")
        {
            var g3 = new ScopeIdentity3Screen();
            NextApplication.Run(g3.Root);
            GC.KeepAlive(g3);
            return;
        }
        if (screen15 is "g3selection")
        {
            var g3s = new ScopeIdentitySelectionScreen();
            NextApplication.Run(g3s.Root);
            GC.KeepAlive(g3s);
            return;
        }
        // -NextScreen p38hang shows the choose-own dashboard tree (H1); p38grid the VGrid alignment (G1).
        // -NextScreen p38formtap-<variant>: a tap gesture on a Sign In shaped Form (plain: PlainProbeTests.test30FormTap).
        if (screen15 is not null && screen15.StartsWith("p38formtap-", StringComparison.Ordinal))
        {
            var p38f = new Parity38Screen(screen15[3..]);
            NextApplication.Run(p38f.Root);
            GC.KeepAlive(p38f);
            return;
        }
        if (screen15 is "p38hang" or "p38grid" or "p38tab" or "p38bright" or "p38hstack" or "p38symbol" or "p38labelframe" or "p38lpstate" or "p38symfont")
        {
            var p38 = new Parity38Screen(screen15[3..]);
            NextApplication.Run(p38.Root);
            GC.KeepAlive(p38);
            return;
        }
        // -NextScreen p37geo (and the other p37 screens) show the .37 adapter probes.
        if (screen15 is not null && screen15.StartsWith("p37", StringComparison.Ordinal))
        {
            var p37 = new Parity37Screen(screen15[3..]);
            NextApplication.Run(p37.Root);
            GC.KeepAlive(p37);
            return;
        }
        // -NextScreen p29hit shows the .35 hit-test probes (no added hit shapes).
        if (screen15 is "p29hit" or "p29seg" or "p29spell")
        {
            var p29 = new Parity29Screen(screen15.Substring(3));
            NextApplication.Run(p29.Root);
            GC.KeepAlive(p29);
            return;
        }
        // -NextScreen p27rowtap shows a main button in its own Form row (R8-18); p27list is the List control.
        if (screen15 is "p27rowtap" or "p27list")
        {
            var p27 = new Parity27Screen(screen15 == "p27list");
            NextApplication.Run(p27.Root);
            GC.KeepAlive(p27);
            return;
        }
        // -NextScreen p25tabs shows a page opened after the tab bar minimized (R3-2).
        if (screen15 is "p25tabs")
        {
            var p25 = new Parity25Screen();
            NextApplication.Run(p25.Root);
            GC.KeepAlive(p25);
            return;
        }
        // -NextScreen p23toolbar removes and adds again a ToolbarItem with the same key.
        if (screen15 is "p23toolbar")
        {
            var p23 = new Parity23Screen();
            NextApplication.Run(p23.Root);
            GC.KeepAlive(p23);
            return;
        }
        // -NextScreen p18split shows the iPad size-class needs (-NextTabBarAlways 1 for the .18 rule;
        // -NextSplitKeepsTabBar 1 sets the rule on the SplitView instead of the page;
        // -NextPushedOnlyCompact 1 sets the page flag on the page pushed on the detail stack).
        if (screen15 is "p18split")
        {
            var defaults = Foundation.NSUserDefaults.StandardUserDefaults;
            var always = defaults.StringForKey("NextTabBarAlways") == "1";
            var splitRule = defaults.StringForKey("NextSplitKeepsTabBar") == "1";
            var pushedOnlyCompact = defaults.StringForKey("NextPushedOnlyCompact") == "1";
            var p18 = new Parity18Screen(onlyCompact: !always && !splitRule, splitKeepsTabBar: splitRule, pushedOnlyCompact: pushedOnlyCompact);
            NextApplication.Run(p18.Root);
            GC.KeepAlive(p18);
            return;
        }
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "web")
        {
            var web = new WebScreen();
            NextApplication.Run(web.Root);
            GC.KeepAlive(web);
            return;
        }
        // The SentenceStudio slice 1 shell: sign-in, tabs, splits, theme, and localized strings.
        var shell = new ShellScreen(store);
        NextApplication.Run(shell.Root, shell.ScenePhaseChanged);
        GC.KeepAlive(shell);
#endif
    }
}

// The SentenceStudio Voice & Quiz settings form (QuizSettingsView.cs) on SwiftUI Next.
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed partial class SettingsScreen : Component
{
    private readonly QuizSettingsStore _store;
    private QuizSettings? _draft;
    // The values that count as unchanged: the stored values plus the automatic voice choice.
    private QuizSettings? _baseline;
    private (string Id, string Name)[] _voices = [];
    private bool _voiceLoading;
    private int _voiceGeneration;
    private string? _feedback;
    private readonly bool _embedded;

    // Embedded: the form alone, for a detail column that the shell owns. Not embedded: a list and a pushed form.
    public SettingsScreen(QuizSettingsStore store, bool embedded)
    {
        _store = store;
        _embedded = embedded;
    }

    public bool HasUnsavedChanges => _draft is { } draft && draft != _baseline;

    protected override Element Body() => _embedded ? QuizForm(_draft ?? _store.Read()) : Standalone();

    private Element Standalone() => new NavigationStack("native.settings.navigation")
    {
        Children =
        [
            new List("native.settings.list")
            {
                Children =
                [
                    // The SwiftUI default style: a .plain button takes taps only on its drawn label.
                    new Button("native.settings.quiz.open")
                    {
                        Action = Open,
                        Children = [new HStack("native.settings.quiz.open.row") { Children = [new Text("native.settings.quiz.open.title") { Value = "Voice & Quiz" }, new Spacer("native.settings.quiz.open.spacer"), new Symbol("native.settings.quiz.open.chevron") { Name = "chevron.right" }] }],
                    },
                    new Text("native.settings.quiz.summary") { Value = Summary(_store.Read()) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                ],
            }.ListStyle(ListStyle.Plain).NavigationTitle("Settings"),
        ],
        Path = _draft is { } draft ? [QuizForm(draft)] : [],
        PathChanged = count => { if (count == 0) Close(); },
    };

    public void Close() => SetState(() => { _draft = null; _baseline = null; _feedback = null; ++_voiceGeneration; _voiceLoading = false; });

    public void Notice(string text) => SetState(() => _feedback = text);

    private void Discard() => SetState(() => { _draft = _baseline ?? _store.Read(); _feedback = null; });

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
            Alignment = HorizontalAlignment.Leading,
            Spacing = 4,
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
                new Text("native.settings.quiz.direction.help") { Value = "Choose which side of the vocab card is shown as the prompt." }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            ],
        });
        voice.Add(Switch("native.settings.quiz.autoplay", "Autoplay Audio", quiz.AutoplayAudio, value => draft => draft with { AutoplayAudio = value }));
        voice.Add(Switch("native.settings.quiz.mnemonics", "Show Mnemonics", quiz.ShowMnemonics, value => draft => draft with { ShowMnemonics = value }));

        var duration = DurationTitle(quiz.AutoAdvanceSeconds);
        var last = new List<Element>
        {
            new VStack("native.settings.quiz.duration.group")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 4,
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
            new Button("native.settings.quiz.save") { Title = "Save Preferences", SystemImage = "checkmark.circle", Action = Save }.Disabled(!(!_voiceLoading)),
        };
        if (_embedded && HasUnsavedChanges)
            last.Add(new Button("native.settings.quiz.discard") { Title = "Discard Changes", SystemImage = "arrow.uturn.backward", Action = Discard });
        if (_feedback is { } feedback)
            last.Add(new Text("native.settings.quiz.feedback") { Value = feedback }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary));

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
                        new Text("native.settings.quiz.modalities.help") { Value = "Choose which cues to show for the prompt. If a photo isn't available, the quiz falls back to text." }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    ],
                },
                new Section("native.settings.quiz.section.save") { Children = last.ToArray() },
            ],
        };
    }

    private Toggle Switch(string key, string title, bool isOn, Func<bool, Func<QuizSettings, QuizSettings>> change) =>
        new(key) { Title = title, IsOn = isOn, Changed = value => Edit(change(value)) };

    public void Open()
    {
        var settings = _store.Read();
        SetState(() => { _draft = settings; _baseline = settings; _voices = []; _feedback = null; });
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
                    {
                        _draft = draft with { VoiceId = voices[0].Id };
                        if (_baseline is { } baseline && baseline.VoiceLanguage == language && baseline.VoiceId == draft.VoiceId)
                            _baseline = baseline with { VoiceId = voices[0].Id };
                    }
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
            _baseline = saved;
        });
    }

    private static string DurationTitle(double seconds) =>
        string.Format(CultureInfo.CurrentCulture, "Auto-Advance Duration: {0} s", seconds.ToString("0.#", CultureInfo.CurrentCulture));

    internal static string Summary(QuizSettings s) =>
        $"{s.VoiceLanguage} · {s.VoiceId} · {s.Direction} · autoplay {On(s.AutoplayAudio)} · mnemonics {On(s.ShowMnemonics)} · text {On(s.TextPrompt)} audio {On(s.AudioPrompt)} photo {On(s.PhotoPrompt)} · {s.AutoAdvanceSeconds:0.#} s";

    private static string On(bool value) => value ? "on" : "off";
}
