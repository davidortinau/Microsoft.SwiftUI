using System.Globalization;
using CoreGraphics;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p37geo: the .37 onGeometryChange probes G1-G3. -SwiftUIScreen p37env: the Environment
// adapter probes E1-E7. -SwiftUIScreen p37scaled: the ScaledMetric probes M1-M5. The plain SwiftUI probe app (PlainProbe, -Probe geo / env) has the same views
// and modifiers in Swift.
internal sealed class Parity37Screen : Component
{
    /// <summary>An app environment key, as a Swift EnvironmentKey with the default "blue".</summary>
    internal static readonly EnvironmentKey<string> Accent = new("accent", "blue");

    private readonly string _mode;
    private string _size;
    private string _frame;
    private string _amount = "";
    private bool _long;
    private bool _toggled;
    private bool _hideBar;
    private bool _shift;
    private int _chainTaps;
    private int _taps;
    private int _presses;
    private readonly EnvReader[] _readers;
    private readonly ScaledReader[] _scaled;
    private readonly LateReader _late = new();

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
        "btnstyle" => ButtonStyleProbe(),
        "layout" => LayoutProbe(),
        "extras" => ExtrasProbe(),
        "symbol" => SymbolProbe(),
        _ => GeometryProbe(),
    };

    // B1-B5: the same ProbeStyle as the plain app, applied to a button, a disabled button, a destructive
    // button, and a container.
    private Element ButtonStyleProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 8,
        Children =
        [
            new Text("b.taps") { Value = $"taps={_taps}" },
            new Text("b.presses") { Value = $"presses={_presses}" },
            new Button("b1") { Title = "Tap", Action = () => _taps += 1 }.ButtonStyle(new ProbeStyle(() => _presses += 1)),
            new Button("b2") { Title = "Off", Action = () => _taps += 100 }.Disabled(true).ButtonStyle(new ProbeStyle(() => _presses += 100)),
            new Button("b3") { Title = "Delete", Role = "destructive", Action = () => { } }.ButtonStyle(new ProbeStyle(() => { })),
            new VStack("b4.stack")
            {
                Children = [new Button("b4") { Title = "Inner", Action = () => _taps += 10 }, new Button("b5") { Title = "Remove", Role = "destructive", Action = () => { } }],
            }
                .ButtonStyle(new ProbeStyle(() => { })),
            new Spacer("native.p37.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);

    private static readonly string[] ChipWords =
        ["Espresso", "Latte", "Flat white", "Mocha", "Cortado", "Ristretto", "Lungo", "Cold brew", "Macchiato", "Pour over"];

    // T1-T2 toolbarVisibility(.hidden, for: .tabBar), C1-C2 compositingGroup, S1-S3 a shadow on a shape view,
    // on the whole card, and on a composited card. The plain app (-Probe extras) has the same views in Swift.
    private Element ExtrasProbe() => new Tabs("native.p37.tabs")
    {
        Selection = "x.tab.one",
        Children =
        [
            new Tab("x.tab.one")
            {
                Title = "One",
                Symbol = "1.circle",
                Children = [ExtrasContent().ToolbarVisibility(_hideBar ? Visibility.Hidden : Visibility.Automatic, ToolbarPlacement.TabBar)],
            },
            new Tab("x.tab.two") { Title = "Two", Symbol = "2.circle", Children = [new Text("x.two") { Value = "Two" }] },
        ],
    };

    private static readonly Color ProbeRed = Color.FromRgb(1, 0, 0);
    private static readonly Color ProbeBlue = Color.FromRgb(0, 0, 1);

    private static Element Square(string key, Color color) =>
        new Text(key) { Value = "" }.Frame(width: 60, height: 60).Background(color);

    private static Element Pair(string key) => new HStack(key) { Spacing = -30, Children = [Square(key + ".a", ProbeRed), Square(key + ".b", ProbeBlue)] };

    // Y1-Y3: a Symbol with no color or size inherits the foreground style, font and tint of its parent, as a
    // plain Image(systemName:) (PlainProbe "symbol" has the same views).
    private Element SymbolProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 8,
        Children =
        [
            new Text("y.1") { Value = "Y1" },
            new Button("y1.button") { Action = () => { }, Children = [new Symbol("y1.symbol") { Name = "star.fill" }] }
                .ForegroundStyle(Color.White).Font(Font.Title3).Padding(12).Background(ProbeBlue),
            new Text("y.2") { Value = "Y2" },
            new HStack("y2.stack") { Children = [new Symbol("y2.symbol") { Name = "star.fill" }] }
                .Font(Font.LargeTitle).ForegroundStyle(ProbeRed),
            new Text("y.3") { Value = "Y3" },
            new Button("y3.button") { Action = () => { }, Children = [new Symbol("y3.symbol") { Name = "star.fill" }] }.Tint(ProbeRed),
            new Text("y.end") { Value = "End" },
        ],
    }.Padding(16).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading).Background(Color.FromRgb(0.9, 0.9, 0.9));

    // R1: an app environment value (C# only, not sent to SwiftUI) added before OnTapGesture moves the tap
    // to a new chain index. A tap must still count after the shift. Microsoft.SwiftUI-only regression check.
    private Element ShiftedTapper()
    {
        Element tapper = new Text("r1.taps") { Value = $"chainTaps={_chainTaps}" };
        if (_shift)
            tapper = tapper.Environment(Accent, "shifted");
        return tapper.OnTapGesture(() => _chainTaps += 1);
    }

    private static Element Card(string key) => new Text(key) { Value = "Card" }.Font(Font.LargeTitle).Bold().Padding(16);

    private Element ExtrasContent() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 8,
        Children =
        [
            new Button("x.hide") { Title = "Hide bar", Action = () => _hideBar = !_hideBar },
            new Text("x.c1") { Value = "C1" },
            Pair("c1").Opacity(0.5),
            new Text("x.c2") { Value = "C2" },
            Pair("c2").CompositingGroup().Opacity(0.5),
            new Text("x.s1") { Value = "S1" },
            Card("s1.text").Background(Shape.RoundedRectangle(12).Fill(Color.White).Shadow(0, ProbeRed, 0, 6)),
            new Text("x.s2") { Value = "S2" },
            Card("s2.text").Background(Shape.RoundedRectangle(12).Fill(Color.White)).Shadow(0, ProbeRed, 0, 6),
            new Text("x.s3") { Value = "S3" },
            Card("s3.text").Background(Shape.RoundedRectangle(12).Fill(Color.White)).CompositingGroup().Shadow(0, ProbeRed, 0, 6),
            new Text("x.end") { Value = "End" },
            new TextField("k1") { Placeholder = "Amount", Value = _amount, Changed = v => _amount = v }.KeyboardType(KeyboardType.DecimalPad),
            new HStack("r1.row") { Spacing = 12, Children = [new Button("r1.shift") { Title = "Shift", Action = () => _shift = !_shift }, ShiftedTapper()] },
        ],
    }.Padding(16).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading).Background(Color.FromRgb(0.9, 0.9, 0.9));

    // L1-L4: the same FlowLayout as the plain app (ProbeFlowLayout), 30 chips at widths 320 and 200, and a
    // spacing change (a layout value that is not equal must lay out the chips again).
    private Element LayoutProbe() => new VStack("native.p37")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 8,
        Children =
        [
            new HStack("l.buttons")
            {
                Children =
                [
                    new Button("l.wide") { Title = "Narrow", Action = () => _long = !_long },
                    new Button("l.spacing") { Title = "Spacing", Action = () => _toggled = !_toggled },
                ],
            },
            new Text("l.size") { Value = _size },
            new CustomLayout("l.flow")
            {
                Layout = new ProbeFlowLayout(_toggled ? 10 : 4),
                Children = [.. Enumerable.Range(0, 30).Select(i => new Text($"c{i}") { Value = $"{ChipWords[i % 10]} {i}" }.Padding(EdgeSet.Horizontal, 6))],
            }
                .OnGeometryChange((CGSize s) => _size = $"{F(s.Width)}x{F(s.Height)}")
                .Frame(width: _long ? 200 : 320, alignment: Alignment.Leading),
            new Spacer("native.p37.spacer"),
        ],
    }.Padding(EdgeSet.Top, 60).Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading);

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
            new ComponentHost("e8.host", _late),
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

