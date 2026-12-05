using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The SentenceStudio Matching board (Features/Activities/VocabularyMatchingScreen.cs:111-119,186-196):
// a titled page that does not scroll, a status row, and tile rows that share the height below it.
// -NextScreen p16 uses a titled Surface (Surface.Title) with rows of horizontal Surfaces.
// -NextScreen p16scroll uses the shape of the current port (Next/VocabularyMatchingComponent.cs:111,236):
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
                            new ActionButton("native.p16.newGame")
                            {
                                Title = "New Game",
                                Symbol = "arrow.clockwise",
                                Action = () => SetState(() => _taps = 0),
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private const string PageFill = "#14213D";

    private Element Board() => new Surface("native.p16.page")
    {
        Title = "Matching",
        TitleDisplayMode = "inline",
        // The page fill goes under the navigation bar and the home indicator (.17).
        FillLight = PageFill,
        FillDark = PageFill,
        Spacing = 12,
        FlexibleWidth = true,
        FlexibleHeight = true,
        PaddingTop = 16,
        PaddingBottom = 16,
        PaddingLeading = 16,
        PaddingTrailing = 16,
        Children =
        [
            Status(),
            new Surface("native.p16.grid")
            {
                Spacing = 4,
                FlexibleWidth = true,
                FlexibleHeight = true,
                Children = [.. Enumerable.Range(0, Rows).Select(Row)],
            },
        ],
    };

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

    private Element Status() => new Caption("native.p16.status") { Value = $"taps={_taps}" };

    private Element Row(int row) => new Surface($"native.p16.row{row}")
    {
        Axis = "horizontal",
        Spacing = 4,
        FlexibleWidth = true,
        FlexibleHeight = true,
        Children = [Tile(row, 0), Tile(row, 1)],
    };

    // The port's tile: a bootstrap Button with a 44-point minimum height, a 2-point border, and 6 padding.
    private Element Tile(int row, int column) => new Button($"native.p16.tile{row}{column}")
    {
        Style = "bootstrap",
        FlexibleWidth = true,
        FlexibleHeight = true,
        FrameAlignment = "center",
        MinHeight = 44,
        PaddingTop = 6,
        PaddingBottom = 6,
        PaddingLeading = 6,
        PaddingTrailing = 6,
        CornerRadius = 6,
        FillLight = "#FFFFFF",
        FillDark = "#212529",
        BorderLight = "#DEE2E6",
        BorderDark = "#495057",
        BorderWidth = 2,
        Action = () => SetState(() => _taps++),
        Children = [new Caption($"native.p16.word{row}{column}") { Value = $"word {row * 2 + column + 1}" }],
    };
}
