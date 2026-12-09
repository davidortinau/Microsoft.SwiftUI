using System.Globalization;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next.Elements;

// Generic C# adapters for the SwiftUI values that modifier arguments use. C# has no SwiftUI types,
// so each value is a small record struct that writes a spec string; Modifiers.swift parses the
// spec back into the same SwiftUI value. They add no behavior: Color.Red is SwiftUI Color.red,
// Shape.Capsule is Capsule(), and Font.Title.Bold() is Font.title.bold().

/// <summary>Resolves SwiftUI's single-value scale call in C#.</summary>
public static class ScaleEffectModifiers
{
    /// <summary>
    /// Scales both axes uniformly. The one-argument adapter avoids ambiguity between the
    /// generated uniform and per-axis overloads when their optional arguments are omitted.
    /// </summary>
    public static T ScaleEffect<T>(this T element, double s) where T : Element =>
        ElementModifiers.ScaleEffect(element, s: s, anchor: null);
}

/// <summary>One SwiftUI view modifier with its arguments. Generated per schema modifier.</summary>
public abstract record Modifier
{
    private protected Modifier() { }

    internal abstract NXTModifier ToNative(ModifierTarget target);

    /// <summary>The estimated bytes of the native factory arguments (see <see cref="NextPayloadCounters.ModifierBytes"/>).</summary>
    internal abstract long PayloadBytes { get; }

    /// <summary>The view content of a modifier that takes a SwiftUI view builder, or null.</summary>
    internal virtual Element[]? SlotElements => null;

    /// <summary>False for a C#-only modifier (an app environment value), which is not sent to SwiftUI.</summary>
    internal virtual bool IsNative => true;

    /// <summary>
    /// View content is the same when it has the same keys and element types in the same order. Its
    /// values do not matter here: the reconciler patches them into the mounted slot nodes.
    /// </summary>
    private protected static bool SameSlot(Element[] left, Element[] right) =>
        left.Length == right.Length
        && left.Zip(right).All(pair => pair.First.Key == pair.Second.Key && pair.First.GetType() == pair.Second.GetType());
}

/// <summary>
/// Where a modifier sits: the mounted element and the index of the modifier in its chain. A modifier
/// with a C# action (for example <c>OnTapGesture</c>) gives the native closure from <see cref="Action{T}"/>.
/// The closure runs the action of the modifier at the same index on the current element, as an event
/// handler does, and then renders the component. Thus a new lambda on each render is not sent again.
/// </summary>
internal readonly struct ModifierTarget
{
    private readonly WeakReference<Mounted> _mounted;
    private readonly int _index;
    private readonly NXTNode[] _slot;

    internal ModifierTarget(Mounted mounted, int index, NXTNode[] slot)
    {
        _mounted = new WeakReference<Mounted>(mounted);
        _index = index;
        _slot = slot;
        Key = mounted.Element.Key;
    }

    /// <summary>The key of the element that has this modifier, for diagnostic lines.</summary>
    internal string Key { get; }

    /// <summary>The mounted native nodes of the view content of this modifier.</summary>
    internal NXTNode[] Slot() => _slot;

    internal Action Action<T>(Func<T, Action> select) where T : Modifier
    {
        var mounted = _mounted;
        var index = _index;
        return () => Mounted.Invoke(mounted, current =>
        {
            var modifiers = current.Element.Modifiers;
            if (index < modifiers.Count && modifiers[index] is T modifier)
                select(modifier)();
        });
    }

    /// <summary>
    /// A closure for an internal modifier (for example the environment reader). It runs the C# callback
    /// and does not render: the callback decides whether a render is necessary.
    /// </summary>
    internal Action<TValue> Callback<T, TValue>(Func<T, Action<TValue>> select) where T : Modifier
    {
        var mounted = _mounted;
        var index = _index;
        return value =>
        {
            if (!mounted.TryGetTarget(out var current))
                return;
            var modifiers = current.Element.Modifiers;
            if (index < modifiers.Count && modifiers[index] is T modifier)
                select(modifier)(value);
        };
    }

    /// <summary>The same as <see cref="Action{T}"/> for a SwiftUI closure that gives a value.</summary>
    internal Action<TValue> Action<T, TValue>(Func<T, Action<TValue>> select) where T : Modifier
    {
        var mounted = _mounted;
        var index = _index;
        return value => Mounted.Invoke(mounted, current =>
        {
            var modifiers = current.Element.Modifiers;
            if (index < modifiers.Count && modifiers[index] is T modifier)
                select(modifier)(value);
        });
    }
}

