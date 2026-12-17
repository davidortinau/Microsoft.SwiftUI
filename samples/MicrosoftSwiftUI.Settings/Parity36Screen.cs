using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p36order: the .36 modifier-order probes O1-O6. -SwiftUIScreen p36tap: the onTapGesture
// probes T1-T4 (PlainProbe -Probe tap). The plain SwiftUI probe app
// (PlainProbe, -Probe order) has the same views and modifiers in Swift; the test measures the
// coloured pixels in both. The modifiers apply in C# call order, as in Swift.
// The Microsoft.SwiftUI VStack has a fixed spacing of 4, so 20-point spacers keep the probes apart (plain: 24).
internal sealed class Parity36Screen : Component
{
    private readonly bool _tap;
    private int _taps;

    public Parity36Screen(bool tap) => _tap = tap;

    private static readonly Color Red = Color.FromRgb(1, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 1);

    private static Spacer Gap(string key) => new Spacer(key).Frame(height: 20);

    protected override Element Body() => _tap ? TapProbe() : OrderProbe();

    // The same views and modifiers as PlainProbe tapProbe. Only the drawn parts take a tap unless
    // ContentShape comes first; a child button takes its own tap.
    private Element TapProbe() => new VStack("native.p36")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Children =
        [
            new Text("t.count") { Value = $"Taps: {_taps}" },
            Gap("t.gap0"),
            new Text("t1.text") { Value = "Plain" }.Padding(30).OnTapGesture(() => _taps += 1),
            Gap("t.gap1"),
            new Text("t2.text") { Value = "Shaped" }.Padding(30).ContentShape(Shape.Rectangle).OnTapGesture(() => _taps += 10),
            Gap("t.gap2"),
            new HStack("t3.row")
            {
                Children =
                [
                    new Button("t3.button") { Action = () => _taps += 100, Children = [new Text("t3.button.title") { Value = "Child" }] },
                    new Text("t3.text") { Value = "Row" },
                ],
            }.Padding(30).ContentShape(Shape.Rectangle).OnTapGesture(() => _taps += 1000),
            Gap("t.gap3"),
            new Text("t4.text") { Value = "Double" }.Padding(10).OnTapGesture(2, () => _taps += 10000),
            new Spacer("native.p36.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);

    private static Element OrderProbe() => new VStack("native.p36")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Children =
        [
            new Text("o1.text") { Value = "Order1" }.Padding(20).Background(Red),
            Gap("o1.gap"),
            new Text("o2.text") { Value = "Order2" }.Background(Red).Padding(20),
            Gap("o2.gap"),
            new Text("o3.text") { Value = "Order3" }.Frame(width: 200, height: 60).Border(Blue, width: 2),
            Gap("o3.gap"),
            new Text("o4.text") { Value = "Order4" }.Border(Blue, width: 2).Frame(width: 200, height: 60),
            Gap("o4.gap"),
            new Text("o5.text") { Value = "Order5" }.Padding(12).Background(Red, @in: Shape.Capsule).Padding(8),
            Gap("o5.gap"),
            new Text("o6.inner") { Value = "Inner" }.Padding(20),
            Gap("o6.gap"),
            new Text("o6.outer.text") { Value = "Outer" }.Padding(20).AccessibilityIdentifier("o6.outer"),
            new Spacer("native.p36.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);
}
