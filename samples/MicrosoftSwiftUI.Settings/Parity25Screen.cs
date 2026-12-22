using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p25tabs: R3-2. The SentenceStudio phone shell (SwiftUIAppComponent.Shell): tab bar only,
// a controlled selection and minimize on scroll down. Settings is a SplitView (collapsed on iPhone)
// with a long sidebar list; a row opens its page through PreferredCompactColumn. Study is a
// NavigationStack with a long page and a pushed page that keeps the tab bar. The detail and pushed
// pages are long too: R8-2, a bar minimized on those pages stays minimized after Back.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity25Screen : Component
{
    private string _tab;
    private string _column;
    private string _page;
    private bool _pushed;
    private bool _hiddenPushed;
    private int _libraryLevels;
    private string? _libraryReported;
    private string _last;
    private string _trail;

    public Parity25Screen()
    {
        _tab = "settings";
        _column = "sidebar";
        _page = "";
        _pushed = false;
        _hiddenPushed = false;
        _libraryLevels = 0;
        _libraryReported = null;
        _last = "none";
        _trail = "";
    }

    private void Log(string value)
    {
        _last = value;
        _trail = (_trail + " " + value).Trim();
        Console.WriteLine($"MSUI_P25 {value}");
    }

    protected override Element Body() => new Tabs("native.p25.tabs")
    {
        Selection = _tab,
        Style = "tabBarOnly",
        MinimizeBehavior = "onScrollDown",
        Changed = tab => SetState(() => { _tab = tab; Log("tab:" + tab); }),
        Children =
        [
            new Tab("settings")
            {
                Title = "Settings", Symbol = "gearshape",
                Children = [SettingsSplit()],
            },
            new Tab("library")
            {
                Title = "Library", Symbol = "books.vertical",
                Children = [LibrarySplit()],
            },
            new Tab("study")
            {
                Title = "Study", Symbol = "graduationcap",
                Children =
                [
                    new NavigationStack("native.p25.study.stack")
                    {
                        Children = [StudyPage()],
                        Path = _pushed ? [PushedPage()] : _hiddenPushed ? [HiddenPage()] : [],
                        PathChanged = count => SetState(() => { if (count == 0) { _pushed = false; _hiddenPushed = false; } Log("path:" + count); }),
                    },
                ],
            },
        ],
    };

    private SplitView SettingsSplit() => new("native.p25.split")
    {
        Style = "balanced",
        SidebarToggleHidden = true,
        ColumnVisibility = "all",
        PreferredCompactColumn = _column,
        CompactColumnChanged = column => SetState(() =>
        {
            _column = column;
            if (column == "sidebar") _page = "";
            Log("column:" + column);
        }),
        Children =
        [
            new Form("native.p25.sidebar")
            {
                Title = "Settings",
                Children =
                [
                    new Section("native.p25.sidebar.status") { Children = [new Text("native.p25.status") { Value = $"last={_last}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] },
                    new Section("native.p25.sidebar.rows")
                    {
                        Children = Enumerable.Range(1, 24).Select(i => (Element)Row("native.p25.row." + i, $"Setting {i}", "page" + i)).ToArray(),
                    },
                ],
            },
            new Form("native.p25.detail")
            {
                Title = _page.Length == 0 ? "Detail" : _page,
                TitleDisplayMode = "inline",
                Children =
                [
                    new Section("native.p25.detail.body")
                    {
                        Children =
                        [
                            new Text("native.p25.detail.status") { Value = $"page={_page}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                            .. Enumerable.Range(1, 30).Select(i => (Element)new Text("native.p25.detail.p" + i) { Value = $"Detail line {i}" }),
                        ],
                    },
                ],
            },
        ],
    };

    // R8-2 (the SentenceStudio phone path, SwiftUIAppComponent Library split): Library > Vocabulary >
    // word > Back. A three-column SplitView collapsed on iPhone, with TabBarHiddenOnlyInCompactWidth.
    // The content column is Sheet(Toolbar(Form)) with a long word list; the word page in the detail
    // column is a Form with TabBarHidden in the page Toolbar and the outer Sam Toolbar. Back comes
    // as CompactColumnChanged: the app holds the reported column for one update
    // (SwiftUISplitLayout.LevelsKeptForCompactColumn and CompactColumn).
    private SplitView LibrarySplit() => new("native.p25.library.split")
    {
        ColumnVisibility = _libraryLevels == 0 ? "all" : "doubleColumn",
        PreferredCompactColumn = _libraryReported
            ?? (_libraryLevels == 0 ? "sidebar" : _libraryLevels == 1 ? "content" : "detail"),
        SidebarToggleHidden = _libraryLevels == 0,
        TabBarHiddenOnlyInCompactWidth = true,
        CompactColumnChanged = column =>
        {
            var keep = column == "sidebar" ? 0 : column == "content" ? Math.Min(_libraryLevels, 1) : _libraryLevels;
            SetState(() => { _libraryLevels = keep; _libraryReported = column; Log("library:" + column); });
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() => _libraryReported = null));
        },
        Children =
        [
            new Form("native.p25.library.list")
            {
                Title = "Library",
                TitleDisplayMode = "inline",
                Children =
                [
                    new Section("native.p25.library.rows")
                    {
                        Children =
                        [
                            new Button("native.p25.library.vocabulary")
                            {
                                Action = () => SetState(() => { _libraryLevels = 1; Log("open:vocabulary"); }),
                                Children = [new Text("native.p25.library.vocabulary.title") { Value = "Vocabulary" }],
                            }.ButtonStyle(PrimitiveButtonStyle.Plain),
                        ],
                    },
                ],
            },
            _libraryLevels >= 1 ? VocabularyList() : new Text("native.p25.library.choose") { Value = "Choose a section" },
            _libraryLevels >= 2 ? WordPage() : new Text("native.p25.library.chooseItem") { Value = "Choose an item" },
        ],
    };

    private Element VocabularyList() => new Sheet("native.p25.vocab.sheet")
    {
        Children =
        [
            new Toolbar("native.p25.vocab.toolbar")
            {
                Children =
                [
                    new Form("native.p25.vocab.screen")
                    {
                        Title = "Vocabulary",
                        TitleDisplayMode = "inline",
                        Children =
                        [
                            new Section("native.p25.vocab.head") { Children = [new Text("native.p25.trail") { Value = _trail }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] },
                            new Section("native.p25.vocab.words")
                            {
                                Children = Enumerable.Range(1, 40).Select(i => (Element)new Button("native.p25.vocab.word." + i)
                                {
                                    Action = () => SetState(() => { _libraryLevels = 2; Log("open:word" + i); }),
                                    Children = [new Text("native.p25.vocab.word." + i + ".title") { Value = $"단어 {i}" }],
                                }.ButtonStyle(PrimitiveButtonStyle.Plain)).ToArray(),
                            },
                        ],
                    },
                    BarItem("native.p25.vocab.add", "plus", "Add"),
                ],
            },
        ],
    };

    private Element WordPage() => new Toolbar("native.p25.word.sam")
    {
        ItemsFollowContent = true,
        Children =
        [
            new Toolbar("native.p25.word.toolbar")
            {
                Children =
                [
                    new Form("native.p25.word")
                    {
                        Title = "Edit Vocabulary Word",
                        TitleDisplayMode = "inline",
                        TabBarHidden = true,
                        Children = [new Section("native.p25.word.body") { Children = [new Text("native.p25.word.status") { Value = "word" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary), new Text("native.p25.word.trail") { Value = _trail }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
                    },
                    BarItem("native.p25.word.delete", "trash", "Delete"),
                ],
            },
            BarItem("native.p25.word.ask", "bubble.left.and.bubble.right", "Ask"),
        ],
    };

    private Button Row(string key, string title, string page) => new(key)
    {
        Action = () => SetState(() => { _page = page; _column = "detail"; Log("open:" + page); }),
        Children = [new HStack(key + ".row") { Children = [new Text(key + ".title") { Value = title }, new Spacer(key + ".spacer"), new Symbol(key + ".chevron") { Name = "chevron.right" }] }],
    };

    private Element StudyPage() => new Scroll("native.p25.study")
    {
        Title = "Study",
        TitleDisplayMode = "inline",
        Children =
        [
            .. Enumerable.Range(1, 40).Select(i => (Element)new Text("native.p25.study.p" + i) { Value = $"Paragraph {i}. 오늘은 날씨가 좋아서 공원에 갔어요." }),
            new Button("native.p25.study.open")
            {
                Action = () => SetState(() => { _pushed = true; Log("open:pushed"); }),
                Children = [new Text("native.p25.study.open.title") { Value = "Open" }],
            }.ButtonStyle(PrimitiveButtonStyle.Bordered),
            new Button("native.p25.study.openHidden")
            {
                Action = () => SetState(() => { _hiddenPushed = true; Log("open:hidden"); }),
                Children = [new Text("native.p25.study.openHidden.title") { Value = "Open editor" }],
            }.ButtonStyle(PrimitiveButtonStyle.Bordered),
        ],
    };

    // R8-2 (app path): the Vocabulary word editor hides the tab bar, and an outer Toolbar wraps it.
    // R8-11: the outer Toolbar (the app's Sam entry) wraps a page with its own toolbar items;
    // the outer item follows the page items, as the released 0.1.x app shows it.
    private Element HiddenPage() => new Toolbar("native.p25.hidden.toolbar")
    {
        ItemsFollowContent = true,
        Children =
        [
            new Toolbar("native.p25.hidden.pageToolbar")
            {
                Children =
                [
                    new Form("native.p25.hidden")
                    {
                        Title = "Editor",
                        TitleDisplayMode = "inline",
                        TabBarHidden = true,
                        Children = [new Section("native.p25.hidden.body") { Children = [new Text("native.p25.hidden.status") { Value = "hidden" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
                    },
                    BarItem("native.p25.hidden.delete", "trash", "Delete"),
                    BarItem("native.p25.hidden.save", "checkmark", "Save"),
                ],
            },
            BarItem("native.p25.hidden.ask", "bubble.left.and.bubble.right", "Ask", badge: 3),
        ],
    };

    private ToolbarItem BarItem(string key, string symbol, string text, int badge = 0) => new(key + ".item")
    {
        // Badge is always applied, so a count that crosses 0 changes the badge and not the button.
        Children = [new Button(key) { Title = text, SystemImage = symbol, Action = () => Log("bar:" + text) }.LabelStyle(LabelStyle.IconOnly).Badge(badge)],
    };

    private Element PushedPage() => new Scroll("native.p25.pushed")
    {
        Title = "Pushed",
        TitleDisplayMode = "inline",
        Children =
        [
            new Text("native.p25.pushed.status") { Value = "pushed" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            .. Enumerable.Range(1, 40).Select(i => (Element)new Text("native.p25.pushed.p" + i) { Value = $"Pushed paragraph {i}. 오늘은 날씨가 좋아서 공원에 갔어요." }),
        ],
    };
}