/// <summary>SwiftUI <c>Edge.Set</c>: a set of edges of a view.</summary>
[Flags]
public enum EdgeSet
{
    /// <summary>No edge (SwiftUI <c>[]</c>).</summary>
    None = 0,
    /// <summary>SwiftUI <c>.top</c>.</summary>
    Top = 1,
    /// <summary>SwiftUI <c>.leading</c>.</summary>
    Leading = 2,
    /// <summary>SwiftUI <c>.bottom</c>.</summary>
    Bottom = 4,
    /// <summary>SwiftUI <c>.trailing</c>.</summary>
    Trailing = 8,
    /// <summary>SwiftUI <c>.horizontal</c> (leading and trailing).</summary>
    Horizontal = Leading | Trailing,
    /// <summary>SwiftUI <c>.vertical</c> (top and bottom).</summary>
    Vertical = Top | Bottom,
    /// <summary>SwiftUI <c>.all</c>.</summary>
    All = Top | Leading | Bottom | Trailing,
}

/// <summary>SwiftUI <c>Color</c>. Use it where SwiftUI takes a Color or any ShapeStyle.</summary>
public readonly record struct Color
{
    private Color(string spec) => Spec = spec;

    internal string Spec { get; }

    /// <summary>SwiftUI <c>Color.red</c>.</summary>
    public static Color Red => new("red");
    /// <summary>SwiftUI <c>Color.orange</c>.</summary>
    public static Color Orange => new("orange");
    /// <summary>SwiftUI <c>Color.yellow</c>.</summary>
    public static Color Yellow => new("yellow");
    /// <summary>SwiftUI <c>Color.green</c>.</summary>
    public static Color Green => new("green");
    /// <summary>SwiftUI <c>Color.mint</c>.</summary>
    public static Color Mint => new("mint");
    /// <summary>SwiftUI <c>Color.teal</c>.</summary>
    public static Color Teal => new("teal");
    /// <summary>SwiftUI <c>Color.cyan</c>.</summary>
    public static Color Cyan => new("cyan");
    /// <summary>SwiftUI <c>Color.blue</c>.</summary>
    public static Color Blue => new("blue");
    /// <summary>SwiftUI <c>Color.indigo</c>.</summary>
    public static Color Indigo => new("indigo");
    /// <summary>SwiftUI <c>Color.purple</c>.</summary>
    public static Color Purple => new("purple");
    /// <summary>SwiftUI <c>Color.pink</c>.</summary>
    public static Color Pink => new("pink");
    /// <summary>SwiftUI <c>Color.brown</c>.</summary>
    public static Color Brown => new("brown");
    /// <summary>SwiftUI <c>Color.white</c>.</summary>
    public static Color White => new("white");
    /// <summary>SwiftUI <c>Color.gray</c>.</summary>
    public static Color Gray => new("gray");
    /// <summary>SwiftUI <c>Color.black</c>.</summary>
    public static Color Black => new("black");
    /// <summary>SwiftUI <c>Color.clear</c>.</summary>
    public static Color Clear => new("clear");
    /// <summary>SwiftUI <c>Color.primary</c>.</summary>
    public static Color Primary => new("primary");
    /// <summary>SwiftUI <c>Color.secondary</c>.</summary>
    public static Color Secondary => new("secondary");
    /// <summary>SwiftUI <c>Color.accentColor</c>.</summary>
    public static Color AccentColor => new("accentColor");

    /// <summary>SwiftUI <c>Color(.sRGB, red:, green:, blue:, opacity:)</c>. Each value is 0 to 1.</summary>
    public static Color FromRgb(double red, double green, double blue, double opacity = 1) =>
        new(FormattableString.Invariant($"rgb:{red},{green},{blue},{opacity}"));

    /// <summary>A color from "#RRGGBB" or "#RRGGBBAA" (sRGB). An invalid value draws as clear.</summary>
    public static Color FromHex(string hex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hex);
        return new(hex.StartsWith('#') ? hex : "#" + hex);
    }

    /// <summary>
    /// A color with one value in light mode and one in dark mode, as an asset catalog color or
    /// <c>Color(UIColor { traits in ... })</c> in Swift.
    /// </summary>
    public static Color Dynamic(Color light, Color dark) => new($"dynamic:{light.Spec}|{dark.Spec}");

    /// <summary>SwiftUI <c>color.opacity(_:)</c>.</summary>
    public Color Opacity(double opacity) =>
        new(FormattableString.Invariant($"op:{opacity}:{Spec}"));

    /// <inheritdoc/>
    public override string ToString() => Spec ?? "";
}

