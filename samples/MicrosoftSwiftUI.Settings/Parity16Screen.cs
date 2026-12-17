using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// The SentenceStudio Matching board (Features/Activities/VocabularyMatchingScreen.cs:111-119,186-196):
// a titled page that does not scroll, a status row, and tile rows that share the height below it.
// -SwiftUIScreen p16 uses a titled VStack page (navigationTitle, page background) with rows of HStacks.
// -SwiftUIScreen p16scroll uses the shape of the current port (SentenceStudio's VocabularyMatchingComponent.cs:111,236):
// a Scroll and a VGrid, where the tiles keep their own height.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity16Screen : Component
{
    private const int Rows = 4;
    private readonly bool _scroll;
    private int _taps;

    public Parity16Screen(bool scroll)
    {
        _scroll = scroll;
        _taps = 0;
    }

    protected override Element Body() => new NavigationStack("native.p16.stack")
    {
        Children =
        [
            new Toolbar("native.p16.toolbar")
            {
                Children =
                [
                    _scroll ? ScrollBoard() : Board(),
                    new ToolbarItem("native.p16.newGame.item")
                    {
                        Placement = "primaryAction",
                        Children =
                        [
                            new Button("native.p16.newGame")
                            {
                                Title = "New Game",
                                SystemImage = "arrow.clockwise",
                                Action = () => SetState(() => _taps = 0),
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private const string PageFill = "#14213D";

    private Element Board() => new VStack("native.p16.page")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            Status(),
            new VStack("native.p16.grid")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 4,
                Children = [.. Enumerable.Range(0, Rows).Select(Row)],
            }
            .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p16.grid"),
        ],
    }
    .Padding(16)
    .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
    // The page fill goes under the navigation bar and the home indicator: Background(Color) ignores the safe area.
    .Background(Color.FromHex(PageFill))
    .NavigationTitle("Matching")
    .ToolbarTitleDisplayMode(ToolbarTitleDisplayMode.Inline)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier("native.p16.page");

    private Element ScrollBoard() => new Scroll("native.p16.page")
    {
        Title = "Matching",
        TitleDisplayMode = "inline",
        BackgroundLight = PageFill,
        BackgroundDark = PageFill,
        Padding = 16,
        Children =
        [
            Status(),
            new VGrid("native.p16.grid")
            {
                Columns = 2,
                Spacing = 4,
                RowSpacing = 4,
                Children = [.. Enumerable.Range(0, Rows * 2).Select(i => Tile(i / 2, i % 2))],
            },
        ],
    };

    private Element Status() => new Text("native.p16.status") { Value = $"taps={_taps}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary);

    private Element Row(int row) => new HStack($"native.p16.row{row}")
    {
        Spacing = 4,
        Children = [Tile(row, 0), Tile(row, 1)],
    }
    .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity, alignment: Alignment.Leading)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier($"native.p16.row{row}");

    // The port's tile as Swift code writes it: a plain-style Button whose label has 6 padding, a
    // flexible frame with a 44-point minimum height, a fill, and a 2-point border.
    private Element Tile(int row, int column) => new Button($"native.p16.tile{row}{column}")
    {
        Action = () => SetState(() => _taps++),
        Children =
        [
            new Text($"native.p16.word{row}{column}") { Value = $"word {row * 2 + column + 1}" }
                .Font(Font.Caption)
                .ForegroundStyle(ShapeStyle.Secondary)
                .Padding(6)
                .Frame(maxWidth: double.PositiveInfinity, minHeight: 44, maxHeight: double.PositiveInfinity, alignment: Alignment.Center)
                .Background(Shape.RoundedRectangle(6).Fill(Color.Dynamic(Color.FromHex("#FFFFFF"), Color.FromHex("#212529"))))
                .Overlay(Shape.RoundedRectangle(6).StrokeBorder(Color.Dynamic(Color.FromHex("#DEE2E6"), Color.FromHex("#495057")), lineWidth: 2)),
        ],
    }
    .ButtonStyle(PrimitiveButtonStyle.Plain);
}
