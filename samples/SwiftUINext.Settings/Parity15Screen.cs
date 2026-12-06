using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .15 SentenceStudio items:
// - A bootstrap ActionButton with a Symbol, a Title, and FixedWidth (Next/YouTubeImportComponent.cs WarningButton),
//   with the released icon spacing of 4 (Features/Import/YouTubeImportView.cs:436-441) and the default spacing.
// - Caption.LineLimit and ActionButton.LineLimit (Features/Activities/ShadowingScreen.cs:340).
// - With -NextScreen p15board: Surface.FlexibleHeight and Surface.MaxWidth, as the Matching board
//   (Features/Activities/VocabularyMatchingScreen.cs:111-119,186-196) uses them.
// Launch with -NextScreen p15. Do not rely on field initializers: Hot Reload does not run them.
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
    private Element Board() => new Surface("native.p15.page")
    {
        Spacing = 12,
        FlexibleWidth = true,
        FlexibleHeight = true,
        PaddingTop = 16,
        PaddingBottom = 16,
        PaddingLeading = 16,
        PaddingTrailing = 16,
        Children =
        [
            new Toggle("native.p15.capped")
            {
                Title = "MaxWidth 320",
                IsOn = _capped,
                Changed = on => SetState(() => _capped = on),
            },
            // MaxWidth without FlexibleWidth caps the natural width; it does not stretch a short box.
            Capped("native.p15.capShort", "Hi"),
            Capped("native.p15.capLong", Long),
            new Surface("native.p15.grid")
            {
                Spacing = 8,
                FlexibleWidth = true,
                FlexibleHeight = true,
                MaxWidth = _capped ? 320 : 0,
                FrameAlignment = "center",
                Children = [BoardRow(0), BoardRow(1), BoardRow(2)],
            },
        ],
    };

    private static Element Capped(string key, string text) => new Surface(key)
    {
        MaxWidth = 200,
        PaddingTop = 4,
        PaddingBottom = 4,
        PaddingLeading = 4,
        PaddingTrailing = 4,
        BorderLight = "#0D6EFD",
        BorderDark = "#6EA8FE",
        BorderWidth = 1,
        Children = [new Caption(key + ".text") { Value = text }],
    };

    private static Element BoardRow(int row) => new Surface($"native.p15.row{row}")
    {
        Axis = "horizontal",
        Spacing = 8,
        FlexibleWidth = true,
        FlexibleHeight = true,
        Children = [Tile(row, 0), Tile(row, 1)],
    };

    private static Element Tile(int row, int column) => new Surface($"native.p15.tile{row}{column}")
    {
        FlexibleWidth = true,
        FlexibleHeight = true,
        FrameAlignment = "center",
        CornerRadius = 8,
        FillLight = "#E7F1FF",
        FillDark = "#1F3550",
        BorderLight = "#0D6EFD",
        BorderDark = "#6EA8FE",
        BorderWidth = 1,
        Children = [new Caption($"native.p15.word{row}{column}") { Value = $"word {row * 2 + column + 1}" }],
    };

    private Element Retry(string key, double iconSpacing = -1) => new ActionButton(key)
    {
        IconSpacing = iconSpacing,
        Title = "Retry",
        Symbol = "arrow.clockwise",
        Style = "bootstrap",
        FixedWidth = _fixed,
        Action = () => SetState(() => _last = key),
        PaddingTop = 4,
        PaddingBottom = 4,
        PaddingLeading = 8,
        PaddingTrailing = 8,
        CornerRadius = 6,
        BorderLight = "#FFC107",
        BorderDark = "#FFC107",
        BorderWidth = 1,
        ForegroundLight = "#B8860B",
        ForegroundDark = "#FFC107",
        FontSize = 14,
    };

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
                    new Caption("native.p15.status") { Value = $"fixed={(_fixed ? 1 : 0)} last={_last}" },
                    new Toggle("native.p15.fixed")
                    {
                        Title = "FixedWidth",
                        IsOn = _fixed,
                        Changed = on => SetState(() => _fixed = on),
                    },
                    // The failed-import row: a trailing line with a date and Retry.
                    new Surface("native.p15.under")
                    {
                        Axis = "horizontal",
                        Spacing = 12,
                        FlexibleWidth = true,
                        FrameAlignment = "trailing",
                        Children =
                        [
                            new Surface("native.p15.date.box")
                            {
                                FixedWidth = true,
                                Children = [new Caption("native.p15.date") { Value = "12/4/2026" }],
                            },
                            Retry("native.p15.retry", 4),
                        ],
                    },
                    // The same button alone in the row, with the default icon spacing.
                    new Surface("native.p15.aloneRow") { FlexibleWidth = true, Children = [Retry("native.p15.retryAlone")] },
                ],
            },
            new Section("native.p15.limits")
            {
                Children =
                [
                    new Surface("native.p15.caption1Row") { FlexibleWidth = true, Children = [new Caption("native.p15.caption1") { Value = Long, LineLimit = 1 }] },
                    new Surface("native.p15.captionAllRow") { FlexibleWidth = true, Children = [new Caption("native.p15.captionAll") { Value = Long }] },
                    new Surface("native.p15.button1Row")
                    {
                        FlexibleWidth = true,
                        Children =
                        [
                            new ActionButton("native.p15.button1")
                            {
                                Title = Long,
                                Symbol = "play.fill",
                                Style = "bordered",
                                LineLimit = 1,
                                Action = () => SetState(() => _last = "button1"),
                            },
                        ],
                    },
                ],
            },
        ],
    };
}
