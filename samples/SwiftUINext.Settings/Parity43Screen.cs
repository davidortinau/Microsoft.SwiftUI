#if __IOS__
using Foundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
using UIKit;

namespace SwiftUINext.Settings;

// -NextScreen p43: .accessibilityHidden(true) must remove a view from VoiceOver (review-111418f L1).
// XCUITest trees list hidden SwiftUI views even in plain SwiftUI, so this screen walks the window
// with the VoiceOver rules (accessibilityElementsHidden, isAccessibilityElement, accessibilityElements,
// subviews) and shows the spoken labels in "ax.walk".
internal sealed class Parity43Screen : Component
{
    private bool _hidden;
    private string _walk = "walk:";

    // The same views as the 14cff7ba review screen (R111AxScreen), so the walk can be compared.
    protected override Element Body() => new NavigationStack("ax.stack")
    {
        Children =
        [
            new VStack("ax.page")
            {
                Children =
                [
                    new HStack("ax.row0") { Children = [new Text("ax.a0") { Value = "a0" }, new Spacer("ax.sp0"), new Text("ax.z0") { Value = "z0" }] },
                    new HStack("ax.row1") { Children = [new Text("ax.a1") { Value = "a1" }, new Spacer("ax.sp1") { AccessibilityHidden = true }, new Text("ax.z1") { Value = "z1" }] },
                    new Text("ax.t3") { Value = "t3", AccessibilityHidden = true },
                    new Text("ax.t5") { Value = "t5" },
                    new SampleCircle("ax.c6") { Diameter = 20 },
                    new SampleCircle("ax.c7") { Diameter = 20, AccessibilityHidden = true },
                    new Divider("ax.div"),
                    new Symbol("ax.sym") { Name = "checkmark.circle.fill", AccessibilityHidden = true },
                    new Symbol("ax.sym2") { Name = "checkmark.circle.fill" },
                    new Text("ax.t9") { Value = "t9", AccessibilityHidden = _hidden },
                    new Button("ax.toggle")
                    {
                        Action = () => SetState(() => _hidden = !_hidden),
                        Children = [new Text("ax.toggle.text") { Value = "Toggle" }],
                    },
                    new Button("ax.run")
                    {
                        Action = () => SetState(() => _walk = "walk:" + string.Join("|", Walk())),
                        Children = [new Text("ax.run.text") { Value = "Walk" }],
                    },
                    new Text("ax.walk") { Value = _walk },
                ],
            },
        ],
    };

    private static List<string> Walk()
    {
        var labels = new List<string>();
        foreach (var scene in UIApplication.SharedApplication.ConnectedScenes)
            if (scene is UIWindowScene windows)
                foreach (var window in windows.Windows)
                    Visit(window, labels);
        return labels;
    }

    private static void Visit(NSObject node, List<string> labels)
    {
        if (node is UIView { Hidden: true } || Flag(node, "accessibilityElementsHidden"))
            return;
        if (Flag(node, "isAccessibilityElement"))
        {
            var label = node.ValueForKey(new NSString("accessibilityLabel"))?.ToString() ?? "";
            if (!label.StartsWith("walk:", StringComparison.Ordinal))
                labels.Add(label);
            return;
        }
        if (node.ValueForKey(new NSString("accessibilityElements")) is NSArray elements)
        {
            for (nuint i = 0; i < elements.Count; i++)
                if (elements.GetItem<NSObject>(i) is { } element) Visit(element, labels);
            return;
        }
        if (node is UIView view)
            foreach (var child in view.Subviews)
                Visit(child, labels);
    }

    private static bool Flag(NSObject node, string key) =>
        node.ValueForKey(new NSString(key)) is NSNumber value && value.BoolValue;
}
#endif
