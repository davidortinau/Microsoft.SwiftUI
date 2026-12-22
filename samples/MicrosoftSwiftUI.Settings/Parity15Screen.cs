using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// The .15 SentenceStudio items:
// - The bootstrap warning button with a symbol, a title, and a fixed size (SentenceStudio's YouTubeImportComponent.cs WarningButton),
//   with the released icon spacing of 4 (Features/Import/YouTubeImportView.cs:436-441) and the default spacing.
// - LineLimit on a caption text and on a button (Features/Activities/ShadowingScreen.cs:340).
// - With -SwiftUIScreen p15board: flexible heights and a capped width, as the Matching board
//   (Features/Activities/VocabularyMatchingScreen.cs:111-119,186-196) uses them. These were Surface
//   properties; .36 writes them as SwiftUI frame(maxWidth:maxHeight:) modifiers in the chain.
// Launch with -SwiftUIScreen p15. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity15Screen : Component
{
    private readonly bool _board;
    private bool _fixed;
    private string _last;
    private bool _capped;

    public Parity15Screen(bool board)
    {
        _board = board;
        _capped = true;
        _fixed = true;
        _last = "none";
    }

    protected override Element Body() => new NavigationStack("native.p15.stack")
    {
        Children = [_board ? Board() : Page()],
    };

    // The board fills the page below the status line: three rows share the height, and the grid is
    // at most 320 points wide and centered (the source caps its grid at 1100 on a wide screen).
    private Element Board() => new VStack("native.p15.page")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            new Toggle("native.p15.capped")
            {
                Title = "MaxWidth 320",
                IsOn = _capped,
                Changed = on => SetState(() => _capped = on),
            },
            // .Frame(maxWidth: 200) as in SwiftUI: a short box also takes the cap when the parent proposes more.
            Capped("native.p15.capShort", "Hi"),
            Capped("native.p15.capLong", Long),
            new VStack("native.p15.grid")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 8,
                Children = [BoardRow(0), BoardRow(1), BoardRow(2)],
            }
            .Frame(maxWidth: _capped ? 320 : double.PositiveInfinity, maxHeight: double.PositiveInfinity)
            .Frame(maxWidth: double.PositiveInfinity)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p15.grid"),
        ],
    }
    .Padding(16)
    .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier("native.p15.page");

    private static Element Capped(string key, string text) => new VStack(key)
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 0,
        Children = [new Text(key + ".text") { Value = text }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
    }
    .Padding(4)
    .Frame(maxWidth: 200)
    .Overlay(Shape.Rectangle.StrokeBorder(Color.Dynamic(Color.FromHex("#0D6EFD"), Color.FromHex("#6EA8FE")), lineWidth: 1))
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier(key);

    private static Element BoardRow(int row) => new HStack($"native.p15.row{row}")
    {
        Spacing = 8,
        Children = [Tile(row, 0), Tile(row, 1)],
    }
    .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier($"native.p15.row{row}");

    private static Element Tile(int row, int column) => new VStack($"native.p15.tile{row}{column}")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 0,
        Children = [new Text($"native.p15.word{row}{column}") { Value = $"word {row * 2 + column + 1}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
    }
    .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Center)
    .Background(Shape.RoundedRectangle(8).Fill(Color.Dynamic(Color.FromHex("#E7F1FF"), Color.FromHex("#1F3550"))))
    .Overlay(Shape.RoundedRectangle(8).StrokeBorder(Color.Dynamic(Color.FromHex("#0D6EFD"), Color.FromHex("#6EA8FE")), lineWidth: 1))
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier($"native.p15.tile{row}{column}");

    // The released bootstrap warning button as Swift code writes it: a custom label (symbol and
    // title in an HStack, padding, a stroked rounded rectangle) on a plain-style button.
    private Element Retry(string key, double? iconSpacing = null)
    {
        var button = new Button(key)
        {
            Action = () => SetState(() => _last = key),
            Children =
            [
                new HStack(key + ".label")
                {
                    Spacing = iconSpacing,
                    Children =
                    [
                        new Symbol(key + ".icon") { Name = "arrow.clockwise", ColorLight = "#B8860B", ColorDark = "#FFC107" },
                        new Text(key + ".title") { Value = "Retry" },
                    ],
                }
                .Font(Font.System(14))
                .ForegroundStyle(Color.Dynamic(Color.FromHex("#B8860B"), Color.FromHex("#FFC107")))
                .Padding(new EdgeInsets(4, 8, 4, 8))
                .Overlay(Shape.RoundedRectangle(6).StrokeBorder(Color.FromHex("#FFC107"), lineWidth: 1)),
            ],
        }
        .ButtonStyle(PrimitiveButtonStyle.Plain);
        return _fixed ? button.FixedSize() : button;
    }

    private const string Long = "Listen to the sentence, then repeat it aloud at the same speed and with the same rhythm";

    private Element Page() => new Form("native.p15.form")
    {
        Title = "Imports",
        TitleDisplayMode = "inline",
        Children =
        [
            new Section("native.p15.rows")
            {
                Children =
                [
                    new Text("native.p15.status") { Value = $"fixed={(_fixed ? 1 : 0)} last={_last}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new Toggle("native.p15.fixed")
                    {
                        Title = "FixedWidth",
                        IsOn = _fixed,
                        Changed = on => SetState(() => _fixed = on),
                    },
                    // The failed-import row: a trailing line with a date and Retry.
                    new HStack("native.p15.under")
                    {
                        Spacing = 12,
                        Children =
                        [
                            new VStack("native.p15.date.box")
                            {
                                Alignment = HorizontalAlignment.Leading,
                                Spacing = 0,
                                FixedWidth = true,
                                Children = [new Text("native.p15.date") { Value = "12/4/2026" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                            }
                            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                            .AccessibilityIdentifier("native.p15.date.box"),
                            Retry("native.p15.retry", 4),
                        ],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Trailing)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p15.under"),
                    // The same button alone in the row, with the default icon spacing.
                    new VStack("native.p15.aloneRow")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 0,
                        Children = [Retry("native.p15.retryAlone")],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p15.aloneRow"),
                ],
            },
            new Section("native.p15.limits")
            {
                Children =
                [
                    new VStack("native.p15.caption1Row")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 0,
                        Children = [new Text("native.p15.caption1") { Value = Long }.LineLimit(1).Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p15.caption1Row"),
                    new VStack("native.p15.captionAllRow")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 0,
                        Children = [new Text("native.p15.captionAll") { Value = Long }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary)],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p15.captionAllRow"),
                    new VStack("native.p15.button1Row")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 0,
                        Children =
                        [
                            new Button("native.p15.button1")
                            {
                                Title = Long,
                                SystemImage = "play.fill",
                                Action = () => SetState(() => _last = "button1"),
                            }.ButtonStyle(PrimitiveButtonStyle.Bordered).LineLimit(1),
                        ],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p15.button1Row"),
                ],
            },
        ],
    };
}
