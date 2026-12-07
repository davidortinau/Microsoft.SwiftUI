using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p28ids / p28split: container identifiers (.35).
// p28ids copies the SentenceStudio app root (a VStack named native.app.root) and a source page
// whose scrolled content has its own identifier (*.scroll.content, F-15). p28split copies the
// Settings split view (native.settings.split) with a two-line Profile row in the sidebar. A stack
// without Identifier is the control: its key does not show in the tree.
// The identified HStack and Scroll content each hold a button: the container modifiers keep the
// buttons' own hit testing (plain SwiftUI probe: same frames and taps with and without them).
// p28toolbar copies a source page with a plain text toolbar button (SentenceStudio
// LearningResourceView.cs:212) under a red theme tint in dark mode (R8-14). Next draws it as plain
// SwiftUI does on iOS 27 (the plain probe: Save red=1157 white=0): the text bar button, the symbol
// bar button and the in-page button use the tint, and a bar button with its own tint (green) keeps it.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity28Screen : Component
{
    private readonly string _mode;
    private string _last;

    public Parity28Screen(string mode)
    {
        _mode = mode;
        _last = "none";
    }

    protected override Element Body() => _mode switch
    {
        "split" => Split(),
        "toolbar" => ToolbarPage(),
        _ => Ids(),
    };

    private void Tap(string name)
    {
        Console.WriteLine($"NEXT_P28 {name}");
        SetState(() => _last = name);
    }

    private Element ToolbarPage() => new Theme("native.p28.theme")
    {
        ColorScheme = "dark",
        TintLight = "#FF0000",
        TintDark = "#FF0000",
        Children =
        [
            new NavigationStack("native.p28.bar.stack")
            {
                Children =
                [
                    new Toolbar("native.p28.bar.toolbar")
                    {
                        Children =
                        [
                            new Form("native.p28.bar.page")
                            {
                                Title = "Add Resource",
                                TitleDisplayMode = "inline",
                                Children =
                                [
                                    new Section("native.p28.bar.body")
                                    {
                                        Children =
                                        [
                                            new Button("native.p28.bar.inpage") { Title = "In page", Action = () => Tap("inpage") },
                                            new Text("native.p28.bar.last") { Value = "last=" + _last }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                                        ],
                                    },
                                ],
                            },
                            new ToolbarItem("native.p28.bar.save.item")
                            {
                                Children = [new Button("native.p28.bar.save") { Title = "Save", Action = () => Tap("save") }],
                            },
                            new ToolbarItem("native.p28.bar.tinted.item")
                            {
                                Children = [new Button("native.p28.bar.tinted") { Title = "Go", Action = () => Tap("tinted") }.Tint(Color.FromHex("#00FF00"))],
                            },
                            new ToolbarItem("native.p28.bar.add.item")
                            {
                                Children = [new Button("native.p28.bar.add") { SystemImage = "plus", Title = "Add", Action = () => Tap("add") }.LabelStyle(LabelStyle.IconOnly)],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private Element Ids() => new VStack("native.p28.root")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Identifier = "native.p28.root",
        Children =
        [
            new HStack("native.p28.row")
            {
                Identifier = "native.p28.row",
                Children =
                [
                    new Text("native.p28.row.a") { Value = "Left" },
                    new Text("native.p28.row.b") { Value = "Right" },
                    new Button("native.p28.row.button") { Title = "Row button", Action = () => Tap("row") },
                ],
            },
            new VStack("native.p28.plain")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 4,
                Children = [new Text("native.p28.plain.text") { Value = "No identifier" }],
            },
            new Scroll("native.p28.scroll")
            {
                ContentIdentifier = "native.p28.scroll.content",
                Children =
                [
                    new Text("native.p28.item0") { Value = "First item" },
                    new Text("native.p28.item1") { Value = "Second item" },
                    new Button("native.p28.content.button") { Title = "Content button", Action = () => Tap("content") },
                    new Text("native.p28.ids.last") { Value = "last=" + _last }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                ],
            },
        ],
    };

    private static Element Split() => new SplitView("native.p28.split")
    {
        Identifier = "native.p28.split",
        ColumnVisibility = "all",
        Children =
        [
            new Form("native.p28.sidebar")
            {
                Title = "Settings",
                Children =
                [
                    new Section("native.p28.profile.section") { Children = [ProfileRow("native.p28.profile")] },
                ],
            },
            new NavigationStack("native.p28.detail.stack")
            {
                Children = [new Text("native.p28.detail") { Value = "Choose a page" }],
            },
        ],
    };

    // The SentenceStudio Next ProfileRow shape: a plain button around a name and a language pair.
    private static Element ProfileRow(string id) => new Button(id)
    {
        Children =
        [
            new HStack(id + ".label")
            {
                Children =
                [
                    new VStack(id + ".text")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 4,
                        Children =
                        [
                            new Text(id + ".name") { Value = "Learner" },
                            new Text(id + ".languages") { Value = "English to Korean" },
                        ],
                    },
                    new Spacer(id + ".spacer"),
                ],
            },
        ],
    }.ButtonStyle(PrimitiveButtonStyle.Plain);
}
