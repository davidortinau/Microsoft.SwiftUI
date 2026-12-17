using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p38hang: the SentenceStudio choose-own dashboard tree (Quiz session hang H1). The
// plain SwiftUI probe app (PlainProbe, -Probe hanglazy / hangvstack) has the same views in Swift.
// -SwiftUIScreen p38grid: the VGrid default cell alignment (G1, PlainProbe -Probe gridalign).
internal sealed class Parity38Screen : Component
{
    private readonly string _mode;
    private bool _busy;
    private bool _showAll;
    private string? _pushed;

    public Parity38Screen(string mode) => _mode = mode;

    private static readonly string[] Titles =
    [
        "Conversation", "Describe a Scene", "Translate", "Cloze", "Writing", "Diary",
        "Reading", "Vocabulary Quiz", "Vocabulary Matching", "Shadowing", "How Do You Say",
        "Minimal Pairs", "Word Association", "Number Drill",
    ];

    private static readonly Color CardFill = Color.FromRgb(0.92, 0.92, 0.92);

    protected override Element Body() => _mode switch
    {
        "grid" => Grid(),
        "tab" => TabHang(),
        "bright" => Bright(),
        "hstack" => HStackSpacer(),
        "symbol" => SymbolScale(),
        "labelframe" => LabelFrame(),
        "lpstate" => PriorityState(),
        "symfont" => SymbolFont(),
        _ when _mode.StartsWith("formtap-", StringComparison.Ordinal) => FormTap(_mode[8..]),
        _ => Hang(),
    };

    private readonly Parity38Activity _activity = new();
    private bool _open;

    // -SwiftUIScreen p38tab: the app shell around the tile tap. Tabs with minimize on scroll down, the
    // Study NavigationStack, and a ComponentHost activity page that loads in a Scroll that hides the
    // tab bar and then becomes a bounded board page (VocabularyMatchingComponent).
    private Element TabHang() => new Tabs("native.p38.tabs")
    {
        Style = "tabBarOnly",
        MinimizeBehavior = "onScrollDown",
        Children =
        [
            new Tab("native.p38.tab.study")
            {
                Title = "Study", Symbol = "graduationcap",
                Children =
                [
                    new NavigationStack("native.p38.tab.stack")
                    {
                        Children = [new Scroll("native.p38.scroll")
                        {
                            Title = "Study",
                            TitleDisplayMode = "inline",
                            Spacing = 24,
                            Padding = 16,
                            Children = [.. Content()],
                        }],
                        Path = _open ? [new ComponentHost("native.p38.activity.host", _activity)] : [],
                        PathChanged = count => SetState(() => { if (count == 0) _open = false; }),
                    },
                ],
            },
            new Tab("native.p38.tab.other")
            {
                Title = "Other", Symbol = "person",
                Children = [new Text("native.p38.other") { Value = "Other" }],
            },
        ],
    };

