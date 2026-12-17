using System.Globalization;
using System.Resources;
using Foundation;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// SentenceStudio slice 1 on Microsoft.SwiftUI: sign-in, the tab shell, a Study navigation path with a back
// gate, the Library three-column split, and the Settings split (Voice & Quiz, Language, Appearance).
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed class ShellScreen : Component
{
    private const string DemoEmail = "demo@sentencestudio.app";
    private const string DemoPassword = "study123";
    private const string SignedInKey = "SwiftUISignedIn";
    private const string CultureKey = "SwiftUICulture";

    private readonly QuizSettingsStore _store;
    private readonly SettingsScreen _quiz;
    private readonly NSUserDefaults _defaults = NSUserDefaults.StandardUserDefaults;

    // Sign-in.
    private bool _signedIn;
    private string _email = "";
    private string _password = "";
    private bool _showPassword;
    private bool _remember = true;
    private string? _signInError;
    private bool _authenticating;

    // Shell.
    private string _tab = "native.tab.study";
    private readonly List<string> _scenePhases = [];

    // Study: a multi-level path with a C# back gate.
    private int _studyDepth;
    private bool _blockBack;
    private bool _hideBack;
    private string? _studyNotice;

    // Library: three columns.
    private string? _collection;
    private string? _resource;
    private bool _vocabulary;
    private string _libraryColumn = "sidebar";

    // Settings: two columns with a back gate on unsaved Voice & Quiz edits.
    private string? _settingsPage;
    private string _settingsColumn = "sidebar";

    // Language and appearance.
    private string _practice = "";
    private string _typeOverride = "";
    private string _systemTypeSize = "large";
    private double _fontScale = 1;
    private string _colorScheme = "system";
    private double _width;

    public ShellScreen(QuizSettingsStore store)
    {
        _store = store;
        _quiz = new SettingsScreen(store, embedded: true);
        _tab = "native.tab.study";
        _remember = true;
        _fontScale = 1;
        _colorScheme = "system";
        _systemTypeSize = "large";
        _libraryColumn = "sidebar";
        _settingsColumn = "sidebar";

        var resources = new ResourceManager("MicrosoftSwiftUI.Settings.Resources.Strings", typeof(ShellScreen).Assembly);
        SwiftUILocalization.Configure((key, culture) => resources.GetString(key, culture));
        var culture = _defaults.StringForKey(CultureKey) is { Length: > 0 } name ? name : "en";
        SwiftUILocalization.SetCulture(CultureInfo.GetCultureInfo(culture));

        if (_defaults.BoolForKey("SwiftUISignedOut"))
            _defaults.RemoveObject(SignedInKey);
        _signedIn = _defaults.BoolForKey(SignedInKey);
        Console.WriteLine($"MSUI_SHELL start signedIn={_signedIn} culture={SwiftUILocalization.Culture.Name}");
    }

    private static string T(string key) => SwiftUILocalization.Text(key);
    private static string F(string key, params object?[] args) => SwiftUILocalization.Format(key, args);

    public void ScenePhaseChanged(SwiftUIScenePhase phase)
    {
        Console.WriteLine($"MSUI_SCENE phase={phase}");
        SetState(() => _scenePhases.Add(phase.ToString().ToLowerInvariant()));
    }

    protected override Element Body()
    {
        // The system size: this component reads the environment above its own .dynamicTypeSize.
        _systemTypeSize = SampleTheme.Name(EnvironmentValue(EnvironmentValues.DynamicTypeSize));
        var root = SampleTheme.Root("native.theme", _signedIn ? Tabs() : SignIn())
            .Tint(SampleTheme.Tint("#3B5BDB", "#91A7FF"))
            .PreferredColorScheme(SampleTheme.Scheme(_colorScheme))
            .Environment(EnvironmentValues.Locale, SwiftUILocalization.Culture.Name)
            .OnGeometryChange(size => _width = Math.Round(size.Width));
        return SampleTheme.Size(_typeOverride) is { } size ? root.DynamicTypeSize(size) : root;
    }

    // ---- Sign-in (SignInView.cs) ----

    private Element SignIn()
    {
        var editable = !_authenticating;
        Element password = _showPassword
            ? new TextField("native.signin.password.visible") { Placeholder = T("SignIn.Password"), Value = _password, IsEnabled = editable, Changed = value => { _password = value; _signInError = null; } }
            : new SecureField("native.signin.password") { Placeholder = T("SignIn.Password"), Value = _password, IsEnabled = editable, Changed = value => { _password = value; _signInError = null; } };
        var rows = new List<Element>
        {
            new LabeledContent("native.signin.email.row")
            {
                Title = T("SignIn.Email"),
                Children =
                [
                    // A controlled field: C# corrects the value on every change (lowercase, no spaces).
                    new TextField("native.signin.email")
                    {
                        Placeholder = "name@example.com",
                        Value = _email,
                        IsEnabled = editable,
                        Changed = value =>
                        {
                            _email = new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
                            _signInError = null;
                            Console.WriteLine($"MSUI_EMAIL typed='{value}' controlled='{_email}'");
                        },
                    },
                ],
            },
            new LabeledContent("native.signin.password.row")
            {
                Title = T("SignIn.Password"),
                Children =
                [
                    password,
                    // The visibility button is separate from the field and stays usable while signing in.
                    new Button("native.signin.password.toggle")
                    {
                        Action = () => _showPassword = !_showPassword,
                        Children = [new Symbol("native.signin.password.toggle.icon") { Name = _showPassword ? "eye.slash" : "eye" }],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain),
                ],
            },
            new Toggle("native.signin.remember") { Title = T("SignIn.Remember"), IsOn = _remember, IsEnabled = editable, Changed = value => _remember = value },
        };
        var actions = new List<Element>
        {
            new Button("native.signin.submit")
            {
                Title = T("SignIn.Submit"),
                SystemImage = "person.crop.circle.badge.checkmark",
                Action = SubmitSignIn,
            }.Disabled(!(editable && _email.Length > 0 && _password.Length > 0)),
            new Text("native.signin.hint") { Value = F("SignIn.Hint", DemoEmail, DemoPassword) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
        };
        if (_authenticating)
            actions.Add(new Progress("native.signin.progress") { Title = T("SignIn.Working") });
        if (_signInError is { } error)
            actions.Add(new Text("native.signin.error") { Value = error }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary));
        return new NavigationStack("native.signin.stack")
        {
            Children =
            [
                new Form("native.signin.form")
                {
                    Title = T("SignIn.Title"),
                    Children =
                    [
                        new Section("native.signin.section.account") { Children = rows.ToArray() },
                        new Section("native.signin.section.actions") { Children = actions.ToArray() },
                    ],
                },
            ],
        };
    }

    private void SubmitSignIn()
    {
        if (_authenticating)
            return;
        var (email, password) = (_email, _password);
        // The fields and the Remember toggle are disabled while the (simulated) auth request runs.
        _authenticating = true;
        _signInError = null;
        Console.WriteLine("MSUI_SIGNIN result=pending");
        // UI tests pass -SwiftUISignInDelayMs to keep the in-progress state long enough to inspect.
        var delay = (int)_defaults.IntForKey("SwiftUISignInDelayMs");
        _ = Task.Run(async () =>
        {
            await Task.Delay(delay > 0 ? delay : 1500);
            var ok = email == DemoEmail && password == DemoPassword;
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() => FinishSignIn(ok)));
        });
    }

    private void FinishSignIn(bool ok)
    {
        _authenticating = false;
        // A programmatic clear of a controlled field: the native secure field shows the C# value.
        _password = "";
        if (!ok)
        {
            _signInError = T("SignIn.Error");
            Console.WriteLine("MSUI_SIGNIN result=rejected password-cleared");
            return;
        }
        _signedIn = true;
        if (_remember)
            _defaults.SetBool(true, SignedInKey);
        Console.WriteLine($"MSUI_SIGNIN result=ok remember={_remember}");
    }

    private void SignOut()
    {
        _defaults.RemoveObject(SignedInKey);
        _signedIn = false;
        _studyDepth = 0;
        _settingsPage = null;
        _settingsColumn = "sidebar";
        _quiz.Close();
    }

    // ---- Tab shell (ApplicationScene.cs) ----

    private Element Tabs() => new Tabs("native.tabs")
    {
        Selection = _tab,
        Style = "tabBarOnly",
        Changed = tab => _tab = tab,
        Children =
        [
            new Tab("native.tab.study") { Title = T("Tab.Study"), Symbol = "book", Children = [Study()] },
            new Tab("native.tab.library") { Title = T("Tab.Library"), Symbol = "books.vertical", Children = [Library()] },
            new Tab("native.tab.settings") { Title = T("Tab.Settings"), Symbol = "gearshape", Children = [Settings()] },
        ],
    };

    // ---- Study: NavigationStack path and back gate ----

    private Element Study() => new NavigationStack("native.study.stack")
    {
        CanGoBack = !_hideBack,
        PathChanged = count => PopStudy((int)count),
        Children =
        [
            new List("native.study.home")
            {
                Children =
                [
                    new Text("native.study.scene") { Value = F("Study.Scene", _scenePhases.LastOrDefault() ?? "-", _scenePhases.Count, string.Join(",", _scenePhases.TakeLast(6))) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    StudyOpen(1),
                    new Toggle("native.study.block") { Title = T("Study.BlockBack"), IsOn = _blockBack, Changed = value => _blockBack = value },
                    new Toggle("native.study.hide") { Title = T("Study.HideBack"), IsOn = _hideBack, Changed = value => _hideBack = value },
                ],
            }.NavigationTitle(T("Study.Title")),
        ],
        Path = Enumerable.Range(1, _studyDepth).Select(StudyLesson).ToArray(),
    };

    private Element StudyLesson(int level)
    {
        var rows = new List<Element> { new Text($"native.study.lesson{level}.title") { Value = F("Study.Lesson", level) } };
        if (level < 3)
            rows.Add(StudyOpen(level + 1));
        rows.Add(new Toggle($"native.study.lesson{level}.block") { Title = T("Study.BlockBack"), IsOn = _blockBack, Changed = value => _blockBack = value });
        rows.Add(new Toggle($"native.study.lesson{level}.hide") { Title = T("Study.HideBack"), IsOn = _hideBack, Changed = value => _hideBack = value });
        rows.Add(new Button($"native.study.lesson{level}.home") { Action = () => { _studyDepth = 0; _studyNotice = null; }, Children = [new Text($"native.study.lesson{level}.home.title") { Value = T("Study.Home") }] }.ButtonStyle(PrimitiveButtonStyle.Plain));
        if (_studyNotice is { } notice && level == _studyDepth)
            rows.Add(new Text($"native.study.lesson{level}.notice") { Value = notice }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary));
        return new List($"native.study.lesson{level}") { Children = rows.ToArray() }.NavigationTitle(F("Study.Lesson", level));
    }

    private Button StudyOpen(int level) => new($"native.study.open{level}")
    {
        Action = () => { _studyDepth = level; _studyNotice = null; },
        Children = [new Text($"native.study.open{level}.title") { Value = F("Study.Open", level) }],
    };

    private void PopStudy(int count)
    {
        // The back gate (CanNavigateBack): a refused pop keeps the C# path, and the next render puts it back.
        if (_blockBack)
        {
            _studyNotice = T("Study.BackBlocked");
            Console.WriteLine($"MSUI_PATH study refused pop to {count} depth={_studyDepth}");
            return;
        }
        _studyDepth = Math.Min(_studyDepth, count);
        _studyNotice = null;
        Console.WriteLine($"MSUI_PATH study depth={_studyDepth}");
    }

    // ---- Library: three-column NavigationSplitView (SceneNavigation.cs) ----

    private static readonly (string Id, string Name, string[] Resources)[] Collections =
    [
        ("korean", "Korean Basics", ["Greetings", "Numbers", "Cafe Talk"]),
        ("travel", "Travel", ["At the Airport", "Hotel Check-in"]),
    ];

    private Element Library()
    {
        var collection = Collections.FirstOrDefault(c => c.Id == _collection);
        Element content = collection.Id is null
            ? new Text("native.library.content.empty") { Value = T("Library.PickCollection") }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)
            : new List("native.library.content")
            {
                Children = collection.Resources.Select((name, i) => (Element)new Button($"native.library.resource.{collection.Id}{i}")
                {
                    Action = () => { _resource = name; _vocabulary = false; _libraryColumn = "detail"; },
                    Children = [new Text($"native.library.resource.{collection.Id}{i}.title") { Value = name }],
                }.ButtonStyle(PrimitiveButtonStyle.Plain)).ToArray(),
            }.NavigationTitle(collection.Name);
        Element detailRoot = _resource is null
            ? new Text("native.library.detail.empty") { Value = T("Library.PickResource") }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)
            : new List("native.library.detail")
            {
                Children =
                [
                    new Text("native.library.detail.name") { Value = _resource },
                    new Button("native.library.detail.vocab")
                    {
                        Action = () => _vocabulary = true,
                        Children = [new Text("native.library.detail.vocab.title") { Value = T("Library.Vocabulary") }],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain),
                ],
            }.NavigationTitle(_resource);
        return new SplitView("native.library.split")
        {
            PreferredCompactColumn = _libraryColumn,
            ColumnVisibility = "all",
            SidebarMinWidth = 280,
            SidebarIdealWidth = 320,
            SidebarMaxWidth = 400,
            CompactColumnChanged = column => { _libraryColumn = column; Console.WriteLine($"MSUI_SPLIT library column={column}"); },
            VisibilityChanged = value => Console.WriteLine($"MSUI_SPLIT library visibility={value}"),
            Children =
            [
                new List("native.library.sidebar")
                {
                    Children = Collections.Select(c => (Element)new Button($"native.library.collection.{c.Id}")
                    {
                        Action = () => { _collection = c.Id; _resource = null; _vocabulary = false; _libraryColumn = "content"; },
                        Children = [new Text($"native.library.collection.{c.Id}.title") { Value = c.Name }],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain)).ToArray(),
                }.NavigationTitle(T("Library.Collections")),
                content,
                new NavigationStack("native.library.detail.stack")
                {
                    PathChanged = count => _vocabulary = count > 0,
                    Children = [detailRoot],
                    Path = _vocabulary && _resource is not null
                        ? [new List("native.library.vocab") { Children = [new Text("native.library.vocab.word") { Value = "안녕하세요 · hello" }] }.NavigationTitle(T("Library.Vocabulary"))]
                        : [],
                },
            ],
        };
    }

    // ---- Settings: two-column split with a back gate (ApplicationScene.Settings.cs) ----

    private Element Settings()
    {
        Element detail = _settingsPage switch
        {
            "quiz" => new ComponentHost("native.settings.detail.quiz", _quiz),
            "language" => Language(),
            "appearance" => Appearance(),
            _ => new Text("native.settings.detail.empty") { Value = T("Settings.Pick") }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
        };
        return new SplitView("native.settings.split")
        {
            Style = "balanced",
            SidebarToggleHidden = true,
            ColumnVisibility = "all",
            PreferredCompactColumn = _settingsColumn,
            CompactColumnChanged = SettingsColumnChanged,
            Children =
            [
                new List("native.settings.sidebar")
                {
                    Children =
                    [
                        SettingsRow("native.settings.quiz.open", T("Settings.Quiz"), "quiz"),
                        new Text("native.settings.quiz.summary") { Value = SettingsScreen.Summary(_store.Read()) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                        SettingsRow("native.settings.language.open", T("Settings.Language"), "language"),
                        SettingsRow("native.settings.appearance.open", T("Settings.Appearance"), "appearance"),
                        new Button("native.settings.signout") { Title = T("Settings.SignOut"), SystemImage = "rectangle.portrait.and.arrow.right", Action = SignOut },
                    ],
                }.NavigationTitle(T("Tab.Settings")),
                detail,
            ],
        };
    }

    private Button SettingsRow(string key, string title, string page) => new(key)
    {
        Action = () => OpenSettingsPage(page),
        Children = [new HStack(key + ".row") { Children = [new Text(key + ".title") { Value = title }, new Spacer(key + ".spacer"), new Symbol(key + ".chevron") { Name = "chevron.right" }] }],
    };

    private void OpenSettingsPage(string page)
    {
        if (_settingsPage == "quiz" && page != "quiz" && !CloseSettingsPage())
            return;
        if (page == "quiz" && _settingsPage != "quiz")
            _quiz.Open();
        _settingsPage = page;
        _settingsColumn = "detail";
    }

    private void SettingsColumnChanged(string column)
    {
        Console.WriteLine($"MSUI_SPLIT settings column={column} page={_settingsPage}");
        if (column != "sidebar")
        {
            _settingsColumn = column;
            return;
        }
        // Back in the collapsed split. Refused while Voice & Quiz has unsaved edits: the detail column stays.
        if (CloseSettingsPage())
            _settingsColumn = "sidebar";
        else
            _settingsColumn = "detail";
    }

    private bool CloseSettingsPage()
    {
        if (_settingsPage == "quiz")
        {
            if (_quiz.HasUnsavedChanges)
            {
                _quiz.Notice(T("Settings.SaveFirst"));
                Console.WriteLine("MSUI_SPLIT settings refused close (unsaved)");
                return false;
            }
            _quiz.Close();
        }
        _settingsPage = null;
        return true;
    }

    private Element Language() => new Form("native.settings.language")
    {
        Title = T("Settings.Language"),
        Children =
        [
            new Section("native.settings.language.section")
            {
                Children =
                [
                    new Picker("native.settings.language.picker")
                    {
                        Title = T("Settings.Language"),
                        Style = "segmented",
                        Options = [new PickerOption { Value = "en", Title = "English" }, new PickerOption { Value = "ko", Title = "한국어" }],
                        Selection = SwiftUILocalization.Culture.TwoLetterISOLanguageName,
                        Changed = SetLanguage,
                    },
                    new Text("native.settings.language.sample") { Value = F("Language.Sample", DateTime.Now.ToString("D", SwiftUILocalization.Culture)) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                ],
            },
            new Section("native.settings.language.practice.section")
            {
                Title = T("Language.Practice"),
                Children =
                [
                    // A controlled field that C# keeps as typed: equal values are not written back (IME-safe).
                    new TextField("native.settings.language.practice") { Placeholder = "안녕하세요", Value = _practice, Changed = value => _practice = value },
                    new Text("native.settings.language.count") { Value = F("Language.Count", _practice.Length, _practice) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                ],
            },
        ],
    };

    private void SetLanguage(string name)
    {
        if (name is not ("en" or "ko"))
            return;
        _defaults.SetString(name, CultureKey);
        SwiftUILocalization.SetCulture(CultureInfo.GetCultureInfo(name));
        Console.WriteLine($"MSUI_CULTURE {SwiftUILocalization.Culture.Name} tab={T("Tab.Settings")}");
    }

    // ---- Appearance: SourceUiStyle roles and dynamic type ----

    private static readonly string[] TypeOverrides = ["", "xSmall", "large", "accessibility3"];

    private Element Appearance()
    {
        var size = _typeOverride.Length > 0 ? _typeOverride : _systemTypeSize;
        var title = SourceStyle.Resolve(SourceStyle.Title, size, _fontScale);
        var body = SourceStyle.Resolve(SourceStyle.Body, size, _fontScale);
        var caption = SourceStyle.Resolve(SourceStyle.Caption, size, _fontScale);
        return new Form("native.settings.appearance")
        {
            Title = T("Settings.Appearance"),
            Children =
            [
                new Section("native.settings.appearance.controls")
                {
                    Children =
                    [
                        new Picker("native.settings.appearance.size")
                        {
                            Title = T("Appearance.TextSize"),
                            Style = "segmented",
                            Options = TypeOverrides.Select(value => new PickerOption { Value = value.Length == 0 ? "system" : value, Title = value.Length == 0 ? T("Appearance.System") : value switch { "xSmall" => "XS", "large" => "L", _ => "AX3" } }).ToArray(),
                            Selection = _typeOverride.Length == 0 ? "system" : _typeOverride,
                            Changed = value => _typeOverride = value == "system" ? "" : value,
                        },
                        new Text("native.settings.appearance.scale.label") { Value = F("Appearance.FontScale", _fontScale.ToString("0.0", SwiftUILocalization.Culture)) },
                        new Slider("native.settings.appearance.scale") { Title = T("Appearance.FontScale"), Minimum = 0.8, Maximum = 1.6, Step = 0.1, Value = _fontScale, Changed = value => _fontScale = Math.Round(value, 1) },
                        new Picker("native.settings.appearance.scheme")
                        {
                            Title = T("Appearance.Scheme"),
                            Style = "segmented",
                            Options = [new PickerOption { Value = "system", Title = T("Appearance.System") }, new PickerOption { Value = "light", Title = T("Appearance.Light") }, new PickerOption { Value = "dark", Title = T("Appearance.Dark") }],
                            Selection = _colorScheme,
                            Changed = value => _colorScheme = value,
                        },
                        new Text("native.settings.appearance.environment") { Value = F("Appearance.Environment", _systemTypeSize, size, _width) }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    ],
                },
                new Section("native.settings.appearance.roles")
                {
                    Title = T("Appearance.Roles"),
                    Children =
                    [
                        Role("native.settings.appearance.role.title", T("Appearance.Sample.Title"), title),
                        Role("native.settings.appearance.role.body", T("Appearance.Sample.Body"), body),
                        Role("native.settings.appearance.role.caption", T("Appearance.Sample.Caption"), caption),
                        new Text("native.settings.appearance.sizes") { Value = $"title {title.Size:0.0} · body {body.Size:0.0} · caption {caption.Size:0.0}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    ],
                },
            ],
        };
    }

    private static Element Role(string key, string text, SourceStyle.Resolved style) =>
        new Text(key) { Value = text }
            .Font(Font.System(style.Size).Weight(style.Weight switch
            {
                >= 650 => FontWeight.Bold,
                >= 550 => FontWeight.Semibold,
                >= 450 => FontWeight.Medium,
                _ => FontWeight.Regular,
            }))
            .LineHeight(LineHeight.Multiple(style.LineHeight))
            .ForegroundStyle(Color.Dynamic(Color.FromHex(style.Light), Color.FromHex(style.Dark)));
}

// The SourceUiStyle model: C# computes the font for each role from the system dynamic type size and the
// app font scale. The native text does not scale it again.
internal static class SourceStyle
{
    internal readonly record struct Role(double BaseSize, double Weight, double LineHeight, string Light, string Dark);
    internal readonly record struct Resolved(double Size, double Weight, double LineHeight, string Light, string Dark);

    internal static readonly Role Title = new(28, 700, 1.2, "#1B1F3B", "#F1F3FF");
    internal static readonly Role Body = new(17, 400, 1.4, "#2B2F45", "#D9DCF0");
    internal static readonly Role Caption = new(13, 500, 1.3, "#5C6178", "#A3A8C3");

    // UIKit content size category scale for body text, relative to "large".
    internal static double DynamicTypeScale(string size) => size switch
    {
        "xSmall" => 14.0 / 17,
        "small" => 15.0 / 17,
        "medium" => 16.0 / 17,
        "xLarge" => 19.0 / 17,
        "xxLarge" => 21.0 / 17,
        "xxxLarge" => 23.0 / 17,
        "accessibility1" => 28.0 / 17,
        "accessibility2" => 33.0 / 17,
        "accessibility3" => 40.0 / 17,
        "accessibility4" => 47.0 / 17,
        "accessibility5" => 53.0 / 17,
        _ => 1,
    };

    internal static Resolved Resolve(Role role, string dynamicType, double fontScale) =>
        new(Math.Round(role.BaseSize * DynamicTypeScale(dynamicType) * fontScale, 1), role.Weight, role.LineHeight, role.Light, role.Dark);
}