/// <summary>
/// SwiftUI <c>ShapeStyle</c>: a color, a hierarchical or semantic style, or a material. A
/// <see cref="Color"/> converts to a ShapeStyle.
/// </summary>
public readonly record struct ShapeStyle
{
    private ShapeStyle(string spec) => Spec = spec;

    internal string Spec { get; }

    /// <summary>A color as a shape style.</summary>
    public static implicit operator ShapeStyle(Color color) => new(color.Spec);

    /// <summary>A SwiftUI linear gradient as a shape style.</summary>
    public static implicit operator ShapeStyle(LinearGradient gradient) => new(gradient.Spec);

    /// <summary>SwiftUI <c>HierarchicalShapeStyle.primary</c>.</summary>
    public static ShapeStyle Primary => new("style:primary");
    /// <summary>SwiftUI <c>HierarchicalShapeStyle.secondary</c>.</summary>
    public static ShapeStyle Secondary => new("style:secondary");
    /// <summary>SwiftUI <c>HierarchicalShapeStyle.tertiary</c>.</summary>
    public static ShapeStyle Tertiary => new("style:tertiary");
    /// <summary>SwiftUI <c>HierarchicalShapeStyle.quaternary</c>.</summary>
    public static ShapeStyle Quaternary => new("style:quaternary");
    /// <summary>SwiftUI <c>HierarchicalShapeStyle.quinary</c>.</summary>
    public static ShapeStyle Quinary => new("style:quinary");
    /// <summary>SwiftUI <c>TintShapeStyle.tint</c>.</summary>
    public static ShapeStyle Tint => new("style:tint");
    /// <summary>SwiftUI <c>ForegroundStyle.foreground</c>.</summary>
    public static ShapeStyle Foreground => new("style:foreground");
    /// <summary>SwiftUI <c>BackgroundStyle.background</c>.</summary>
    public static ShapeStyle Background => new("style:background");
    /// <summary>SwiftUI <c>SeparatorShapeStyle.separator</c>.</summary>
    public static ShapeStyle Separator => new("style:separator");
    /// <summary>SwiftUI <c>Material.ultraThinMaterial</c>.</summary>
    public static ShapeStyle UltraThinMaterial => new("material:ultraThin");
    /// <summary>SwiftUI <c>Material.thinMaterial</c>.</summary>
    public static ShapeStyle ThinMaterial => new("material:thin");
    /// <summary>SwiftUI <c>Material.regularMaterial</c>.</summary>
    public static ShapeStyle RegularMaterial => new("material:regular");
    /// <summary>SwiftUI <c>Material.thickMaterial</c>.</summary>
    public static ShapeStyle ThickMaterial => new("material:thick");
    /// <summary>SwiftUI <c>Material.ultraThickMaterial</c>.</summary>
    public static ShapeStyle UltraThickMaterial => new("material:ultraThick");
    /// <summary>SwiftUI <c>Material.bar</c>.</summary>
    public static ShapeStyle Bar => new("material:bar");

    /// <inheritdoc/>
    public override string ToString() => Spec ?? "";
}

