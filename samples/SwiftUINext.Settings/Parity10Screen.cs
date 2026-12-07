using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .10 SentenceStudio parity items: a plain list Form (circle swipe buttons with captions),
// swipe action label and id, a toast with a kind label and close button in the safe area, search
// in the bottom bar that keeps the navigation bar, Return that dismisses the keyboard, and a
// TextEditor with its own label, no background, and scroll above the keyboard.
// Launch with -NextScreen p10. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity10Screen : Component
{
    private string _search;
    private string _mode;
    private string[] _deleted;
    private string _last;
    private string _name;
    private string _email;
    private string _story;
    private bool _toast;
    private string _tab;
    private string _target;
    private double _request;
    private string _word;
    private bool _detail;
    private string _answer;
    private bool _hosted;
    private readonly HostedDetail _hostedDetail;

    public Parity10Screen()
    {
        _search = "";
        _mode = "focus";
        _deleted = [];
        _last = "none";
        _name = "";
        _email = "";
        _story = "";
        _tab = "native.p10.tab.pairs";
        _target = "";
        _request = 0;
        _word = "none";
        _answer = "";
        _hosted = false;
        _hostedDetail = new HostedDetail();
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P10 {value}");
    }

    private static readonly (string Id, string Label)[] Pairs =
    [
        ("p1", "남자 vs 여자"),
        ("p2", "달 vs 딸"),
        ("p3", "불 vs 풀"),
    ];

    protected override Element Body() => new Tabs("native.p10.tabs")
    {
        // The SentenceStudio shell (NextAppComponent.Shell): tab bar only, a controlled selection,
        // and minimize on scroll down.
        Selection = _tab,
        Style = "tabBarOnly",
        MinimizeBehavior = "onScrollDown",
        Changed = tab => SetState(() => { _tab = tab; Log("tab:" + tab); }),
        Children =
        [
            new Tab("native.p10.tab.pairs")
            {
                Title = "Library", Symbol = "books.vertical",
                Children = [new NavigationStack("native.p10.stack") { Children = [PairsPage()] }],
            },
            new Tab("native.p10.tab.reading")
            {
                Title = "Reading", Symbol = "book",
                Children =
                [
                    new NavigationStack("native.p10.reading.stack")
                    {
                        Children = [ReadingPage()],
                        // SentenceStudio StudyStack: one pushed page, either inline or in a ComponentHost.
                        Path = _detail ? [DetailPage()] : _hosted ? [new ComponentHost("native.p10.hosted.host", _hostedDetail)] : [],
                        PathChanged = count => SetState(() =>
                        {
                            if (count == 0) { _detail = false; _hosted = false; }
                            Log("path:" + count);
                        }),
                    },
                ],
            },
            new Tab("native.p10.tab.account")
            {
                Title = "Account", Symbol = "person",
                Children = [new NavigationStack("native.p10.account.stack") { Children = [AccountPage()] }],
            },
        ],
    };

    private Element PairsPage()
    {
        var visible = Pairs.Where(p => !_deleted.Contains(p.Id) && (_search.Length == 0 || p.Label.Contains(_search))).ToArray();
        var form = new Form("native.p10.form")
        {
            Title = "Minimal Pairs",
            TitleDisplayMode = "inline",
            NavigationSubtitle = $"{visible.Length} pair(s)",
            ListStyle = "plain",
            SectionSpacing = 4,
            RowInsetLeading = 32,
            RowInsetTop = 6,
            RowInsetBottom = 6,
            SearchEnabled = true,
            SearchText = _search,
            SearchPrompt = "Search pairs",
            SearchPlacement = "bottomBar",
            SearchKeepsToolbar = true,
            SearchChanged = v => SetState(() => { _search = v; Log("search:" + v); }),
            Children =
            [
                new Section("native.p10.tools")
                {
                    Children =
                    [
                        new Picker("native.p10.mode")
                        {
                            Title = "Mode",
                            Style = "segmented",
                            Options = [new PickerOption { Value = "focus", Title = "Focus" }, new PickerOption { Value = "mixed", Title = "Mixed" }],
                            Selection = _mode,
                            Changed = v => SetState(() => { _mode = v; Log("mode:" + v); }),
                        },
                        new Text("native.p10.status") { Value = $"last={_last} count={visible.Length}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    ],
                },
                new Section("native.p10.pairs")
                {
                    Children =
                    [
                        .. visible.Select(p => (Element)new Button("native.p10.pair." + p.Id)
                        {
                            AccessibilityText = p.Label,
                            Action = () => SetState(() => Log("open:" + p.Id)),
                            // Two lines, as the SentenceStudio PairRow: the pair and its contrast.
                            Children =
                            [
                                new VStack("native.p10.pair.lines." + p.Id)
                                {
                                    Alignment = HorizontalAlignment.Leading,
                                    Spacing = 4,
                                    Children =
                                    [
                                        new Text("native.p10.pair.text." + p.Id) { Value = p.Label },
                                        new Text("native.p10.pair.contrast." + p.Id) { Value = "Initial consonant" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                                    ],
                                },
                            ],
                        }
                        .ButtonStyle(PrimitiveButtonStyle.Plain)
                        // As in Swift, .swipeActions comes after .buttonStyle(.plain): the plain
                        // style then does not reach the action buttons.
                        .SwipeActions(
                            new Button("native.p10.pair." + p.Id + ".delete")
                            {
                                Title = "Delete",
                                SystemImage = "trash",
                                AccessibilityText = "Delete " + p.Label,
                                Action = () => SetState(() =>
                                {
                                    _deleted = [.. _deleted, p.Id];
                                    _toast = true;
                                    Log($"swipe:{p.Id}:delete");
                                }),
                            }.Tint(Color.FromHex("#DC3545")))),
                    ],
                },
            ],
        };
        return new Toast("native.p10.toast")
        {
            Message = "Pair deleted.",
            Symbol = "checkmark.circle.fill",
            KindLabel = "Success",
            CloseLabel = "Close",
            CloseIdentifier = "native.p10.toast.close",
            CornerRadius = 8,
            Placement = "inset",
            Edge = "top",
            Duration = 0,
            IsPresented = _toast,
            BackgroundLight = "#D1E7DD",
            BackgroundDark = "#051B11",
            ForegroundLight = "#0F5132",
            ForegroundDark = "#75B798",
            Dismissed = reason => SetState(() => { _toast = false; Log("toast:" + reason); }),
            Children = [form],
        };
    }

    // ReadingScreen.cs: underlined vocabulary words with a double-tap action, a divider, and
    // ScrollTo(anchor, Center) from a jump button. The request number repeats a jump to the same target.
    private Element ReadingPage() => new Scroll("native.p10.reading")
    {
        Title = "Reading",
        TitleDisplayMode = "inline",
        ScrollTarget = _target,
        ScrollRequest = _request,
        ScrollAnchor = "center",
        Children =
        [
            new Text("native.p10.reading.status") { Value = $"word={_word} target={_target}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            new HStack("native.p10.reading.jumps")
            {
                Children =
                [
                    new Button("native.p10.reading.jump") { Action = () => SetState(() => { _target = "native.p10.reading.p30"; _request++; Log("jump:30"); }), Children = [new Text("native.p10.reading.jump.title") { Value = "Jump to 30" }] }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                    new Button("native.p10.reading.open")
                    {
                        Action = () => SetState(() => { _detail = true; Log("open:detail"); }),
                        Children = [new Text("native.p10.reading.open.title") { Value = "Open" }],
                    }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                    new Button("native.p10.reading.hosted")
                    {
                        Action = () => SetState(() => { _hosted = true; Log("open:hosted"); }),
                        Children = [new Text("native.p10.reading.hosted.title") { Value = "Hosted" }],
                    }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                    new Button("native.p10.reading.word")
                    {
                        AccessibilityText = "사과",
                        DoubleTapEnabled = true,
                        DoubleTapActionName = "Look up word",
                        DoubleTapped = key => SetState(() => { _word = "사과"; Log("doubletap:" + key); }),
                        Action = () => SetState(() => Log("tap:word")),
                        Children = [new Text("native.p10.reading.word.text") { Value = "사과" }.Underline().ForegroundStyle(Color.Dynamic(Color.FromHex("#0D6EFD"), Color.FromHex("#6EA8FE")))],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain),
                ],
            },
            new Divider("native.p10.reading.divider") { ColorLight = "#0D6EFD", ColorDark = "#6EA8FE" },
            .. Enumerable.Range(1, 40).Select(i => (Element)new Text("native.p10.reading.p" + i) { Value = $"Paragraph {i}. 오늘은 날씨가 좋아서 공원에 갔어요." }),
            new Button("native.p10.reading.top") { Action = () => SetState(() => { _target = "native.p10.reading.status"; _request++; Log("jump:top"); }), Children = [new Text("native.p10.reading.top.title") { Value = "Back to top" }] }.ButtonStyle(PrimitiveButtonStyle.Bordered),
            new Button("native.p10.reading.hostedBottom") { Action = () => SetState(() => { _hosted = true; Log("open:hosted"); }), Children = [new Text("native.p10.reading.hostedBottom.title") { Value = "Hosted (bottom)" }] }.ButtonStyle(PrimitiveButtonStyle.Bordered),
        ],
    };

    // SceneComponent: a pushed activity page without the tab bar, a Grade row with a spinner,
    // a rounded-rectangle Choose Photo button and Return that grades. A tap outside the field
    // does not close the keyboard, as in plain SwiftUI (.35: no added keyboard tap recognizer).
    private Element DetailPage() => new Scroll("native.p10.detail")
    {
        Title = "Scene",
        TitleDisplayMode = "inline",
        TabBarHidden = true,
        Children =
        [
            new Text("native.p10.detail.status") { Value = $"last={_last}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            new TextField("native.p10.detail.answer")
            {
                Placeholder = "Describe the scene",
                Value = _answer,
                SubmitBehavior = "dismiss",
                Changed = v => _answer = v,
                Submitted = v => SetState(() => Log("grade:" + v)),
            },
            new HStack("native.p10.detail.grade.row")
            {
                Children =
                [
                    new Progress("native.p10.detail.spinner"),
                    new Text("native.p10.detail.grade.text") { Value = "Grading" },
                ],
            },
            new PhotosPicker("native.p10.detail.photo")
            {
                Title = "Choose Photo",
                Symbol = "photo.badge.plus",
                Style = "bordered",
                BorderRadius = 8,
                Cancelled = _ => { },
            },
            .. Enumerable.Range(1, 6).Select(i => (Element)new Text("native.p10.detail.line." + i) { Value = $"Scene line {i}" }),
        ],
    };

    private Element AccountPage() => new Form("native.p10.account")
    {
        Title = "Register",
        TitleDisplayMode = "inline",
        Children =
        [
            new Section("native.p10.account.fields")
            {
                Children =
                [
                    new Text("native.p10.account.status") { Value = $"last={_last} story={_story.Length}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new TextField("native.p10.name")
                    {
                        Placeholder = "Name", Value = _name, SubmitBehavior = "dismiss", TextAlignment = "trailing",
                        Changed = v => _name = v,
                        Submitted = v => SetState(() => Log("submit:name")),
                    },
                    new TextField("native.p10.email")
                    {
                        Placeholder = "Email", Value = _email, SubmitBehavior = "dismiss", TextAlignment = "trailing",
                        Changed = v => _email = v,
                        Submitted = v => SetState(() => Log("submit:email")),
                    },
                ],
            },
            new Section("native.p10.spacer.section")
            {
                Children =
                [
                    .. Enumerable.Range(1, 8).Select(i => (Element)new Text("native.p10.filler." + i) { Value = $"Detail line {i}" }),
                ],
            },
            new Section("native.p10.story.section")
            {
                Title = "Mnemonic",
                Children =
                [
                    new TextEditor("native.p10.story")
                    {
                        AccessibilityText = "Mnemonic story",
                        HidesBackground = true,
                        MinHeight = 160,
                        Value = _story,
                        Changed = v => _story = v,
                    },
                ],
            },
        ],
    };

    // A pushed page in its own component, as SentenceStudio pushes activity pages through ComponentHost.
    private sealed class HostedDetail : Component
    {
        protected override Element Body() => new Scroll("native.p10.hosted")
        {
            Title = "Activity",
            TitleDisplayMode = "inline",
            TabBarHidden = true,
            Children = [.. Enumerable.Range(1, 30).Select(i => (Element)new Text("native.p10.hosted.line." + i) { Value = $"Activity line {i}" })],
        };
    }
}
