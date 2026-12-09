using Foundation;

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
    /// <summary>SwiftUI spring(), which uses duration 0.5 and bounce 0.</summary>
    public static Animation Spring() => new("spring");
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

internal abstract record AnimationValue
{
    internal abstract bool SameValue(AnimationValue other);
}

internal sealed record AnimationValue<T>(T Value) : AnimationValue
{
    internal override bool SameValue(AnimationValue other) =>
        other is AnimationValue<T> typed && EqualityComparer<T>.Default.Equals(Value, typed.Value);
}

// SwiftUI retains the old and new values and decides when to compare them. Do not compare
// against the last managed patch: several patches can precede one SwiftUI update.
internal sealed class AnimationEqualityValue(AnimationValue value) : NSObject
{
    internal AnimationValue Value { get; } = value;
    public override bool IsEqual(NSObject? other) =>
        other is AnimationEqualityValue typed && Value.SameValue(typed.Value);
    public override nuint GetNativeHash() => 0;
}

internal sealed record EquatableAnimationModifier<T>(Animation? Animation, T Value) : Modifier
{
    internal override Native.NXTModifier ToNative(ModifierTarget target) =>
        new AnimationValueModifier(Animation, new AnimationEqualityValue(new AnimationValue<T>(Value))).ToNative(target);
    internal override long PayloadBytes => NextDiagnostics.Bytes(Animation?.Spec) + System.IntPtr.Size;
}

public static class AnimationModifiers
{
    /// <summary>
    /// SwiftUI animation(_:value:). Values use EqualityComparer&lt;TValue&gt;.Default, not hashes
    /// or text. Use immutable values. Equality runs during the SwiftUI update; Equals must be pure
    /// and must not throw. Null animation disables animation for this value's changes.
    /// </summary>
    public static TElement Animation<TElement, TValue>(this TElement element, Animation? animation, TValue value)
        where TElement : Element =>
        (TElement)element.WithModifier(new EquatableAnimationModifier<TValue>(animation, value));
}