/// <summary>SwiftUI <c>Font.TextStyle</c>.</summary>
public enum TextStyle
{
    /// <summary>SwiftUI <c>.body</c>.</summary>
    Body,
    /// <summary>SwiftUI <c>.largeTitle</c>.</summary>
    LargeTitle,
    /// <summary>SwiftUI <c>.title</c>.</summary>
    Title,
    /// <summary>SwiftUI <c>.title2</c>.</summary>
    Title2,
    /// <summary>SwiftUI <c>.title3</c>.</summary>
    Title3,
    /// <summary>SwiftUI <c>.headline</c>.</summary>
    Headline,
    /// <summary>SwiftUI <c>.subheadline</c>.</summary>
    Subheadline,
    /// <summary>SwiftUI <c>.callout</c>.</summary>
    Callout,
    /// <summary>SwiftUI <c>.footnote</c>.</summary>
    Footnote,
    /// <summary>SwiftUI <c>.caption</c>.</summary>
    Caption,
    /// <summary>SwiftUI <c>.caption2</c>.</summary>
    Caption2,
}

/// <summary>SwiftUI <c>Font.Design</c>.</summary>
public enum FontDesign
{
    /// <summary>SwiftUI <c>.default</c>.</summary>
    Default,
    /// <summary>SwiftUI <c>.serif</c>.</summary>
    Serif,
    /// <summary>SwiftUI <c>.rounded</c>.</summary>
    Rounded,
    /// <summary>SwiftUI <c>.monospaced</c>.</summary>
    Monospaced,
}

/// <summary>
/// SwiftUI <c>AttributedString.LineHeight</c>, for the <c>LineHeight</c> modifier (iOS 26 and macOS 26
/// or later; earlier systems ignore it).
/// </summary>
public readonly record struct LineHeight
{
    private LineHeight(string spec) => Spec = spec;

    internal string Spec { get; }

    /// <summary>SwiftUI <c>.variable</c>.</summary>
    public static LineHeight Variable => new("variable");
    /// <summary>SwiftUI <c>.normal</c>.</summary>
    public static LineHeight Normal => new("normal");
    /// <summary>SwiftUI <c>.tight</c>.</summary>
    public static LineHeight Tight => new("tight");
    /// <summary>SwiftUI <c>.loose</c>.</summary>
    public static LineHeight Loose => new("loose");

    /// <summary>SwiftUI <c>.multiple(factor:)</c>: the line height as a multiple of the font size.</summary>
    public static LineHeight Multiple(double factor) => new(FormattableString.Invariant($"multiple:{factor}"));

    /// <summary>SwiftUI <c>.leading(increase:)</c>.</summary>
    public static LineHeight Leading(double increase) => new(FormattableString.Invariant($"leading:{increase}"));

    /// <summary>SwiftUI <c>.exact(points:)</c>.</summary>
    public static LineHeight Exact(double points) => new(FormattableString.Invariant($"exact:{points}"));
}

/// <summary>SwiftUI <c>EdgeInsets(top:leading:bottom:trailing:)</c>, for <c>Padding(EdgeInsets)</c>.</summary>
public readonly record struct EdgeInsets(double Top = 0, double Leading = 0, double Bottom = 0, double Trailing = 0)
{
    internal string Spec => FormattableString.Invariant($"{Top},{Leading},{Bottom},{Trailing}");
}