    private static Element Card(string key, Element[] children) => new VStack(key)
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 8,
        Children = children,
    }.Padding(16).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
        .Background(Shape.RoundedRectangle(16).Fill(CardFill));

    private void Launch(string title)
    {
        if (_mode == "tab")
        {
            _busy = true;
            _ = Task.Run(async () =>
            {
                await Task.Delay(300);
                CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() =>
                {
                    _busy = false;
                    _open = true;
                    _activity.Start();
                }));
            });
            return;
        }
        _busy = true;
        _ = Task.Run(async () =>
        {
            await Task.Delay(300);
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() =>
            {
                _pushed = title;
                _busy = false;
            }));
        });
    }

    private Element Hang() => new NavigationStack("native.p38.stack")
    {
        Children =
        [
            new Scroll("native.p38.scroll")
            {
                Title = "Study",
                TitleDisplayMode = "inline",
                Spacing = 24,
                Padding = 16,
                Children = [.. Content()],
            },
        ],
        Path = _pushed is { } p ? [new Text("h.pushed") { Value = "Pushed " + p }.NavigationTitle(p)] : [],
        PathChanged = count => SetState(() => { if (count == 0) _pushed = null; }),
    };

    private IEnumerable<Element> Content()
    {
        yield return new HStack("h.mode")
        {
            Spacing = 0,
            Children =
            [
                new Button("h.mode.today") { Title = "Today" }.ButtonStyle(PrimitiveButtonStyle.Bordered).Frame(maxWidth: double.PositiveInfinity),
                new Button("h.mode.own") { Title = "Choose my own" }.ButtonStyle(PrimitiveButtonStyle.BorderedProminent).Frame(maxWidth: double.PositiveInfinity),
            ],
        };
        yield return Card("h.selectors",
        [
            new Button("h.res") { Title = "Learning resources (2)" }.ButtonStyle(PrimitiveButtonStyle.Bordered).Frame(maxWidth: double.PositiveInfinity),
            new Text("h.res.sel") { Value = "Korean basics, Travel phrases" }.Font(Font.Footnote),
            new Button("h.skill") { Title = "Skill profile" }.ButtonStyle(PrimitiveButtonStyle.Bordered).Frame(maxWidth: double.PositiveInfinity),
            new Text("h.skill.sel") { Value = "Conversation" }.Font(Font.Footnote),
        ]);
        yield return new Text("h.activities") { Value = "Activities" }.Font(Font.Title2).Bold();
        yield return new Button("h.toggle") { Title = _showAll ? "Show Less" : "See All", Action = () => _showAll = !_showAll }
            .ButtonStyle(PrimitiveButtonStyle.Bordered);
        var visible = _showAll ? Titles : Titles[..6];
        yield return new VGrid("h.grid")
        {
            Columns = 2,
            Spacing = 8,
            RowSpacing = 8,
            Children = [.. visible.Select((title, i) => (Element)new Button($"h.tile.{i}")
            {
                Action = () => Launch(title),
                Children =
                [
                    Card($"h.tile.{i}.card",
                    [
                        new Symbol($"h.tile.{i}.symbol") { Name = "star.fill" }.ImageScale(ImageScale.Large),
                        new Text($"h.tile.{i}.title") { Value = title }.Font(Font.Title3).FontWeight(FontWeight.Semibold),
                    ]).Frame(maxWidth: double.PositiveInfinity, minHeight: 44, alignment: Alignment.Leading),
                ],
            }.ButtonStyle(PrimitiveButtonStyle.Plain).Disabled(_busy))],
        };
        yield return new Text("h.vocab") { Value = "Vocabulary" }.Font(Font.Title2).Bold();
        yield return new VGrid("h.stats")
        {
            Columns = 2,
            Spacing = 8,
            RowSpacing = 8,
            Children = [.. Enumerable.Range(0, 4).Select(i => Card($"h.stat.{i}",
            [
                new Text($"h.stat.{i}.v") { Value = $"{i * 17}" }.Font(Font.Title).Bold(),
                new Text($"h.stat.{i}.t") { Value = $"Stat {i}" }.Font(Font.Footnote),
            ]))],
        };
        yield return new VGrid("h.levels")
        {
            Columns = 3,
            Spacing = 8,
            RowSpacing = 8,
            Children = [.. Enumerable.Range(0, 6).Select(i => Card($"h.level.{i}",
            [
                new Text($"h.level.{i}.v") { Value = $"{i * 3}" }.Font(Font.Title3).Bold(),
                new Text($"h.level.{i}.t") { Value = $"Level {i}" }.Font(Font.Caption),
            ]))],
        };
        yield return Card("h.summary",
        [
            new Text("h.summary.t") { Value = "Summary" }.Font(Font.Headline),
            new Text("h.summary.b") { Value = "You have 42 words due today and 7 new words." },
        ]);
        if (_busy)
        {
            yield return new Progress("h.busy.spinner") { Title = "Loading" };
            yield return new Text("h.busy") { Value = "Loading" }.Font(Font.Footnote);
        }
    }

    private static Element Grid() => new VStack("native.p38.grid")
    {
        Spacing = 0,
        Children =
        [
            new VGrid("g.grid")
            {
                Columns = 2,
                Children =
                [
                    new Text("g.a") { Value = " " }.Frame(width: 40, height: 40).Background(Color.FromRgb(1, 0, 0)),
                    new Text("g.b") { Value = " " }.Frame(width: 40, height: 40).Background(Color.FromRgb(0, 0, 1)),
                ],
            },
            new Spacer("g.spacer"),
        ],
    };

    // P1 (-SwiftUIScreen p38labelframe; plain: PlainProbeTests.test27LabelFrame): a plain Button with an
    // 8 pt dot label. p.a: label .Frame(minHeight: 44) (the SentenceStudio Practice Log day in Microsoft.SwiftUI);
    // p.b: Button .Frame(minHeight: 44) (the released app); p.c: label .Frame(width: 44, height: 44); p.d: no frame (control);
    // p.e: label .Frame(width: 80, height: 80) (larger than the touch tolerance);
    // p.f: p.e with .ContentShape(Shape.Rectangle) after the frame.
    private string _last = "none";
    private int _taps;

    // A LayoutPriority change on a scrolled Scroll (-SwiftUIScreen p38lpstate; plain:
    // PlainProbeTests.test28PriorityState): the view must stay, so the scroll offset stays.
    private bool _high;
    private bool _fixed;
    private bool _nested;

    private Element PriorityState() => new VStack("native.p38.lpstate")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 16,
        Children =
        [
            new Text("lp.value") { Value = (_high ? "p=1" : "p=0") + (_fixed ? " f=1" : " f=0") + (_nested ? " n=1" : " n=0") },
            new Button("lp.toggle") { Title = "Toggle", Action = () => SetState(() => _high = !_high) },
            new Button("lp.fixed") { Title = "Fixed", Action = () => SetState(() => _fixed = !_fixed) },
            new Button("lp.nested") { Title = "Nested", Action = () => SetState(() => _nested = !_nested) },
            new Group("lp.outer")
            {
                FixedWidth = _nested,
                LayoutPriority = _nested ? 1 : 0,
                Children =
                [
                    new Group("lp.inner")
                    {
                        Children =
                        [
            new Scroll("lp.scroll")
            {
                Spacing = 0,
                Padding = 0,
                LayoutPriority = _high ? 1 : 0,
                FixedWidth = _fixed,
                Children = [.. Enumerable.Range(0, 40).Select(i => (Element)new Text($"lp.row.{i}") { Value = $"Row {i}" }.Frame(height: 44))],
            },
                        ],
                    },
                ],
            },
        ],
    }.Padding(20);

    // A tap gesture on a Sign In shaped Form (plain: PlainProbeTests.test30FormTap, FormTapProbe).
    // variant: none | tap (ContentShape + OnTapGesture) | noshape (OnTapGesture only) | tapbl (tap, and a
    // Borderless row button).
    private string _email = "";
    private bool _emailFocused;
    private int _count;
    private string _formLast = "none";

    private Element FormTap(string variant)
    {
        var create = new Button("f.create") { Title = "Create one", Action = () => SetState(() => { _count++; _formLast = "create"; }) };
        Element form = new Form("native.p38.formtap")
        {
            Children =
            [
                new Section("f.s0") { Children = [new Text("f.last") { Value = $"{_formLast} {_count}" }] },
                new Section("f.s1")
                {
                    Children =
                    [
                        new TextField("f.email")
                        {
                            Placeholder = "Email",
                            Value = _email,
                            Focused = _emailFocused,
                            Changed = v => _email = v,
                            FocusChanged = f => SetState(() => _emailFocused = f),
                        },
                    ],
                },
                new Section("f.s2")
                {
                    Children =
                    [
                        new Button("f.signin") { Title = "Sign In", Action = () => SetState(() => { _count++; _formLast = "signin"; }) }
                            .ButtonStyle(PrimitiveButtonStyle.BorderedProminent).Frame(maxWidth: double.PositiveInfinity).ListRowBackground(Color.Clear),
                    ],
                },
                new Section("f.s3") { Children = [variant == "tapbl" ? create.ButtonStyle(PrimitiveButtonStyle.Borderless) : create] },
            ],
        };
        return variant switch
        {
            "tap" or "tapbl" => form.ContentShape(Shape.Rectangle).OnTapGesture(() => SetState(() => _emailFocused = false)),
            "noshape" => form.OnTapGesture(() => SetState(() => _emailFocused = false)),
            _ => form,
        };
    }

    private Element LabelFrame()
    {
        static Element Dot(string key) => new SampleCircle(key) { Diameter = 8, FillLight = "#000000", FillDark = "#FFFFFF" };
        Element Tap(string key, Element label) => new Button(key)
        {
            Action = () => SetState(() => _last = key + " " + ++_taps),
            Children = [label],
        }.ButtonStyle(PrimitiveButtonStyle.Plain);
        return new VStack("native.p38.labelframe")
        {
            Alignment = HorizontalAlignment.Leading,
            Spacing = 16,
            Children =
            [
                new Text("p.last") { Value = _last },
                Tap("p.a", Dot("p.a.dot").Frame(minHeight: 44)),
                Tap("p.b", Dot("p.b.dot")).Frame(minHeight: 44),
                Tap("p.c", Dot("p.c.dot").Frame(width: 44, height: 44)),
                Tap("p.d", Dot("p.d.dot")),
                Tap("p.e", Dot("p.e.dot").Frame(width: 80, height: 80)),
                Tap("p.f", Dot("p.f.dot").Frame(width: 80, height: 80).ContentShape(Shape.Rectangle)),
                new Spacer("p.end"),
            ],
        }.Padding(EdgeSet.Top, 20).Padding(EdgeSet.Leading, 40);
    }

    // S1 (-SwiftUIScreen p38symbol; plain: PlainProbeTests.test26SymbolScale): a Symbol with Size 0 and
    // .ImageScale(Large) in a plain Button, as the SentenceStudio Reading footer.
    private static Element SymbolScale()
    {
        static Element Play(string key, Font? font)
        {
            Element b = new Button(key)
            {
                Children = [new Symbol(key + ".symbol") { Name = "play.fill" }.ImageScale(ImageScale.Large)
                    .Padding(EdgeSet.Vertical, 6).Padding(EdgeSet.Horizontal, 10)],
            }.ButtonStyle(PrimitiveButtonStyle.Plain);
            return font is { } f ? b.Font(f) : b;
        }
        return new VStack("native.p38.symbol")
        {
            Alignment = HorizontalAlignment.Leading,
            Spacing = 16,
            Children =
            [
                Play("s.a", null),
                Play("s.b", Font.System(14)),
                new Button("s.c")
                {
                    Children = [new Symbol("s.c.symbol") { Name = "backward.end.fill" }.ImageScale(ImageScale.Large).Padding(6)],
                }.ButtonStyle(PrimitiveButtonStyle.Plain),
                new Spacer("s.end"),
            ],
        }.Padding(EdgeSet.Top, 20);
    }

    // S2 (-SwiftUIScreen p38symfont; plain: PlainProbeTests.test29SymbolFont): the font of a Symbol with no Size.
    private static Element SymbolFont()
    {
        static Element Plain(string key, Element label) =>
            new Button(key) { Children = [label] }.ButtonStyle(PrimitiveButtonStyle.Plain);
        static Symbol Gear(string key) => new(key) { Name = "gearshape" };
        return new VStack("native.p38.symfont")
        {
            Alignment = HorizontalAlignment.Leading,
            Spacing = 16,
            Children =
            [
                Plain("f.a", Gear("f.a.symbol")),
                Plain("f.b", Gear("f.b.symbol").Font(Font.Title)),
                Plain("f.c", Gear("f.c.symbol").Font(Font.System(30))),
                Plain("f.d", new HStack("f.d.stack") { Children = [new Text("f.d.text") { Value = "Gear" }, Gear("f.d.symbol")] }.Font(Font.Title)),
                Plain("f.e", Gear("f.e.symbol").ImageScale(ImageScale.Large)),
                new Spacer("f.end"),
            ],
        }.Padding(EdgeSet.Top, 20);
    }

    // H3 (-SwiftUIScreen p38hstack; plain: PlainProbeTests.test25HStackSpacer row t0): HStack(Text,
    // Spacer, Circle) with a long Text, as the Quiz choice row before SentenceStudio 9fe94194.
    private static Element HStackSpacer() => new VStack("native.p38.hstack")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 16,
        Children =
        [
            new HStack("hs.row")
            {
                Spacing = 8,
                Children =
                [
                    new Text("hs.t0") { Value = "to be sick or hurt, or tired" }.Font(Font.Title3),
                    new Spacer("hs.gap"),
                    new SampleCircle("hs.mark") { Diameter = 24, FillLight = "#000000", FillDark = "#FFFFFF" },
                ],
            }.Frame(width: 360),
            new HStack("hs.row4")
            {
                Spacing = 8,
                Children =
                [
                    new Text("hs.t4") { Value = "to be sick or hurt, or tired" }.Font(Font.Title3),
                    new Group("hs.group") { Children = [new Spacer("hs.gap4")] },
                    new SampleCircle("hs.mark4") { Diameter = 24, FillLight = "#000000", FillDark = "#FFFFFF" },
                ],
            }.Frame(width: 360),
            new HStack("hs.row5")
            {
                Spacing = 8,
                Children =
                [
                    new Text("hs.t5a") { Value = "to be sick or hurt, or tired" }.Font(Font.Title3),
                    new Group("hs.group5")
                    {
                        Children =
                        [
                            new Text("hs.t5") { Value = "to be sick or hurt, or tired", LayoutPriority = 1 }.Font(Font.Title3),
                            new Spacer("hs.gap5"),
                        ],
                    },
                ],
            }.Frame(width: 360),
            new VStack("hs.row6")
            {
                Spacing = 0,
                Children =
                [
                    new Scroll("hs.t6a") { Spacing = 0, Padding = 0, Children = [new Text("hs.t6at") { Value = "a" }] },
                    new Group("hs.group6")
                    {
                        FixedWidth = true,
                        Children = [new Scroll("hs.t6b") { Spacing = 0, Padding = 0, LayoutPriority = 1, Children = [new Text("hs.t6bt") { Value = "b" }] }],
                    },
                ],
            }.Frame(height: 150),
            new VStack("hs.row7")
            {
                Spacing = 0,
                Children =
                [
                    new Scroll("hs.t7a") { Spacing = 0, Padding = 0, Children = [new Text("hs.t7at") { Value = "a" }] },
                    new Group("hs.group7")
                    {
                        FixedWidth = false,
                        Children = [new Scroll("hs.t7b") { Spacing = 0, Padding = 0, LayoutPriority = 1, Children = [new Text("hs.t7bt") { Value = "b" }] }],
                    },
                ],
            }.Frame(height: 150),
            new Spacer("hs.end"),
        ],
    }.Padding(EdgeSet.Top, 20);

    // B1 (-SwiftUIScreen p38bright; plain: PlainProbeTests.test24Brightness): .brightness(0.08), the
    // released press effect, on a grey and a blue square, next to the same squares without it.
    private static Element Bright()
    {
        Element Square(string key, Color color, double amount) =>
            new Text(key) { Value = " " }.Frame(width: 60, height: 60).Background(color).Brightness(amount);
        var grey = Color.FromRgb(0.5, 0.5, 0.5);
        var blue = Color.FromRgb(0.2, 0.4, 0.8);
        return new VStack("native.p38.bright")
        {
            Spacing = 0,
            Children =
            [
                new HStack("b.row")
                {
                    Spacing = 0,
                    Children = [Square("b.grey", grey, 0), Square("b.grey.b", grey, 0.08), Square("b.blue", blue, 0), Square("b.blue.b", blue, 0.08)],
                },
                new Spacer("b.spacer"),
            ],
        };
    }
}

