using System.Collections;
using CoreGraphics;
using Foundation;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>
/// SwiftUI <c>Layout</c>: a container layout that you write. Override <see cref="SizeThatFits"/> and
/// <see cref="PlaceSubviews"/> as Swift code implements <c>sizeThatFits(proposal:subviews:cache:)</c> and
/// <c>placeSubviews(in:proposal:subviews:cache:)</c>, and show it with a <see cref="CustomLayout"/>.
/// </summary>
/// <remarks>
/// <para>Generic C# adapter. In Swift the layout value is the view (<c>FlowLayout(spacing: 6) { ... }</c>);
/// in C# a <see cref="CustomLayout"/> element holds the layout and the children
/// (<c>new CustomLayout("tags") { Layout = new FlowLayout(6), Children = [...] }</c>).</para>
/// <para>SwiftUI calls both methods synchronously in its layout pass, on the main thread. Read only the
/// layout's own values and the subviews there; do not change component state. Use a record (or override
/// Equals) for the layout values: a layout that is not equal to the previous one makes SwiftUI lay out the
/// children again, as a changed Swift Layout value does. There is no cache parameter (Swift's
/// <c>Cache = Void</c>).</para>
/// </remarks>
/// <example>
/// <code>
/// sealed record FlowLayout(double Spacing) : Layout
/// {
///     public override CGSize SizeThatFits(ProposedViewSize proposal, LayoutSubviews subviews) { ... }
///     public override void PlaceSubviews(CGRect bounds, ProposedViewSize proposal, LayoutSubviews subviews)
///     {
///         foreach (var subview in subviews)
///             subview.Place(new CGPoint(x, y), UnitPoint.TopLeading, ProposedViewSize.Unspecified);
///     }
/// }
/// </code>
/// </example>
public abstract record Layout
{
    /// <summary>SwiftUI <c>sizeThatFits(proposal:subviews:cache:)</c>: the size of the container for a proposal.</summary>
    public abstract CGSize SizeThatFits(ProposedViewSize proposal, LayoutSubviews subviews);

    /// <summary>SwiftUI <c>placeSubviews(in:proposal:subviews:cache:)</c>: place each subview in <paramref name="bounds"/>.</summary>
    public abstract void PlaceSubviews(CGRect bounds, ProposedViewSize proposal, LayoutSubviews subviews);
}

