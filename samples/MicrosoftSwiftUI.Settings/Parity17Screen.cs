using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// SentenceStudio .17 reports.
// -SwiftUIScreen p17fill: an untitled VStack with a square background color (the iPad Library column placeholder,
// SentenceStudio's AppComponent.cs:616; source ApplicationScene.Library.cs:79-89 VStack.WithBackgroundColor).
// -SwiftUIScreen p17round: the same page with a corner radius (a card: the fill stays in the safe area).
// -SwiftUIScreen p17split: the Library split with the placeholder in the content and detail columns.
// -SwiftUIScreen p17a11y: a horizontal row with a flexible Button and a flexible empty VStack with
// AccessibilityHidden (the Matching board before the app fix), then the hidden cell becomes a Button.
// -SwiftUIScreen p17hstack: HStack.Spacing (.22): unset (SwiftUI default), 12 (source
// ApplicationScene.Library.cs:239-240 row.Spacing = 12) and 0.
// -SwiftUIScreen p17header: a Section header with no color (the native header style, as the old bridge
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
                new VStack("native.p17.hstacks")
                {
                    Alignment = HorizontalAlignment.Leading,
                    Spacing = 16,
                    Children = [SpacedRow("default", null), SpacedRow("s12", 12), SpacedRow("s0", 0)],
                }
                .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                .AccessibilityIdentifier("native.p17.hstacks"),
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
                            Children = [new Text("native.p17.header.default.row") { Value = "Row" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                        },
                        new Section("native.p17.header.colored")
                        {
                            Title = "Colored header",
                            HeaderColorLight = "#FF0000",
                            HeaderColorDark = "#FF0000",
                            Children = [new Text("native.p17.header.colored.row") { Value = "Row" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                        },
                    ],
                },
            ],
        },
        _ => new NavigationStack("native.p17.stack") { Children = [Placeholder("native.p17.page", "Choose an item", _mode == "p17round" ? 16 : 0)] },
    };

    private static HStack SpacedRow(string name, double? spacing) => new($"native.p17.hstack.{name}")
    {
        Spacing = spacing,
        Children =
        [
            new Button($"native.p17.hstack.{name}.a") { Children = [new Text($"native.p17.hstack.{name}.a.text") { Value = "A" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }.ButtonStyle(PrimitiveButtonStyle.Plain),
            new Button($"native.p17.hstack.{name}.b") { Children = [new Text($"native.p17.hstack.{name}.b.text") { Value = "B" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }.ButtonStyle(PrimitiveButtonStyle.Plain),
        ],
    };

    // A square fill is Background(Color): it goes under the safe area, as in SwiftUI. A card fill
    // (a rounded shape) stays inside the safe area.
    private static Element Placeholder(string id, string text, double radius = 0)
    {
        var stack = new VStack(id)
        {
            Alignment = HorizontalAlignment.Leading,
            Spacing = 0,
            Children = [new Text(id + ".text") { Value = text }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
        }
        .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Center);
        var filled = radius > 0
            ? stack.Background(Shape.RoundedRectangle(radius).Fill(Color.FromHex(PageFill)))
            : stack.Background(Color.FromHex(PageFill));
        return filled
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier(id);
    }

    private Element Split() => new SplitView("native.p17.split")
    {
        ColumnVisibility = "all",
        Children =
        [
            new Form("native.p17.sidebar")
            {
                Title = "Library",
                Children = [new Section("native.p17.rows") { Children = [new Text("native.p17.row") { Value = "Resources" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] }],
            },
            Placeholder("native.p17.content", "Choose a place"),
            new NavigationStack("native.p17.detail.stack") { Children = [Placeholder("native.p17.detail", "Choose an item")] },
        ],
    };

    private Element A11yRow() => new VStack("native.p17.board")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            new Text("native.p17.status") { Value = $"taps={_taps}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            new HStack("native.p17.row")
            {
                Spacing = 4,
                Children =
                [
                    Tile("native.p17.tile0"),
                    _revealed
                        ? Tile("native.p17.tile1")
                        : new VStack("native.p17.hidden")
                        {
                            Alignment = HorizontalAlignment.Leading,
                            Spacing = 0,
                            AccessibilityHidden = true,
                        }
                        .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
                        .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                        .AccessibilityIdentifier("native.p17.hidden"),
                ],
            }
            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p17.row"),
            // Controls for the cause: one difference from the row above in each.
            ControlRow("a", hidden: false, child: false, first: false),
            ControlRow("b", hidden: true, child: true, first: false),
            ControlRow("c", hidden: true, child: false, first: true),
            ControlRow("d", hidden: true, child: false, first: false, flexibleHeight: false),
            new Button("native.p17.reveal")
            {
                Action = () => SetState(() => _revealed = true),
                Children = [new Text("native.p17.reveal.text") { Value = "Reveal" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
            }.ButtonStyle(PrimitiveButtonStyle.Plain),
        ],
    }
    .Padding(12)
    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier("native.p17.board");

    private Element ControlRow(string name, bool hidden, bool child, bool first, bool flexibleHeight = true)
    {
        var cell = new VStack($"native.p17.{name}.cell")
        {
            Alignment = HorizontalAlignment.Leading,
            Spacing = 0,
            AccessibilityHidden = hidden,
            Children = child ? [new Text($"native.p17.{name}.cell.text") { Value = " " }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)] : [],
        }
        .Frame(maxWidth: double.PositiveInfinity, maxHeight: flexibleHeight ? double.PositiveInfinity : null, alignment: Alignment.Leading)
        .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
        .AccessibilityIdentifier($"native.p17.{name}.cell");
        var tile = Tile($"native.p17.{name}.tile");
        return new HStack($"native.p17.{name}.row")
        {
            Spacing = 4,
            Children = first ? [cell, tile] : [tile, cell],
        }
        .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
        .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
        .AccessibilityIdentifier($"native.p17.{name}.row");
    }

    // A plain-style Button whose label has a flexible leading frame with a 44-point minimum height
    // a clear rounded fill, and a 2-point rounded border, as Swift code writes it.
    private Element Tile(string id) => new Button(id)
    {
        Action = () => SetState(() => _taps++),
        Children =
        [
            new Text(id + ".text") { Value = id[^5..] }
                .Font(Font.Caption)
                .ForegroundStyle(ShapeStyle.Secondary)
                .Frame(maxWidth: double.PositiveInfinity, minHeight: 44, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
                .Background(Shape.RoundedRectangle(6).Fill(Color.Clear))
                .Overlay(Shape.RoundedRectangle(6).StrokeBorder(Color.Dynamic(Color.FromHex("#DEE2E6"), Color.FromHex("#495057")), lineWidth: 2)),
        ],
    }
    .ButtonStyle(PrimitiveButtonStyle.Plain);
}