// The activity page of p38tab: Loading in a Scroll that hides the tab bar (spinner and text,
// centred), then Ready as a bounded titled VStack whose rows share the height (Matching board).
internal sealed class Parity38Activity : Component
{
    private bool _ready;

    internal void Start()
    {
        SetState(() => _ready = false);
        _ = Task.Run(async () =>
        {
            await Task.Delay(500);
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() => _ready = true));
        });
    }

    // The root stays the same Toolbar; its page child changes type (Scroll -> VStack), as in the app.
    protected override Element Body() => new Toolbar("t.toolbar")
    {
        Children =
        [
            _ready ? Board() : Loading(),
            new ToolbarItem("t.new.item")
            {
                Placement = "primaryAction",
                Children = [new Button("t.new") { Title = "New", Action = Start }],
            },
        ],
    };

    private static Element Loading() => new Scroll("t.screen")
    {
        Title = "Matching",
        TitleDisplayMode = "inline",
        TabBarHidden = true,
        Padding = 0,
        Children =
        [
            new VStack("t.content")
            {
                Spacing = 24,
                Alignment = HorizontalAlignment.Center,
                Children =
                [
                    new Progress("t.loading") { Title = "Loading" },
                    new Text("t.loading.text") { Value = "Loading" },
                ],
            }.Padding(16).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Center),
        ],
    };

    private static Element Board() => new VStack("t.screen")
    {
        Spacing = 24,
        Children =
        [
            new Text("t.status") { Value = "0/6" },
            new VStack("t.grid")
            {
                Spacing = 4,
                Children = [.. Enumerable.Range(0, 6).Select(r => (Element)new HStack($"t.row{r}")
                {
                    Spacing = 4,
                    Children = [.. Enumerable.Range(0, 2).Select(c => (Element)new Button($"t.tile.{r}.{c}")
                    {
                        Title = $"word {r}{c}",
                    }.Frame(maxWidth: double.PositiveInfinity, minHeight: 44, maxHeight: double.PositiveInfinity))],
                }.Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity))],
            }.Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity),
        ],
    }.Padding(16).Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity)
        .NavigationTitle("Matching").ToolbarTitleDisplayMode(ToolbarTitleDisplayMode.Inline)
        .AccessibilityElement(AccessibilityChildBehavior.Contain).AccessibilityIdentifier("t.screen");
}
