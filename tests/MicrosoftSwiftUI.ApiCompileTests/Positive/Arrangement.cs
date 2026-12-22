using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.ApiCompileTests;

// ArrangementView, its part modifiers and a sheet whose background stays usable.
internal static class Arrangement
{
    internal static Element Split() =>
        new ArrangementView("arrangement.split")
        {
            Style = "split",
            Axes = "horizontal",
            Children =
            [
                new Text("arrangement.primary") { Value = "Primary" }.SplitArrangementLayoutRatio(0.6),
                new Text("arrangement.secondary") { Value = "Secondary" }
                    .SplitArrangementLayoutSize(minWidth: 240, maxWidth: 360)
                    .SplitArrangementLayoutRatio(minHorizontal: 0.3, idealHorizontal: 0.4, maxHorizontal: 0.5),
            ],
        };

    internal static Element Overlay() =>
        new ArrangementView("arrangement.overlay")
        {
            Style = "overlay",
            Children =
            [
                new Text("arrangement.overlay.primary") { Value = "Primary" },
                new Text("arrangement.overlay.secondary") { Value = "Secondary" }
                    .OverlayArrangementEdge(HorizontalEdge.Trailing),
            ],
        };

    internal static Element Hinge(Action<string> changed) =>
        new Text("arrangement.hinge") { Value = "Hinge" }.OnHingeChange(changed);

    internal static Element Inset(Element player) =>
        new Text("arrangement.inset") { Value = "Text" }.SafeAreaInset(VerticalEdge.Bottom, 0, [player]);

    internal static Element TextIcon(Action<bool> scrolled) =>
        new Label("arrangement.label") { Title = "Translations", Children = [new TextImage("arrangement.label.icon") { Text = "EN" }] }
            .OnScrollDirectionChange(scrolled);

    internal static Element SheetContent() =>
        new Text("arrangement.sheet") { Value = "Sheet" }
            .PresentationBackgroundInteraction(PresentationBackgroundInteraction.Enabled)
            .PresentationCompactAdaptation(PresentationAdaptation.None);
}
