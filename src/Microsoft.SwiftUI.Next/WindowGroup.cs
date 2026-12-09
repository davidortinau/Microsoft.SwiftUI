using Microsoft.SwiftUI.Next.Elements;

namespace Microsoft.SwiftUI.Next;

/// <summary>
/// A SwiftUI WindowGroup whose content is a C# component. Pass the scene to NextApplication.Run.
/// </summary>
public sealed record WindowGroup<TComponent> where TComponent : Component
{
    internal Func<TComponent> Create { get; }
    internal double? DefaultWidth { get; private init; }
    internal double? DefaultHeight { get; private init; }

    public WindowGroup(Func<TComponent> content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Create = content;
    }

    /// <summary>
    /// Sets the default window content size in points. SwiftUI can clamp it to the content's limits.
    /// A restored window keeps its saved size; this does not force the size after creation.
    /// Zero and negative finite dimensions are passed to SwiftUI, which clamps them as needed.
    /// </summary>
    public WindowGroup<TComponent> DefaultSize(double width, double height)
    {
        if (!double.IsFinite(width))
            throw new ArgumentOutOfRangeException(nameof(width), "Default width must be finite.");
        if (!double.IsFinite(height))
            throw new ArgumentOutOfRangeException(nameof(height), "Default height must be finite.");
        return this with { DefaultWidth = width, DefaultHeight = height };
    }
}
