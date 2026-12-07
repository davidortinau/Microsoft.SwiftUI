using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SentenceStudio .17 reports.
// -NextScreen p17fill: an untitled square Surface with a fill (the iPad Library column placeholder,
// Next/NextAppComponent.cs:616; source ApplicationScene.Library.cs:79-89 VStack.WithBackgroundColor).
// -NextScreen p17round: the same page with a corner radius (a card: the fill stays in the safe area).
// -NextScreen p17split: the Library split with the placeholder in the content and detail columns.
// -NextScreen p17a11y: a horizontal row with a flexible Button and a flexible empty Surface with
// AccessibilityHidden (the Matching board before the app fix), then the hidden cell becomes a Button.
// -NextScreen p17hstack: HStack.Spacing (.22): unset (SwiftUI default), 12 (source
// ApplicationScene.Library.cs:239-240 row.Spacing = 12) and 0.
// -NextScreen p17header: a Section header with no color (the native header style, as the old bridge
// Text(node.text) at SwiftUINode.swift:2591-2598) and one with HeaderColorLight/Dark.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity17Screen : Component
{
    private const string PageFill = "#14213D";
    private readonly string _mode;
    private bool _revealed;
    private int _taps;

    public Parity17Screen(string mode)
    {
        _mode = mode;
        _revealed = false;
        _taps = 0;
    }

    protected override Element Body() => _mode switch
    {
        "p17split" => Split(),
        "p17a11y" => new NavigationStack("native.p17.stack") { Children = [A11yRow()] },
        "p17hstack" => new NavigationStack("native.p17.stack")
        {
            Children =
            [
                new Surface("native.p17.hstacks")
                {
                    Spacing = 16,
                    Children = [SpacedRow("default", -1), SpacedRow("s12", 12), SpacedRow("s0", 0)],
                },
            ],
        },
        "p17header" => new NavigationStack("native.p17.stack")
        {
            Children =
            [
                new Form("native.p17.header.form")
                {
                    Children =
                    [
                        new Section("native.p17.header.default")
                        {
                            Title = "Default header",
                            Children = [new Caption("native.p17.header.default.row") { Value = "Row" }],
                        },
                        new Section("native.p17.header.colored")
                        {
                            Title = "Colored header",
                            HeaderColorLight = "#FF0000",
                            HeaderColorDark = "#FF0000",
                            Children = [new Caption("native.p17.header.colored.row") { Value = "Row" }],
                        },
                    ],
                },
            ],
        },
        _ => new NavigationStack("native.p17.stack") { Children = [Placeholder("native.p17.page", "Choose an item", _mode == "p17round" ? 16 : 0)] },
    };

    private static HStack SpacedRow(string name, double spacing) => new($"native.p17.hstack.{name}")
    {
        Spacing = spacing,
        Children =
        [
            new Button($"native.p17.hstack.{name}.a") { Style = "plain", Children = [new Caption($"native.p17.hstack.{name}.a.text") { Value = "A" }] },
            new Button($"native.p17.hstack.{name}.b") { Style = "plain", Children = [new Caption($"native.p17.hstack.{name}.b.text") { Value = "B" }] },
        ],
    };

    private static Surface Placeholder(string id, string text, double radius = 0) => new(id)
    {
        FlexibleWidth = true,
        FlexibleHeight = true,
        FrameAlignment = "center",
        CornerRadius = radius,
        FillLight = PageFill,
        FillDark = PageFill,
        Children = [new Caption(id + ".text") { Value = text }],
    };

    private Element Split() => new SplitView("native.p17.split")
    {
        ColumnVisibility = "all",
        Children =
        [
            new Form("native.p17.sidebar")
            {
                Title = "Library",
                Children = [new Section("native.p17.rows") { Children = [new Caption("native.p17.row") { Value = "Resources" }] }],
            },
            Placeholder("native.p17.content", "Choose a place"),
            new NavigationStack("native.p17.detail.stack") { Children = [Placeholder("native.p17.detail", "Choose an item")] },
        ],
    };

    private Element A11yRow() => new Surface("native.p17.board")
    {
        Spacing = 12,
        PaddingTop = 12, PaddingBottom = 12, PaddingLeading = 12, PaddingTrailing = 12,
        FlexibleWidth = true,
        Children =
        [
            new Caption("native.p17.status") { Value = $"taps={_taps}" },
            new Surface("native.p17.row")
            {
                Axis = "horizontal",
                Spacing = 4,
                FlexibleWidth = true,
                Children =
                [
                    Tile("native.p17.tile0"),
                    _revealed
                        ? Tile("native.p17.tile1")
                        : new Surface("native.p17.hidden") { FlexibleWidth = true, FlexibleHeight = true, AccessibilityHidden = true },
                ],
            },
            // Controls for the cause: one difference from the row above in each.
            ControlRow("a", hidden: false, child: false, first: false),
            ControlRow("b", hidden: true, child: true, first: false),
            ControlRow("c", hidden: true, child: false, first: true),
            ControlRow("d", hidden: true, child: false, first: false, flexibleHeight: false),
            new Button("native.p17.reveal")
            {
                Style = "plain",
                Action = () => SetState(() => _revealed = true),
                Children = [new Caption("native.p17.reveal.text") { Value = "Reveal" }],
            },
        ],
    };

    private Element ControlRow(string name, bool hidden, bool child, bool first, bool flexibleHeight = true)
    {
        var cell = new Surface($"native.p17.{name}.cell")
        {
            FlexibleWidth = true,
            FlexibleHeight = flexibleHeight,
            AccessibilityHidden = hidden,
            Children = child ? [new Caption($"native.p17.{name}.cell.text") { Value = " " }] : [],
        };
        var tile = Tile($"native.p17.{name}.tile");
        return new Surface($"native.p17.{name}.row")
        {
            Axis = "horizontal",
            Spacing = 4,
            FlexibleWidth = true,
            Children = first ? [cell, tile] : [tile, cell],
        };
    }

    private Element Tile(string id) => new Button(id)
    {
        Style = "bootstrap",
        FlexibleWidth = true,
        FlexibleHeight = true,
        MinHeight = 44,
        CornerRadius = 6,
        BorderWidth = 2,
        BorderLight = "#DEE2E6",
        BorderDark = "#495057",
        Action = () => SetState(() => _taps++),
        Children = [new Caption(id + ".text") { Value = id[^5..] }],
    };
}
