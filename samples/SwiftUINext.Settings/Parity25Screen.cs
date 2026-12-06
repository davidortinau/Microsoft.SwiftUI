using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p25tabs: R3-2. The SentenceStudio phone shell (NextAppComponent.Shell): tab bar only,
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
    private string _last;

    public Parity25Screen()
    {
        _tab = "settings";
        _column = "sidebar";
        _page = "";
        _pushed = false;
        _last = "none";
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P25 {value}");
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
            new Tab("study")
            {
                Title = "Study", Symbol = "graduationcap",
                Children =
                [
                    new NavigationStack("native.p25.study.stack")
                    {
                        Children = [StudyPage()],
                        Path = _pushed ? [PushedPage()] : [],
                        PathChanged = count => SetState(() => { if (count == 0) _pushed = false; Log("path:" + count); }),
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
                    new Section("native.p25.sidebar.status") { Children = [new Caption("native.p25.status") { Value = $"last={_last}" }] },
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
                            new Caption("native.p25.detail.status") { Value = $"page={_page}" },
                            .. Enumerable.Range(1, 30).Select(i => (Element)new Text("native.p25.detail.p" + i) { Value = $"Detail line {i}" }),
                        ],
                    },
                ],
            },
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
                Style = "bordered",
                Action = () => SetState(() => { _pushed = true; Log("open:pushed"); }),
                Children = [new Text("native.p25.study.open.title") { Value = "Open" }],
            },
        ],
    };

    private Element PushedPage() => new Scroll("native.p25.pushed")
    {
        Title = "Pushed",
        TitleDisplayMode = "inline",
        Children =
        [
            new Caption("native.p25.pushed.status") { Value = "pushed" },
            .. Enumerable.Range(1, 40).Select(i => (Element)new Text("native.p25.pushed.p" + i) { Value = $"Pushed paragraph {i}. 오늘은 날씨가 좋아서 공원에 갔어요." }),
        ],
    };
}