/// <summary>SwiftUI <c>ProposedViewSize</c>. A null width or height is <c>nil</c> (the ideal size), as in Swift.</summary>
public readonly record struct ProposedViewSize(double? Width, double? Height)
{
    /// <summary>SwiftUI <c>.unspecified</c>: nil width and height (the ideal size).</summary>
    public static ProposedViewSize Unspecified => new(null, null);

    /// <summary>SwiftUI <c>.zero</c>: the minimum size.</summary>
    public static ProposedViewSize Zero => new(0, 0);

    /// <summary>SwiftUI <c>.infinity</c>: the maximum size.</summary>
    public static ProposedViewSize Infinity => new(double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>SwiftUI <c>ProposedViewSize(_ size: CGSize)</c>.</summary>
    public ProposedViewSize(CGSize size) : this(size.Width, size.Height) { }

    /// <summary>SwiftUI <c>replacingUnspecifiedDimensions(by:)</c>. The default is 10 x 10, as in Swift.</summary>
    public CGSize ReplacingUnspecifiedDimensions(CGSize? by = null)
    {
        var size = by ?? new CGSize(10, 10);
        return new CGSize(Width ?? size.Width, Height ?? size.Height);
    }

    internal static ProposedViewSize FromNative(double width, double height) =>
        new(double.IsNaN(width) ? null : width, double.IsNaN(height) ? null : height);
}

/// <summary>SwiftUI <c>UnitPoint</c>: a point in a view, as fractions of its width and height.</summary>
public readonly record struct UnitPoint(double X, double Y)
{
    internal string Spec => double.IsFinite(X) && double.IsFinite(Y)
        ? FormattableString.Invariant($"{X},{Y}")
        : throw new ArgumentOutOfRangeException(nameof(UnitPoint), "Anchor coordinates must be finite.");

    /// <summary>SwiftUI <c>.topLeading</c> (0, 0).</summary>
    public static UnitPoint TopLeading => new(0, 0);
    /// <summary>SwiftUI <c>.top</c> (0.5, 0).</summary>
    public static UnitPoint Top => new(0.5, 0);
    /// <summary>SwiftUI <c>.topTrailing</c> (1, 0).</summary>
    public static UnitPoint TopTrailing => new(1, 0);
    /// <summary>SwiftUI <c>.leading</c> (0, 0.5).</summary>
    public static UnitPoint Leading => new(0, 0.5);
    /// <summary>SwiftUI <c>.center</c> (0.5, 0.5).</summary>
    public static UnitPoint Center => new(0.5, 0.5);
    /// <summary>SwiftUI <c>.trailing</c> (1, 0.5).</summary>
    public static UnitPoint Trailing => new(1, 0.5);
    /// <summary>SwiftUI <c>.bottomLeading</c> (0, 1).</summary>
    public static UnitPoint BottomLeading => new(0, 1);
    /// <summary>SwiftUI <c>.bottom</c> (0.5, 1).</summary>
    public static UnitPoint Bottom => new(0.5, 1);
    /// <summary>SwiftUI <c>.bottomTrailing</c> (1, 1).</summary>
    public static UnitPoint BottomTrailing => new(1, 1);
}

/// <summary>
/// SwiftUI <c>LayoutSubviews</c>: the children of a <see cref="CustomLayout"/>, in order. It is valid only
/// during the call of <see cref="Layout.SizeThatFits"/> or <see cref="Layout.PlaceSubviews"/> that gets it.
/// </summary>
public sealed class LayoutSubviews : IReadOnlyList<LayoutSubview>
{
    private readonly NXTLayoutSubviews _native;

    internal LayoutSubviews(NXTLayoutSubviews native)
    {
        _native = native;
        Count = (int)native.Count;
    }

    /// <summary>The number of subviews.</summary>
    public int Count { get; }

    /// <summary>The subview at <paramref name="index"/>.</summary>
    public LayoutSubview this[int index] =>
        (uint)index < (uint)Count ? new LayoutSubview(_native, index) : throw new ArgumentOutOfRangeException(nameof(index));

    /// <inheritdoc />
    public IEnumerator<LayoutSubview> GetEnumerator()
    {
        for (var index = 0; index < Count; index++)
            yield return new LayoutSubview(_native, index);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>SwiftUI <c>LayoutSubview</c>: one child of a <see cref="CustomLayout"/>.</summary>
public readonly struct LayoutSubview
{
    private readonly NXTLayoutSubviews _native;
    private readonly int _index;

    internal LayoutSubview(NXTLayoutSubviews native, int index)
    {
        _native = native;
        _index = index;
    }

    /// <summary>SwiftUI <c>sizeThatFits(_:)</c>: the size of the subview for a proposal.</summary>
    public CGSize SizeThatFits(ProposedViewSize proposal) =>
        _native.SizeThatFits(_index, proposal.Width ?? double.NaN, proposal.Height ?? double.NaN);

    /// <summary>
    /// SwiftUI <c>place(at:anchor:proposal:)</c>: put the <paramref name="anchor"/> point of the subview at
    /// <paramref name="position"/>, at the size that it chooses for <paramref name="proposal"/>.
    /// </summary>
    public void Place(CGPoint position, UnitPoint anchor, ProposedViewSize proposal) =>
        _native.Place(_index, position.X, position.Y, anchor.X, anchor.Y,
            proposal.Width ?? double.NaN, proposal.Height ?? double.NaN);

    /// <summary>SwiftUI <c>place(at:anchor:proposal:)</c> with the default anchor <c>.topLeading</c>.</summary>
    public void Place(CGPoint position, ProposedViewSize proposal) => Place(position, UnitPoint.TopLeading, proposal);
}

/// <summary>The native delegate of a CustomLayout: it calls the C# layout.</summary>
internal sealed class LayoutBridge : NSObject, INXTLayoutDelegate
{
    private readonly Layout _layout;

    internal LayoutBridge(Layout layout) => _layout = layout;

    [Export("sizeThatFitsWidth:height:subviews:")]
    public CGSize SizeThatFits(double width, double height, NXTLayoutSubviews subviews) =>
        _layout.SizeThatFits(ProposedViewSize.FromNative(width, height), new LayoutSubviews(subviews));

    [Export("placeSubviewsInBounds:width:height:subviews:")]
    public void PlaceSubviews(CGRect bounds, double width, double height, NXTLayoutSubviews subviews) =>
        _layout.PlaceSubviews(bounds, ProposedViewSize.FromNative(width, height), new LayoutSubviews(subviews));
}