/// <summary>A child component with a ScaledMetric value (-SwiftUIScreen p37scaled), as a Swift view with
/// <c>@ScaledMetric(relativeTo:)</c>.</summary>
/// <summary>The ButtonStyle of the B1-B5 probes, as ProbeStyle in the plain app.</summary>
internal sealed class ProbeStyle : ButtonStyle
{
    private readonly Action _onPress;

    public ProbeStyle(Action onPress) => _onPress = onPress;

    public override Element MakeBody(ButtonStyleConfiguration configuration) => new HStack("style")
    {
        Spacing = 8,
        Children =
        [
            configuration.Label,
            new Text("style.enabled") { Value = configuration.IsEnabled ? "enabled" : "disabled" },
            new Text("style.role") { Value = configuration.Role is "" ? "none" : configuration.Role },
            .. configuration.IsPressed
                ? new Element[] { new Text("style.pressed") { Value = "pressed" }.OnGeometryChange((CGSize _) => _onPress()) }
                : [],
        ],
    }.Padding(12).Background(Color.Blue.Opacity(configuration.IsPressed ? 0.5 : 1));
}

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

/// <summary>
/// E8: reads the color scheme only after "e8.read" is tapped, as a SwiftUI view whose body starts to use an
/// @Environment property. The field below must keep its focus and text (the same view identity).
/// </summary>
internal sealed class LateReader : Component
{
    private bool _read;
    private string _text = "";

