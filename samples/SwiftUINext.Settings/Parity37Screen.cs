using System.Globalization;
using CoreGraphics;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p37geo: the .37 onGeometryChange probes G1-G3. The plain SwiftUI probe app
// (PlainProbe, -Probe geo) has the same views and modifiers in Swift.
internal sealed class Parity37Screen : Component
{
    private readonly string _mode;
    private string _size;
    private string _frame;
    private bool _long;

    public Parity37Screen(string mode)
    {
        _mode = mode;
        _size = "none";
        _frame = "none";
    }

    private static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    protected override Element Body() => _mode switch
    {
        _ => GeometryProbe(),
    };

    private Element GeometryProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Children =
        [
            new Text("g.size") { Value = _size },
            new Text("g.frame") { Value = _frame },
            new Text("g1.text") { Value = _long ? "Geometry with a longer text" : "Geometry" }
                .Padding(10)
                .OnGeometryChange((CGSize s) => _size = $"{F(s.Width)}x{F(s.Height)}"),
            new Text("g2.text") { Value = "Frame" }
                .OnGeometryChange(CoordinateSpace.Global, (CGRect r) => _frame = $"{F(r.X)},{F(r.Y)},{F(r.Width)},{F(r.Height)}"),
            new Button("g.grow") { Title = "Grow", Action = () => _long = !_long },
            new Spacer("native.p37.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);
}