/// <summary>SwiftUI <c>Font</c>. Chain the methods as in Swift: <c>Font.Title.Bold()</c>.</summary>
public readonly record struct Font
{
    // A FontWeight is kept as its number after this marker and is named in Spec, when the modifier is
    // sent. Then an undefined value is reported with the element key, and once for each change.
    private const char WeightMarker = '\0';

    private Font(string raw) => _raw = raw;

    private readonly string _raw;

    internal string Spec => _raw is null || _raw.IndexOf(WeightMarker) < 0 ? _raw! : ResolveWeights(_raw);

    private static string ResolveWeights(string raw)
    {
        var text = new global::System.Text.StringBuilder(raw.Length);
        var start = 0;
        for (var marker = raw.IndexOf(WeightMarker); marker >= 0; marker = raw.IndexOf(WeightMarker, start))
        {
            text.Append(raw, start, marker - start);
            var end = raw.IndexOf(';', marker);
            if (end < 0) end = raw.Length;
            var value = int.Parse(raw.AsSpan(marker + 1, end - marker - 1), global::System.Globalization.CultureInfo.InvariantCulture);
            text.Append(((FontWeight)value).Spec());
            start = end;
        }
        return text.Append(raw, start, raw.Length - start).ToString();
    }

    /// <summary>SwiftUI <c>Font.largeTitle</c>.</summary>
    public static Font LargeTitle => System(TextStyle.LargeTitle);
    /// <summary>SwiftUI <c>Font.title</c>.</summary>
    public static Font Title => System(TextStyle.Title);
    /// <summary>SwiftUI <c>Font.title2</c>.</summary>
    public static Font Title2 => System(TextStyle.Title2);
    /// <summary>SwiftUI <c>Font.title3</c>.</summary>
    public static Font Title3 => System(TextStyle.Title3);
    /// <summary>SwiftUI <c>Font.headline</c>.</summary>
    public static Font Headline => System(TextStyle.Headline);
    /// <summary>SwiftUI <c>Font.subheadline</c>.</summary>
    public static Font Subheadline => System(TextStyle.Subheadline);
    /// <summary>SwiftUI <c>Font.body</c>.</summary>
    public static Font Body => System(TextStyle.Body);
    /// <summary>SwiftUI <c>Font.callout</c>.</summary>
    public static Font Callout => System(TextStyle.Callout);
    /// <summary>SwiftUI <c>Font.footnote</c>.</summary>
    public static Font Footnote => System(TextStyle.Footnote);
    /// <summary>SwiftUI <c>Font.caption</c>.</summary>
    public static Font Caption => System(TextStyle.Caption);
    /// <summary>SwiftUI <c>Font.caption2</c>.</summary>
    public static Font Caption2 => System(TextStyle.Caption2);

    /// <summary>SwiftUI <c>Font.system(_ style:, design:)</c>.</summary>
    public static Font System(TextStyle style, FontDesign design = FontDesign.Default) =>
        new($"style:{Name(style)}:{Name(design)}");

    /// <summary>SwiftUI <c>Font.system(size:, design:)</c>.</summary>
    public static Font System(double size, FontDesign design = FontDesign.Default) =>
        new(FormattableString.Invariant($"system:{size}:{Name(design)}"));

    /// <summary>
    /// SwiftUI <c>Font.custom(_ name:, size:, relativeTo:)</c>. With no text style, the size scales
    /// relative to body text, as <c>Font.custom(_:size:)</c> does.
    /// </summary>
    public static Font Custom(string name, double size, TextStyle? relativeTo = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Contains(WeightMarker)) throw new ArgumentException("A font name cannot contain a NUL character.", nameof(name));
        var head = FormattableString.Invariant($"custom:{name}:{size}");
        return new(relativeTo is { } style ? $"{head}:{Name(style)}" : head);
    }

    /// <summary>SwiftUI <c>Font.custom(_ name:, fixedSize:)</c>. The size does not scale.</summary>
    public static Font CustomFixedSize(string name, double fixedSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Contains(WeightMarker)) throw new ArgumentException("A font name cannot contain a NUL character.", nameof(name));
        return new(FormattableString.Invariant($"fixed:{name}:{fixedSize}"));
    }

    /// <summary>
    /// SwiftUI <c>Font(_ font: CTFont)</c>, for a CTFont made from a descriptor with
    /// <c>kCTFontNameAttribute</c> set to <paramref name="name"/> and
    /// <c>kCTFontCascadeListAttribute</c> set to <paramref name="cascadeList"/>, in order.
    /// CoreText draws characters that the named font cannot draw with the first cascade font that
    /// can. The size does not scale with dynamic type. <c>Bold()</c> and <c>Weight(...)</c> do not change
    /// the cascade faces, so put the bold face itself in the list, for example
    /// <c>"AppleSDGothicNeo-Bold"</c>. If the main font has only one face, such as Neucha, they
    /// do not change its glyphs either.
    /// </summary>
    /// <param name="name">The PostScript or family name of the font.</param>
    /// <param name="size">The point size.</param>
    /// <param name="cascadeList">PostScript names of the fallback fonts, for example
    /// <c>"AppleSDGothicNeo-Bold"</c>.</param>
    public static Font CTFont(string name, double size, params IReadOnlyList<string> cascadeList)
    {
        ValidateFontName(name, nameof(name));
        if (!double.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), size, "The size must be finite and greater than zero.");
        ArgumentNullException.ThrowIfNull(cascadeList);
        foreach (var fallback in cascadeList)
            ValidateFontName(fallback, nameof(cascadeList));
        return new(FormattableString.Invariant($"ctfont:{name}:{size}:{string.Join(',', cascadeList)}"));
    }

    private static void ValidateFontName(string name, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, parameter);
        if (name.AsSpan().IndexOfAny(":,;") >= 0)
            throw new ArgumentException("A font name cannot contain ':', ',' or ';'.", parameter);
    }

    /// <summary>SwiftUI <c>font.weight(_:)</c>.</summary>
    public Font Weight(FontWeight weight) =>
        new(FormattableString.Invariant($"{_raw};weight={WeightMarker}{(int)weight}"));

    /// <summary>SwiftUI <c>font.bold()</c>.</summary>
    public Font Bold() => new(_raw + ";bold");

    /// <summary>SwiftUI <c>font.italic()</c>.</summary>
    public Font Italic() => new(_raw + ";italic");

    /// <summary>SwiftUI <c>font.monospacedDigit()</c>.</summary>
    public Font MonospacedDigit() => new(_raw + ";monospacedDigit");

    /// <summary>SwiftUI <c>font.monospaced()</c>.</summary>
    public Font Monospaced() => new(_raw + ";monospaced");

    private static string Name(TextStyle style) => style switch
    {
        TextStyle.LargeTitle => "largeTitle",
        TextStyle.Title => "title",
        TextStyle.Title2 => "title2",
        TextStyle.Title3 => "title3",
        TextStyle.Headline => "headline",
        TextStyle.Subheadline => "subheadline",
        TextStyle.Callout => "callout",
        TextStyle.Footnote => "footnote",
        TextStyle.Caption => "caption",
        TextStyle.Caption2 => "caption2",
        _ => "body",
    };

    private static string Name(FontDesign design) => design switch
    {
        FontDesign.Serif => "serif",
        FontDesign.Rounded => "rounded",
        FontDesign.Monospaced => "monospaced",
        _ => "default",
    };

    /// <inheritdoc/>
    public override string ToString()
    {
        using (NextDiagnostics.Property("", quiet: true))
            return Spec ?? "";
    }
}