    protected override Element Body() => new VStack("e8")
    {
        Alignment = HorizontalAlignment.Leading,
        Children =
        [
            new Text("e8.value") { Value = _read ? "scheme=" + (EnvironmentValue(EnvironmentValues.ColorScheme) == ColorScheme.Dark ? "dark" : "light") : "none" },
            new Button("e8.read") { Title = "Read", Action = () => _read = true },
            new TextField("e8.field") { Placeholder = "Late", Value = _text, Changed = v => _text = v },
        ],
    };
}

/// <summary>A child component that shows environment values and its render count (-SwiftUIScreen p37env).</summary>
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

/// The FlowLayout of the plain probe app (ProbeFlowLayout in App.swift), written with the C# Layout adapter.
internal sealed record ProbeFlowLayout(double Spacing) : Layout
{
    public override CGSize SizeThatFits(ProposedViewSize proposal, LayoutSubviews subviews)
    {
        var maxWidth = proposal.Width ?? double.PositiveInfinity;
        double x = 0, y = 0, row = 0, width = 0;
        foreach (var subview in subviews)
        {
            var size = subview.SizeThatFits(ProposedViewSize.Unspecified);
            if (x > 0 && x + size.Width > maxWidth) { y += row + Spacing; x = 0; row = 0; }
            x += size.Width;
            width = Math.Max(width, x);
            x += Spacing;
            row = Math.Max(row, size.Height);
        }
        return new CGSize(width, y + row);
    }

    public override void PlaceSubviews(CGRect bounds, ProposedViewSize proposal, LayoutSubviews subviews)
    {
        double x = 0, y = 0, row = 0;
        foreach (var subview in subviews)
        {
            var size = subview.SizeThatFits(ProposedViewSize.Unspecified);
            if (x > 0 && x + size.Width > bounds.Width) { y += row + Spacing; x = 0; row = 0; }
            subview.Place(new CGPoint(bounds.X + x, bounds.Y + y), UnitPoint.TopLeading, ProposedViewSize.Unspecified);
            x += size.Width + Spacing;
            row = Math.Max(row, size.Height);
        }
    }
}
