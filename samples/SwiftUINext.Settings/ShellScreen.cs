using System.Globalization;
using System.Resources;
using Foundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SentenceStudio slice 1 on SwiftUI Next: sign-in, the tab shell, a Study navigation path with a back
// gate, the Library three-column split, and the Settings split (Voice & Quiz, Language, Appearance).
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed class ShellScreen : Component
{
    private const string DemoEmail = "demo@sentencestudio.app";
    private const string DemoPassword = "study123";
    private const string SignedInKey = "NextSignedIn";
    private const string CultureKey = "NextCulture";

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

        var resources = new ResourceManager("SwiftUINext.Settings.Resources.Strings", typeof(ShellScreen).Assembly);
        NextLocalization.Configure((key, culture) => resources.GetString(key, culture));
        var culture = _defaults.StringForKey(CultureKey) is { Length: > 0 } name ? name : "en";
        NextLocalization.SetCulture(CultureInfo.GetCultureInfo(culture));

        if (_defaults.BoolForKey("NextSignedOut"))
            _defaults.RemoveObject(SignedInKey);
        _signedIn = _defaults.BoolForKey(SignedInKey);
        Console.WriteLine($"NEXT_SHELL start signedIn={_signedIn} culture={NextLocalization.Culture.Name}");
    }

    private static string T(string key) => NextLocalization.Text(key);
    private static string F(string key, params object?[] args) => NextLocalization.Format(key, args);

    public void ScenePhaseChanged(NextScenePhase phase)
    {
        Console.WriteLine($"NEXT_SCENE phase={phase}");
        SetState(() => _scenePhases.Add(phase.ToString().ToLowerInvariant()));
    }

    protected override Element Body() => new Theme("native.theme")
    {
        TintLight = "#3B5BDB",
        TintDark = "#91A7FF",
        ColorScheme = _colorScheme,
        Locale = NextLocalization.Culture.Name,
        DynamicTypeSize = _typeOverride,
        DynamicTypeChanged = size => _systemTypeSize = size,
        WidthChanged = width => _width = Math.Round(width),
        Children = [_signedIn ? Tabs() : SignIn()],
    };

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
                            Console.WriteLine($"NEXT_EMAIL typed='{value}' controlled='{_email}'");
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
                        Style = "plain",
                        Action = () => _showPassword = !_showPassword,
                        Children = [new Symbol("native.signin.password.toggle.icon") { Name = _showPassword ? "eye.slash" : "eye" }],
                    },
                ],
            },
            new Toggle("native.signin.remember") { Title = T("SignIn.Remember"), IsOn = _remember, IsEnabled = editable, Changed = value => _remember = value },
        };
        var actions = new List<Element>
        {
            new ActionButton("native.signin.submit")
            {
                Title = T("SignIn.Submit"),
                Symbol = "person.crop.circle.badge.checkmark",
                IsEnabled = editable && _email.Length > 0 && _password.Length > 0,
                Action = SubmitSignIn,
            },
            new Caption("native.signin.hint") { Value = F("SignIn.Hint", DemoEmail, DemoPassword) },
        };
        if (_authenticating)
            actions.Add(new Progress("native.signin.progress") { Title = T("SignIn.Working") });
        if (_signInError is { } error)
            actions.Add(new Caption("native.signin.error") { Value = error });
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
        Console.WriteLine("NEXT_SIGNIN result=pending");
        // UI tests pass -NextSignInDelayMs to keep the in-progress state long enough to inspect.
        var delay = (int)_defaults.IntForKey("NextSignInDelayMs");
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
            Console.WriteLine("NEXT_SIGNIN result=rejected password-cleared");
            return;
        }
        _signedIn = true;
        if (_remember)
            _defaults.SetBool(true, SignedInKey);
        Console.WriteLine($"NEXT_SIGNIN result=ok remember={_remember}");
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
            new Page("native.study.home")
            {
                Title = T("Study.Title"),
                Children =
                [
                    new Caption("native.study.scene") { Value = F("Study.Scene", _scenePhases.LastOrDefault() ?? "-", _scenePhases.Count, string.Join(",", _scenePhases.TakeLast(6))) },
                    StudyOpen(1),
                    new Toggle("native.study.block") { Title = T("Study.BlockBack"), IsOn = _blockBack, Changed = value => _blockBack = value },
                    new Toggle("native.study.hide") { Title = T("Study.HideBack"), IsOn = _hideBack, Changed = value => _hideBack = value },
                ],
            },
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
        rows.Add(new Button($"native.study.lesson{level}.home") { Style = "plain", Action = () => { _studyDepth = 0; _studyNotice = null; }, Children = [new Text($"native.study.lesson{level}.home.title") { Value = T("Study.Home") }] });
        if (_studyNotice is { } notice && level == _studyDepth)
            rows.Add(new Caption($"native.study.lesson{level}.notice") { Value = notice });
        return new Page($"native.study.lesson{level}") { Title = F("Study.Lesson", level), Children = rows.ToArray() };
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
            Console.WriteLine($"NEXT_PATH study refused pop to {count} depth={_studyDepth}");
            return;
        }
        _studyDepth = Math.Min(_studyDepth, count);
        _studyNotice = null;
        Console.WriteLine($"NEXT_PATH study depth={_studyDepth}");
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
            ? new Caption("native.library.content.empty") { Value = T("Library.PickCollection") }
            : new Page("native.library.content")
            {
                Title = collection.Name,
                Children = collection.Resources.Select((name, i) => (Element)new Button($"native.library.resource.{collection.Id}{i}")
                {
                    Style = "plain",
                    Action = () => { _resource = name; _vocabulary = false; _libraryColumn = "detail"; },
                    Children = [new Text($"native.library.resource.{collection.Id}{i}.title") { Value = name }],
                }).ToArray(),
            };
        Element detailRoot = _resource is null
            ? new Caption("native.library.detail.empty") { Value = T("Library.PickResource") }
            : new Page("native.library.detail")
            {
                Title = _resource,
                Children =
                [
                    new Text("native.library.detail.name") { Value = _resource },
                    new Button("native.library.detail.vocab")
                    {
                        Style = "plain",
                        Action = () => _vocabulary = true,
                        Children = [new Text("native.library.detail.vocab.title") { Value = T("Library.Vocabulary") }],
                    },
                ],
            };
        return new SplitView("native.library.split")
        {
            PreferredCompactColumn = _libraryColumn,
            ColumnVisibility = "all",
            SidebarMinWidth = 280,
            SidebarIdealWidth = 320,
            SidebarMaxWidth = 400,
            CompactColumnChanged = column => { _libraryColumn = column; Console.WriteLine($"NEXT_SPLIT library column={column}"); },
            VisibilityChanged = value => Console.WriteLine($"NEXT_SPLIT library visibility={value}"),
            Children =
            [
                new Page("native.library.sidebar")
                {
                    Title = T("Library.Collections"),
                    Children = Collections.Select(c => (Element)new Button($"native.library.collection.{c.Id}")
                    {
                        Style = "plain",
                        Action = () => { _collection = c.Id; _resource = null; _vocabulary = false; _libraryColumn = "content"; },
                        Children = [new Text($"native.library.collection.{c.Id}.title") { Value = c.Name }],
                    }).ToArray(),
                },
                content,
                new NavigationStack("native.library.detail.stack")
                {
                    PathChanged = count => _vocabulary = count > 0,
                    Children = [detailRoot],
                    Path = _vocabulary && _resource is not null
                        ? [new Page("native.library.vocab") { Title = T("Library.Vocabulary"), Children = [new Text("native.library.vocab.word") { Value = "안녕하세요 · hello" }] }]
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
            _ => new Caption("native.settings.detail.empty") { Value = T("Settings.Pick") },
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
                new Page("native.settings.sidebar")
                {
                    Title = T("Tab.Settings"),
                    Children =
                    [
                        SettingsRow("native.settings.quiz.open", T("Settings.Quiz"), "quiz"),
                        new Caption("native.settings.quiz.summary") { Value = SettingsScreen.Summary(_store.Read()) },
                        SettingsRow("native.settings.language.open", T("Settings.Language"), "language"),
                        SettingsRow("native.settings.appearance.open", T("Settings.Appearance"), "appearance"),
                        new ActionButton("native.settings.signout") { Title = T("Settings.SignOut"), Symbol = "rectangle.portrait.and.arrow.right", Action = SignOut },
                    ],
                },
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
        Console.WriteLine($"NEXT_SPLIT settings column={column} page={_settingsPage}");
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
                Console.WriteLine("NEXT_SPLIT settings refused close (unsaved)");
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
                        Selection = NextLocalization.Culture.TwoLetterISOLanguageName,
                        Changed = SetLanguage,
                    },
                    new Caption("native.settings.language.sample") { Value = F("Language.Sample", DateTime.Now.ToString("D", NextLocalization.Culture)) },
                ],
            },
            new Section("native.settings.language.practice.section")
            {
                Title = T("Language.Practice"),
                Children =
                [
                    // A controlled field that C# keeps as typed: equal values are not written back (IME-safe).
                    new TextField("native.settings.language.practice") { Placeholder = "안녕하세요", Value = _practice, Changed = value => _practice = value },
                    new Caption("native.settings.language.count") { Value = F("Language.Count", _practice.Length, _practice) },
                ],
            },
        ],
    };

    private void SetLanguage(string name)
    {
        if (name is not ("en" or "ko"))
            return;
        _defaults.SetString(name, CultureKey);
        NextLocalization.SetCulture(CultureInfo.GetCultureInfo(name));
        Console.WriteLine($"NEXT_CULTURE {NextLocalization.Culture.Name} tab={T("Tab.Settings")}");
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
                        new Text("native.settings.appearance.scale.label") { Value = F("Appearance.FontScale", _fontScale.ToString("0.0", NextLocalization.Culture)) },
                        new Slider("native.settings.appearance.scale") { Title = T("Appearance.FontScale"), Minimum = 0.8, Maximum = 1.6, Step = 0.1, Value = _fontScale, Changed = value => _fontScale = Math.Round(value, 1) },
                        new Picker("native.settings.appearance.scheme")
                        {
                            Title = T("Appearance.Scheme"),
                            Style = "segmented",
                            Options = [new PickerOption { Value = "system", Title = T("Appearance.System") }, new PickerOption { Value = "light", Title = T("Appearance.Light") }, new PickerOption { Value = "dark", Title = T("Appearance.Dark") }],
                            Selection = _colorScheme,
                            Changed = value => _colorScheme = value,
                        },
                        new Caption("native.settings.appearance.environment") { Value = F("Appearance.Environment", _systemTypeSize, size, _width) },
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
                        new Caption("native.settings.appearance.sizes") { Value = $"title {title.Size:0.0} · body {body.Size:0.0} · caption {caption.Size:0.0}" },
                    ],
                },
            ],
        };
    }

    private static StyledText Role(string key, string text, SourceStyle.Resolved style) => new(key)
    {
        Value = text,
        Size = style.Size,
        Weight = style.Weight,
        LineHeight = style.LineHeight,
        ColorLight = style.Light,
        ColorDark = style.Dark,
    };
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
