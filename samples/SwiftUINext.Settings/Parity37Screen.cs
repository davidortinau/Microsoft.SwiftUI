using System.Globalization;
using CoreGraphics;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p37geo: the .37 onGeometryChange probes G1-G3. -NextScreen p37env: the Environment
// adapter probes E1-E7. -NextScreen p37scaled: the ScaledMetric probes M1-M5. The plain SwiftUI probe app (PlainProbe, -Probe geo / env) has the same views
// and modifiers in Swift.
internal sealed class Parity37Screen : Component
{
    /// <summary>An app environment key, as a Swift EnvironmentKey with the default "blue".</summary>
    internal static readonly EnvironmentKey<string> Accent = new("accent", "blue");

    private readonly string _mode;
    private string _size;
    private string _frame;
    private bool _long;
    private bool _toggled;
    private readonly EnvReader[] _readers;
    private readonly ScaledReader[] _scaled;

    public Parity37Screen(string mode)
    {
        _mode = mode;
        _size = "none";
        _frame = "none";
        static string Name<T>(T value) where T : struct, Enum
        {
            var text = value.ToString();
            return char.ToLowerInvariant(text[0]) + text[1..];
        }
        _readers =
        [
            new EnvReader("e1", r => "scheme=" + Name(r.Read(EnvironmentValues.ColorScheme)), null),
            new EnvReader("e2", r => "size=" + Name(r.Read(EnvironmentValues.DynamicTypeSize)), null),
            new EnvReader("e3", r => $"direction={Name(r.Read(EnvironmentValues.LayoutDirection))} locale={r.Read(EnvironmentValues.Locale)}", null),
            new EnvReader("e4", r => "accent=" + r.Read(Accent), null),
            new EnvReader("e5", r => "accent=" + r.Read(Accent), "red"),
            new EnvReader("e6", r => "accent=" + r.Read(Accent), null),
            new EnvReader("e7", r => "scheme=" + Name(r.Read(EnvironmentValues.ColorScheme)), null),
        ];
        _scaled =
        [
            new ScaledReader("m1", 40, TextStyle.Body),
            new ScaledReader("m2", 40, TextStyle.Body),
            new ScaledReader("m3", 40, TextStyle.LargeTitle),
            new ScaledReader("m4", 17, TextStyle.Caption),
            new ScaledReader("m5", 40, TextStyle.Body),
        ];
    }

    private static string F(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    protected override Element Body() => _mode switch
    {
        "env" => EnvironmentProbe(),
        "scaled" => ScaledProbe(),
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

    // E1 a built-in value set by a parent (changes on toggle), E2 .DynamicTypeSize, E3 layout direction and
    // locale, E4 an app key (changes on toggle), E5 a value that the reader sets on its own root (not seen),
    // E6 two writes in one chain (the first, inner one wins), E7 no write (the system value).
    private Element EnvironmentProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Children =
        [
            new Button("e.toggle") { Title = "Toggle", Action = () => _toggled = !_toggled },
            new VStack("e1.box") { Children = [new ComponentHost("e1.host", _readers[0])] }
                .Environment(EnvironmentValues.ColorScheme, _toggled ? ColorScheme.Light : ColorScheme.Dark),
            new VStack("e2.box") { Alignment = HorizontalAlignment.Leading, Children = [new ComponentHost("e2.host", _readers[1]), new Text("e2.text") { Value = "Aa" }] }
                .DynamicTypeSize(DynamicTypeSize.XxxLarge),
            new VStack("e3.box")
            {
                Children =
                [
                    new ComponentHost("e3.host", _readers[2]),
                    new HStack("e3.row") { Children = [new Text("e3.a") { Value = "A" }, new Text("e3.b") { Value = "B" }] },
                ],
            }.Environment(EnvironmentValues.LayoutDirection, LayoutDirection.RightToLeft).Environment(EnvironmentValues.Locale, "fr_FR"),
            new VStack("e4.box")
            {
                Alignment = HorizontalAlignment.Leading,
                Children =
                [
                    new ComponentHost("e4.host", _readers[3]),
                    new ComponentHost("e5.host", _readers[4]),
                    new VStack("e6.box") { Children = [new ComponentHost("e6.host", _readers[5])] }
                        .Environment(Accent, "inner").Environment(Accent, "outer"),
                ],
            }.Environment(Accent, _toggled ? "purple" : "green"),
            new ComponentHost("e7.host", _readers[6]),
            new Spacer("native.p37.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);

    // M1 the system size, M2 xSmall, M3 xxxLarge relative to largeTitle, M4 accessibility3 relative to
    // caption, M5 large, then accessibility5 after the toggle (the reader renders again).
    private Element ScaledProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 4,
        Children =
        [
            new Button("m.toggle") { Title = "Toggle", Action = () => _toggled = !_toggled },
            new ComponentHost("m1.host", _scaled[0]),
            new VStack("m2.box") { Children = [new ComponentHost("m2.host", _scaled[1])] }.DynamicTypeSize(DynamicTypeSize.XSmall),
            new VStack("m3.box") { Children = [new ComponentHost("m3.host", _scaled[2])] }.DynamicTypeSize(DynamicTypeSize.XxxLarge),
            new VStack("m4.box") { Children = [new ComponentHost("m4.host", _scaled[3])] }.DynamicTypeSize(DynamicTypeSize.Accessibility3),
            new VStack("m5.box") { Children = [new ComponentHost("m5.host", _scaled[4])] }
                .DynamicTypeSize(_toggled ? DynamicTypeSize.Accessibility5 : DynamicTypeSize.Large),
            new Spacer("native.p37.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);
}

/// <summary>A child component with a ScaledMetric value (-NextScreen p37scaled), as a Swift view with
/// <c>@ScaledMetric(relativeTo:)</c>.</summary>
internal sealed class ScaledReader : Component
{
    private readonly string _id;
    private readonly double _value;
    private readonly TextStyle _style;

    public ScaledReader(string id, double value, TextStyle style)
    {
        _id = id;
        _value = value;
        _style = style;
    }

    protected override Element Body()
    {
        var metric = ScaledMetric(_value, _style);
        return new VStack(_id)
        {
            Alignment = HorizontalAlignment.Leading,
            Children = [new Text(_id + ".value") { Value = metric.ToString("0.00", CultureInfo.InvariantCulture) }],
        };
    }
}

/// <summary>A child component that shows environment values and its render count (-NextScreen p37env).</summary>
internal sealed class EnvReader : Component
{
    private readonly string _id;
    private readonly Func<EnvReader, string> _describe;
    private readonly string? _ownAccent;
    private int _renders;

    public EnvReader(string id, Func<EnvReader, string> describe, string? ownAccent)
    {
        _id = id;
        _describe = describe;
        _ownAccent = ownAccent;
    }

    public T Read<T>(EnvironmentKey<T> key) => EnvironmentValue(key);

    protected override Element Body()
    {
        _renders++;
        var root = new VStack(_id)
        {
            Alignment = HorizontalAlignment.Leading,
            Children = [new Text(_id + ".value") { Value = _describe(this) }, new Text(_id + ".renders") { Value = $"{_renders}" }],
        };
        return _ownAccent is null ? root : root.Environment(Parity37Screen.Accent, _ownAccent);
    }
}
