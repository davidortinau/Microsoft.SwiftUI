using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p23toolbar: a ToolbarItem that is removed and added again with the same key
// (SentenceStudio iPad Library > Vocabulary > Study > wand). After a forced GC, a tap on the
// added-again wand must still run its action.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity23Screen : Component
{
    private bool _wandShown;
    private int _wandTaps;
    private int _collections;
    private string _tab;
    private int _wandGeneration;
    private int _tappedGeneration;

    public Parity23Screen()
    {
        _wandShown = true;
        _wandTaps = 0;
        _collections = 0;
        _tab = "study";
        _wandGeneration = 0;
        _tappedGeneration = -1;
    }

    // Source order (SentenceStudio StudyToolbar): History, Regenerate (the wand), Refresh. The wand
    // can change while the Other tab is shown, as it does while the app shows the Library.
    protected override Element Body() => new Tabs("native.p23.tabs")
    {
        Selection = _tab,
        Changed = tab => SetState(() => _tab = tab),
        Children =
        [
            new Tab("study")
            {
                Title = "Study",
                Symbol = "book",
                Children =
                [
                    new NavigationStack("native.p23.stack")
                    {
                        Children =
                        [
                            // As SentenceStudio ChooseOwnSheet(StudyToolbar(page)).
                            new Sheet("native.p23.sheet")
                            {
                                Children =
                                [
                                    new Toolbar("native.p23.toolbar")
                                    {
                                        Children = _wandShown
                                            ? [Page("study"), Item("history", "calendar"), Item("wand", "wand.and.stars"), Item("refresh", "arrow.clockwise")]
                                            : [Page("study"), Item("history", "calendar"), Item("refresh", "arrow.clockwise")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
            new Tab("other") { Title = "Other", Symbol = "square.grid.2x2", Children = [Page("other")] },
        ],
    };

    private Element Item(string name, string symbol) => new ToolbarItem($"native.p23.{name}.item")
    {
        Placement = "primaryAction",
        Children =
        [
            new Button($"native.p23.{name}")
            {
                Title = name,
                SystemImage = symbol,
                Action = name == "wand" ? WandAction(_wandGeneration) : () => { },
            }
            .Tint(Color.FromHex("#3366FF"))
            // While busy the wand is removed and the other items are disabled, as the source.
            .Disabled(!_wandShown),
        ],
    };

    // Each added-again wand has a new generation. A tap that reaches an old (removed) node reports
    // that node's generation.
    private Action WandAction(int generation) => () => SetState(() =>
    {
        _wandTaps++;
        _tappedGeneration = generation;
    });

    private Element Page(string tab) => new VStack($"native.p23.{tab}.page")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            new Button($"native.p23.{tab}.toggle")
            {
                Title = _wandShown ? "Start busy" : "End busy",
                Action = () => SetState(() =>
                {
                    _wandShown = !_wandShown;
                    if (_wandShown)
                        _wandGeneration++;
                }),
            },
            new Button($"native.p23.{tab}.collect")
            {
                Title = "Collect garbage",
                Action = () => SetState(() =>
                {
                    for (var i = 0; i < 3; i++)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                    }
                    _collections++;
                }),
            },
            new Text($"native.p23.{tab}.status")
            {
                Value = $"wand={(_wandShown ? "shown" : "hidden")} taps={_wandTaps} gc={_collections} gen={_wandGeneration} tapped={_tappedGeneration}",
            }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
        ],
    }
    .NavigationTitle(tab == "study" ? "Study" : "Other")
    .ToolbarTitleDisplayMode(ToolbarTitleDisplayMode.Inline)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier($"native.p23.{tab}.page");
}
