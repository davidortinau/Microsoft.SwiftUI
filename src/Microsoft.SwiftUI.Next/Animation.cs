namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>SwiftUI Animation, with timing and repetition modifiers.</summary>
public readonly record struct Animation
{
    private readonly string? _spec;
    private Animation(string spec) => _spec = spec;
    internal string Spec => _spec ?? "default";

    public static Animation Default => new("default");
    public static Animation Linear(double duration = 0.35) => new(FormattableString.Invariant($"linear:{duration}"));
    public static Animation EaseIn(double duration = 0.35) => new(FormattableString.Invariant($"easeIn:{duration}"));
    public static Animation EaseOut(double duration = 0.35) => new(FormattableString.Invariant($"easeOut:{duration}"));
    public static Animation EaseInOut(double duration = 0.35) => new(FormattableString.Invariant($"easeInOut:{duration}"));
    public static Animation Spring(double response = 0.5, double dampingFraction = 0.825, double blendDuration = 0) =>
        new(FormattableString.Invariant($"spring:{response}:{dampingFraction}:{blendDuration}"));

    public Animation Delay(double delay) => new(FormattableString.Invariant($"{Spec};delay:{delay}"));
    public Animation Speed(double speed) => new(FormattableString.Invariant($"{Spec};speed:{speed}"));
    public Animation RepeatForever(bool autoreverses = true) => new($"{Spec};forever:{(autoreverses ? 1 : 0)}");
    public Animation RepeatCount(int repeatCount, bool autoreverses = true) =>
        new(FormattableString.Invariant($"{Spec};repeat:{repeatCount}:{(autoreverses ? 1 : 0)}"));
}

/// <summary>SwiftUI AnyTransition. Combine transitions as in SwiftUI.</summary>
public readonly record struct AnyTransition
{
    private readonly string? _spec;
    private AnyTransition(string spec) => _spec = spec;
    internal string Spec => _spec ?? "identity";
    public static AnyTransition Identity => new("identity");
    public static AnyTransition Opacity => new("opacity");
    public static AnyTransition Slide => new("slide");
    public static AnyTransition Scale => new("scale");
    public static AnyTransition Move(TransitionEdge edge) => new("move:" + edge.ToString().ToLowerInvariant());
    public AnyTransition Combined(AnyTransition other) => new($"{Spec}|{other.Spec}");
}

/// <summary>SwiftUI Edge for a move transition.</summary>
public enum TransitionEdge { Top, Leading, Bottom, Trailing }

internal sealed record AnimationValueState<T>(T Value, string Token);

internal sealed record EquatableAnimationModifier<T>(Animation? Animation, T Value) : Modifier
{
    internal override Native.NXTModifier ToNative(ModifierTarget target) =>
        new AnimationValueModifier(Animation, target.AnimationToken(Value)).ToNative(target);
}

public static class AnimationModifiers
{
    /// <summary>
    /// SwiftUI animation(_:value:). Values use EqualityComparer&lt;TValue&gt;.Default, not hashes
    /// or text. Use immutable values. Null animation disables animation for this value's changes.
    /// </summary>
    public static TElement Animation<TElement, TValue>(this TElement element, Animation? animation, TValue value)
        where TElement : Element =>
        (TElement)element.WithModifier(new EquatableAnimationModifier<TValue>(animation, value));
}
