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
        // SWIFTUINEXT_G2=1: the G2 payload-bytes check; the process exit code is the result.
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G2") == "1")
        {
            NextApplication.Run(() => new G2PayloadScreen(exitWhenDone: true));
            return;
        }
        if (MacToggleProbe.TryRun())
            return;
        if (MacPickerProbe.TryRun())
            return;
        if (MacMenuProbe.TryRun())
            return;
        if (MacLayoutProbe.TryRun())
            return;
        if (G8SelfCheck.TryRun())
            return;
        if (G1MacDriver.TryRun())
            return;
        NextApplication.Run(() =>
        {
            var screen = new SettingsScreen(store, embedded: false);
            screen.StartSelfCheck();
            return screen;
        });
#else
        // UI tests pass -NextScreen styling (and -NextTheme <id>) to show the theme system sample.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "styling")
        {
            NextApplication.Run(() => new StylingScreen(Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextTheme")));
            return;
        }
        // UI tests pass -NextScreen slice2 to show the slice 2 control sample instead of the shell.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "slice2")
        {
            NextApplication.Run(() => new Slice2Screen());
            return;
        }
        // UI tests pass -NextScreen controls or -NextScreen web to show the .7 control samples.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "controls")
        {
            NextApplication.Run(() => new ControlsScreen());
            return;
        }
        // -NextScreen parity shows the .9 SentenceStudio parity items.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "parity")
        {
            NextApplication.Run(() => new ParityScreen());
            return;
        }

        // -NextScreen vocab shows the slice 6 Vocabulary and Minimal Pairs sample.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "vocab")
        {
            NextApplication.Run(() => new VocabScreen());
            return;
        }
        // -NextScreen p10 shows the .10 SentenceStudio parity items.
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p10")
        {
            NextApplication.Run(() => new Parity10Screen());
            return;
        }
        // -NextScreen p11 shows the .11 SentenceStudio items (file import, scroll closes the keyboard).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p11")
        {
            NextApplication.Run(() => new Parity11Screen());
            return;
        }
        // -NextScreen p12 shows the .12 SentenceStudio item (Sheet.Dismissed after a C# close).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p12")
        {
            NextApplication.Run(() => new Parity12Screen());
            return;
        }
        // -NextScreen p13 shows the .13 SentenceStudio items (Text line limit, Toggle labels hidden).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p13")
        {
            NextApplication.Run(() => new Parity13Screen());
            return;
        }
        // -NextScreen p14 shows the .14 SentenceStudio items (Form button hit area, tab badge, blocking overlay).
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "p14")
        {
            NextApplication.Run(() => new Parity14Screen());
            return;
        }
        // -NextScreen p15 shows the .15 SentenceStudio items (bootstrap button with a fixed size, text and button line limits).
        // -NextScreen p15board shows the Matching board (flexible heights and a capped width).
        var screen15 = Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen");
        if (screen15 == "p15" || screen15 == "p15board")
        {
            NextApplication.Run(() => new Parity15Screen(screen15 == "p15board"));
            return;
        }
        // -NextScreen p16 shows the Matching board on a titled VStack page; p16scroll shows it in a Scroll and a VGrid.
        if (screen15 == "p16" || screen15 == "p16scroll")
        {
            NextApplication.Run(() => new Parity16Screen(screen15 == "p16scroll"));
            return;
        }
        // -NextScreen p17fill/p17round/p17split/p17a11y/p17hstack/p17header show the .17 SentenceStudio reports.
        if (screen15 is "p17fill" or "p17round" or "p17split" or "p17a11y" or "p17hstack" or "p17header")
        {
            NextApplication.Run(() => new Parity17Screen(screen15));
            return;
        }
        // -NextScreen p24controls shows the slice 1 control gaps (field labels, tints, progress, slider).
        if (screen15 is "p24controls")
        {
            NextApplication.Run(() => new Parity24Screen());
            return;
        }
        // -NextScreen p26lineheight shows LineHeight on buttons and text inputs.
        if (screen15 is "p26lineheight")
        {
            NextApplication.Run(() => new Parity26Screen());
            return;
        }
        // -NextScreen p28ids / p28split / p28toolbar show container identifiers and the text toolbar
        // button color (.35).
        if (screen15 is "p28ids" or "p28split" or "p28toolbar")
        {
            NextApplication.Run(() => new Parity28Screen(screen15["p28".Length..]));
            return;
        }
        // -NextScreen p36order shows the .36 modifier-order probes O1-O6; p36tap the onTapGesture probes.
        if (screen15 is "p36order" or "p36tap")
        {
            NextApplication.Run(() => new Parity36Screen(screen15 is "p36tap"));
            return;
        }
        // -NextScreen g2payload: the G2 record, modifier, and child payload-bytes check.
        if (screen15 is "g2payload")
        {
            NextApplication.Run(() => new G2PayloadScreen(exitWhenDone: false));
            return;
        }
        // -NextScreen p39counters: the G1/G2 update-scope and interop counters probe.
        if (screen15 is "p39counters")
        {
            NextApplication.Run(() => new Parity39Screen());
            return;
        }
        // -NextScreen p41: G8a NativeView (size, update and release of an app-made UIView).
        if (screen15 is "p41")
        {
            NextApplication.Run(() => new Parity41Screen());
            return;
        }
        // -NextScreen p42: G8b Swift extension ABI (a kind registered by a separate Swift framework).
        if (screen15 is "p42")
        {
            NextApplication.Run(() => new Parity42Screen());
            return;
        }
        // -NextScreen p43: .accessibilityHidden(true) hides a view from VoiceOver (in-app walk).
        if (screen15 is "p43")
        {
            NextApplication.Run(() => new Parity43Screen());
            return;
        }
        // -NextScreen p40: the BaristaNotes .40 gaps (navigation titles, tab and map accessibility, map camera).
        if (screen15 is "p40")
        {
            NextApplication.Run(() => new Parity40Screen());
            return;
        }
        // -NextScreen g1list/g1form/g1stack: G1 update scope in containers; g3identity/g3selection: G3 identity across updates.
        if (screen15 is "g1list" or "g1form" or "g1stack")
        {
            NextApplication.Run(() => new ScopeIdentity1Screen(screen15[2..]));
            return;
        }
        if (screen15 is "g3identity")
        {
            NextApplication.Run(() => new ScopeIdentity3Screen());
            return;
        }
        if (screen15 is "g3selection")
        {
            NextApplication.Run(() => new ScopeIdentitySelectionScreen());
            return;
        }
        // -NextScreen g5diag: G5 runtime diagnostics for unknown kinds and unknown property values.
        if (screen15 is "g5diag")
        {
            var g5 = new G5DiagnosticsScreen();
            NextApplication.Run(g5.Root);
            GC.KeepAlive(g5);
            return;
        }
        // -NextScreen p38hang shows the choose-own dashboard tree (H1); p38grid the VGrid alignment (G1).
        // -NextScreen p38formtap-<variant>: a tap gesture on a Sign In shaped Form (plain: PlainProbeTests.test30FormTap).
        if (screen15 is not null && screen15.StartsWith("p38formtap-", StringComparison.Ordinal))
        {
            NextApplication.Run(() => new Parity38Screen(screen15[3..]));
            return;
        }
        if (screen15 is "p38hang" or "p38grid" or "p38tab" or "p38bright" or "p38hstack" or "p38symbol" or "p38labelframe" or "p38lpstate" or "p38symfont")
        {
            NextApplication.Run(() => new Parity38Screen(screen15[3..]));
            return;
        }
        // -NextScreen p37geo (and the other p37 screens) show the .37 adapter probes.
        if (screen15 is not null && screen15.StartsWith("p37", StringComparison.Ordinal))
        {
            NextApplication.Run(() => new Parity37Screen(screen15[3..]));
            return;
        }
        // -NextScreen p29hit shows the .35 hit-test probes (no added hit shapes).
        if (screen15 is "p29hit" or "p29seg" or "p29spell")
        {
            NextApplication.Run(() => new Parity29Screen(screen15.Substring(3)));
            return;
        }
        // -NextScreen p27rowtap shows a main button in its own Form row (R8-18); p27list is the List control.
        if (screen15 is "p27rowtap" or "p27list")
        {
            NextApplication.Run(() => new Parity27Screen(screen15 == "p27list"));
            return;
        }
        // -NextScreen p25tabs shows a page opened after the tab bar minimized (R3-2).
        if (screen15 is "p25tabs")
        {
            NextApplication.Run(() => new Parity25Screen());
            return;
        }
        // -NextScreen p23toolbar removes and adds again a ToolbarItem with the same key.
        if (screen15 is "p23toolbar")
        {
            NextApplication.Run(() => new Parity23Screen());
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
            NextApplication.Run(() => new Parity18Screen(onlyCompact: !always && !splitRule, splitKeepsTabBar: splitRule, pushedOnlyCompact: pushedOnlyCompact));
            return;
        }
        if (Foundation.NSUserDefaults.StandardUserDefaults.StringForKey("NextScreen") == "web")
        {
            NextApplication.Run(() => new WebScreen());
            return;
        }
        // The SentenceStudio slice 1 shell: sign-in, tabs, splits, theme, and localized strings.
        ShellScreen? shell = null;
        NextApplication.Run(() => shell = new ShellScreen(store), phase => shell!.ScenePhaseChanged(phase));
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