/// <summary>SwiftUI <c>RoundedCornerStyle</c>.</summary>
public enum RoundedCornerStyle
{
    /// <summary>The SwiftUI default for the shape (no style argument).</summary>
    Automatic,
    /// <summary>SwiftUI <c>.circular</c>.</summary>
    Circular,
    /// <summary>SwiftUI <c>.continuous</c>.</summary>
    Continuous,
}

/// <summary>
/// A SwiftUI shape: <c>Rectangle()</c>, <c>RoundedRectangle</c>, <c>Capsule()</c>, <c>Circle()</c>,
/// <c>Ellipse()</c> or <c>UnevenRoundedRectangle</c>. Use it with ClipShape, ContentShape and
/// Background(style, in:), or make a shape view with Fill, Stroke or StrokeBorder.
/// </summary>
public readonly record struct Shape
{
    private Shape(string spec) => Spec = spec;

    internal string Spec { get; }

    /// <summary>SwiftUI <c>Rectangle()</c>.</summary>
    public static Shape Rectangle => new("rect");
    /// <summary>SwiftUI <c>Capsule()</c>.</summary>
    public static Shape Capsule => new("capsule");
    /// <summary>SwiftUI <c>Circle()</c>.</summary>
    public static Shape Circle => new("circle");
    /// <summary>SwiftUI <c>Ellipse()</c>.</summary>
    public static Shape Ellipse => new("ellipse");

    /// <summary>SwiftUI <c>RoundedRectangle(cornerRadius:, style:)</c>.</summary>
    public static Shape RoundedRectangle(double cornerRadius, RoundedCornerStyle style = RoundedCornerStyle.Automatic) =>
        new(FormattableString.Invariant($"rounded:{cornerRadius}") + StyleSuffix(style));

    /// <summary>SwiftUI <c>UnevenRoundedRectangle(topLeadingRadius:, bottomLeadingRadius:, bottomTrailingRadius:, topTrailingRadius:, style:)</c>.</summary>
    public static Shape UnevenRoundedRectangle(double topLeadingRadius = 0, double bottomLeadingRadius = 0,
        double bottomTrailingRadius = 0, double topTrailingRadius = 0,
        RoundedCornerStyle style = RoundedCornerStyle.Automatic) =>
        new(FormattableString.Invariant(
            $"uneven:{topLeadingRadius},{bottomLeadingRadius},{bottomTrailingRadius},{topTrailingRadius}") + StyleSuffix(style));

    /// <summary>SwiftUI <c>shape.fill(_ style:)</c>.</summary>
    public ShapeView Fill(ShapeStyle style) => new($"fill;{style.Spec};{Spec}");

    /// <summary>SwiftUI <c>shape.stroke(_ style:, lineWidth:)</c>. The line is centered on the edge.</summary>
    public ShapeView Stroke(ShapeStyle style, double lineWidth = 1) =>
        new(FormattableString.Invariant($"stroke;{lineWidth};") + $"{style.Spec};{Spec}");

    /// <summary>SwiftUI <c>shape.strokeBorder(_ style:, lineWidth:)</c>. The line is inside the edge.</summary>
    public ShapeView StrokeBorder(ShapeStyle style, double lineWidth = 1) =>
        new(FormattableString.Invariant($"strokeBorder;{lineWidth};") + $"{style.Spec};{Spec}");

    private static string StyleSuffix(RoundedCornerStyle style) => style switch
    {
        RoundedCornerStyle.Circular => ":circular",
        RoundedCornerStyle.Continuous => ":continuous",
        _ => "",
    };

    /// <inheritdoc/>
    public override string ToString() => Spec ?? "";
}

/// <summary>A filled or stroked SwiftUI shape view, for Background(view) and Overlay(view).</summary>
public readonly record struct ShapeView
{
    internal ShapeView(string spec) => Spec = spec;

    internal string Spec { get; }

    /// <summary>
    /// SwiftUI <c>shapeView.shadow(color:radius:x:y:)</c>: a shadow of the shape view only. In a background,
    /// <c>.Background(Shape.RoundedRectangle(12).Fill(Color.White).Shadow(8))</c> gives the card a shadow and
    /// does not put a shadow on the content, as <c>.background(RoundedRectangle(cornerRadius: 12).fill(.white).shadow(radius: 8))</c>
    /// does in Swift. A null color uses the SwiftUI default color.
    /// </summary>
    public ShapeView Shadow(double radius, Color? color = null, double x = 0, double y = 0) =>
        new(FormattableString.Invariant($"shadow;{radius},{x},{y};") + $"{color?.Spec};{Spec}");

    /// <inheritdoc/>
    public override string ToString() => Spec ?? "";
}
