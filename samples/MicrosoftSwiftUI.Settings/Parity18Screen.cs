using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// SentenceStudio iPad size-class needs.
// -SwiftUIScreen p18split: the Library split in a tab (source App/SceneNavigation.cs:145,295-297;
// App/ApplicationScene.cs:731-750). The sidebar is 240 (200-300) and the content column is 380
// (300-560) wide. The detail page hides the tab bar only in a compact width, as the source
// resource editor in a split column does. Its Full Screen toolbar button and a placeholder are
// left out in a compact width. The status shows the size class that the split view reports.
// Pass -SwiftUITabBarAlways 1 to hide the tab bar in every width (the .18 behavior). Pass
// -SwiftUISplitKeepsTabBar 1 to set the rule on the SplitView, not the page, as the released bridge
// does for every split column: a page with only TabBarHidden (source WithTabBarHidden, for example
// App/ApplicationScene.Library.cs:430) keeps the tab bar in a regular width.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity18Screen : Component
{
    private readonly bool _onlyCompact;
    private readonly bool _splitKeepsTabBar;
    private readonly bool _pushedOnlyCompact;
    private string _sizeClass;
    private int _reports;
    private bool _pushed;

    public Parity18Screen(bool onlyCompact, bool splitKeepsTabBar, bool pushedOnlyCompact)
    {
        _pushedOnlyCompact = pushedOnlyCompact;
        _onlyCompact = onlyCompact;
        _splitKeepsTabBar = splitKeepsTabBar;
        _sizeClass = "none";
        _reports = 0;
        _pushed = false;
    }

    protected override Element Body() => new Tabs("native.p18.tabs")
    {
        Selection = "library",
        Children =
        [
            new Tab("library") { Title = "Library", Symbol = "books.vertical", Children = [Split()] },
            new Tab("other") { Title = "Other", Symbol = "square.grid.2x2", Children = [new Text("native.p18.other") { Value = "Other" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] },
        ],
    };

    private Element Split() => new SplitView("native.p18.split")
    {
        ColumnVisibility = "all",
        PreferredCompactColumn = "detail",
        SidebarIdealWidth = 240,
        SidebarMinWidth = 200,
        SidebarMaxWidth = 300,
        ContentIdealWidth = 380,
        ContentMinWidth = 300,
        ContentMaxWidth = 560,
        TabBarHiddenOnlyInCompactWidth = _splitKeepsTabBar,
        HorizontalSizeClassChanged = name => SetState(() => { _sizeClass = name; _reports++; }),
        Children =
        [
            new Form("native.p18.sidebar")
            {
                Title = "Library",
                Children = [new Section("native.p18.rows") { Children = [new Text("native.p18.row") { Value = "Resources" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
            },
            new Form("native.p18.content")
            {
                Title = "Resources",
                Children = [new Section("native.p18.items") { Children = [new Text("native.p18.item") { Value = "Resource 1" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
            },
            // A page pushed on the detail stack (source ApplicationScene.YouTube.cs:102, a
            // WithTabBarHidden page pushed from the resource editor) is not a column root.
            new NavigationStack("native.p18.detail.stack")
            {
                Children = [Detail()],
                Path = _pushed ? [Pushed(_pushedOnlyCompact)] : [],
                PathChanged = count => SetState(() => _pushed = count > 0),
            },
        ],
    };

    private Element Detail() => new Toolbar("native.p18.toolbar")
    {
        Children =
        [
            new Form("native.p18.editor")
            {
                Title = "Edit Resource",
                TitleDisplayMode = "inline",
                TabBarHidden = true,
                TabBarHiddenOnlyInCompactWidth = _onlyCompact,
                Children =
                [
                    new Section("native.p18.status.section")
                    {
                        Children =
                        [
                            new Text("native.p18.status") { Value = $"sizeClass={_sizeClass} reports={_reports}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                            new Text("native.p18.regularOnly") { Value = "Regular width only", HiddenInCompactWidth = true }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                            new Button("native.p18.push") { Title = "Add Channel", Action = () => SetState(() => _pushed = true) },
                        ],
                    },
                ],
            },
            new ToolbarItem("native.p18.fullScreen.item")
            {
                Placement = "primaryAction",
                HiddenInCompactWidth = true,
                Children = [new Button("native.p18.fullScreen") { Title = "Full Screen", SystemImage = "arrow.up.left.and.arrow.down.right" }],
            },
        ],
    };

    private static Element Pushed(bool onlyCompact) => new Form("native.p18.pushed")
    {
        Title = "Add Channel",
        TitleDisplayMode = "inline",
        TabBarHidden = true,
        TabBarHiddenOnlyInCompactWidth = onlyCompact,
        Children = [new Section("native.p18.pushed.section") { Children = [new Text("native.p18.pushed.caption") { Value = "Pushed page" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
    };
}
