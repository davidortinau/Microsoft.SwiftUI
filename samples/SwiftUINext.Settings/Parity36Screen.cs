using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p36order: the .36 modifier-order probes O1-O6. The plain SwiftUI probe app
// (PlainProbe, -Probe order) has the same views and modifiers in Swift; the test measures the
// coloured pixels in both. The modifiers apply in C# call order, as in Swift.
// The Next VStack has a fixed spacing of 4, so 20-point spacers keep the probes apart (plain: 24).
internal sealed class Parity36Screen : Component
{
    private static readonly Color Red = Color.FromRgb(1, 0, 0);
    private static readonly Color Blue = Color.FromRgb(0, 0, 1);

    private static Spacer Gap(string key) => new Spacer(key).Frame(height: 20);

    protected override Element Body() => new VStack("native.p36")
    {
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
