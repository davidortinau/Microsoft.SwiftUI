using System.Collections.Immutable;
using Foundation;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next.Elements;

// Generic C# adapter for the SwiftUI environment. C# has no property wrappers or key paths, so a key
// is an object and the two SwiftUI forms become two calls:
//
//   Swift                                         C#
//   .environment(\.colorScheme, .dark)            .Environment(EnvironmentValues.ColorScheme, ColorScheme.Dark)
//   @Environment(\.colorScheme) var scheme        var scheme = EnvironmentValue(EnvironmentValues.ColorScheme);
//   struct AccentKey: EnvironmentKey { ... }      static readonly EnvironmentKey<string> Accent = new("accent", "blue");
//   .environment(\.accent, "green")               .Environment(Accent, "green")
//
// A value applies to the view and its children, and the first (innermost) .Environment in a chain wins,
// as in SwiftUI. A component reads the value at the place where its ComponentHost is, so a value that
// its own Body sets on its root is not seen, as a SwiftUI view does not see its own .environment.

/// <summary>A key for a value in the SwiftUI environment. See <see cref="EnvironmentKey{T}"/>.</summary>
public abstract class EnvironmentKey : IEquatable<EnvironmentKey>
{
    private protected EnvironmentKey(string name, bool builtIn)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        BuiltIn = builtIn;
    }

    /// <summary>The name of the key. Two app keys with the same name and value type are the same key.</summary>
    public string Name { get; }

    internal bool BuiltIn { get; }
    internal abstract Type ValueType { get; }
    internal abstract object? DefaultObject { get; }

    /// <summary>The value from a native environment report (see NextEnvironmentReader), for a built-in key.</summary>
    internal virtual object? ParseNative(string text) => null;

    public bool Equals(EnvironmentKey? other) =>
        other is not null && other.Name == Name && other.BuiltIn == BuiltIn && other.ValueType == ValueType;

    public override bool Equals(object? obj) => Equals(obj as EnvironmentKey);

    public override int GetHashCode() => HashCode.Combine(Name, BuiltIn, ValueType);
}

/// <summary>
/// A key for a value of type <typeparamref name="T"/> in the SwiftUI environment (SwiftUI
/// <c>EnvironmentKey</c>). Make an app key once, in a static readonly field, with its default value:
/// <c>static readonly EnvironmentKey&lt;string&gt; Accent = new("accent", "blue");</c>. Set it with
/// <see cref="EnvironmentModifiers.Environment{TElement, T}"/> and read it in a component Body with
/// <see cref="Component.EnvironmentValue{T}"/>. The built-in keys are in <see cref="EnvironmentValues"/>.
/// </summary>
/// <remarks>
/// An app key is carried by the C# component tree only: native SwiftUI views do not read it, as they do
/// not read an app's custom key in Swift. Values are compared with <see cref="object.Equals(object?)"/>
/// to decide whether a component that reads the key renders again, so use immutable values.
/// </remarks>
public class EnvironmentKey<T> : EnvironmentKey
{
    private readonly Func<T> _default;

    /// <summary>Makes an app key with a name and the value that a view gets when no parent sets the key.</summary>
    public EnvironmentKey(string name, T defaultValue) : base(name, false) => _default = () => defaultValue;

    private protected EnvironmentKey(string name, Func<T> defaultValue) : base(name, true) => _default = defaultValue;

    /// <summary>The value that a view gets when no parent sets the key.</summary>
    public T DefaultValue => _default();

    internal override Type ValueType => typeof(T);
    internal override object? DefaultObject => DefaultValue;

    /// <summary>The native SwiftUI modifier for a built-in key, or null for an app key (C# only).</summary>
    internal virtual Modifier? NativeWriter(T value) => null;
}

/// <summary>
/// The built-in SwiftUI environment values that C# can set and read (SwiftUI <c>EnvironmentValues</c>).
/// A set value is the SwiftUI <c>.environment(\.key, value)</c> modifier, so native views use it. A read
/// value is the native SwiftUI value at the component, so it includes system settings and parent views.
/// </summary>
public static class EnvironmentValues
{
    /// <summary>SwiftUI <c>\.colorScheme</c>: light or dark.</summary>
    public static EnvironmentKey<ColorScheme> ColorScheme { get; } = new BuiltInKey<ColorScheme>(
        "colorScheme", NativeDefaults.ColorScheme, value => value == "dark" ? Elements.ColorScheme.Dark : Elements.ColorScheme.Light,
        value => new EnvironmentColorSchemeModifier(value));

    /// <summary>SwiftUI <c>\.dynamicTypeSize</c>: the Dynamic Type size (text scale).</summary>
    public static EnvironmentKey<DynamicTypeSize> DynamicTypeSize { get; } = new BuiltInKey<DynamicTypeSize>(
        "dynamicTypeSize", NativeDefaults.DynamicTypeSize, NativeDefaults.ParseDynamicTypeSize,
        value => new EnvironmentDynamicTypeSizeModifier(value));

    /// <summary>SwiftUI <c>\.layoutDirection</c>: left to right or right to left.</summary>
    public static EnvironmentKey<LayoutDirection> LayoutDirection { get; } = new BuiltInKey<LayoutDirection>(
        "layoutDirection", NativeDefaults.LayoutDirection,
        value => value == "rightToLeft" ? Elements.LayoutDirection.RightToLeft : Elements.LayoutDirection.LeftToRight,
        value => new EnvironmentLayoutDirectionModifier(value));

    /// <summary>SwiftUI <c>\.locale</c>, as a Locale identifier (for example <c>fr_FR</c>).</summary>
    public static EnvironmentKey<string> Locale { get; } = new BuiltInKey<string>(
        "locale", NativeDefaults.Locale, value => value, value => new EnvironmentLocaleModifier(value));

    private sealed class BuiltInKey<T>(string name, Func<T> current, Func<string, T> parse, Func<T, Modifier> writer)
        : EnvironmentKey<T>(name, current)
    {
        internal override object? ParseNative(string text) => parse(text);
        internal override Modifier? NativeWriter(T value) => writer(value);
    }
}

/// <summary>The SwiftUI <c>.environment(_:_:)</c> modifier for any element.</summary>
public static class EnvironmentModifiers
{
    /// <summary>
    /// Sets an environment value for the element and its children (SwiftUI <c>.environment(\.key, value)</c>).
    /// It is a modifier in the ordered chain: the first <c>Environment</c> for a key in a chain wins, as the
    /// innermost <c>.environment</c> does in SwiftUI. Child components read it with
    /// <see cref="Component.EnvironmentValue{T}"/>.
    /// </summary>
    /// <remarks>
    /// A built-in key (<see cref="EnvironmentValues"/>) adds the native SwiftUI modifier. An app key is C# only.
    /// On a <see cref="ComponentHost"/>, a built-in key also applies to the native views of the component.
    /// </remarks>
    public static TElement Environment<TElement, T>(this TElement element, EnvironmentKey<T> key, T value)
        where TElement : Element
    {
        ArgumentNullException.ThrowIfNull(key);
        return (TElement)element.WithModifier(key.NativeWriter(value) ?? new AppEnvironmentModifier(key, value));
    }
}

/// <summary>An app environment value. It has no native modifier; the reconciler carries it to child components.</summary>
internal sealed record AppEnvironmentModifier(EnvironmentKey Key, object? Value) : Modifier
{
    internal override bool IsNative => false;
    internal override long PayloadBytes => 0;
    internal override NXTModifier ToNative(ModifierTarget target) =>
        throw new InvalidOperationException("An app environment value has no native modifier.");
}

/// <summary>The environment values that the C# tree sets, as the reconciler carries them down.</summary>
internal static class EnvironmentChain
{
    internal static readonly ImmutableDictionary<EnvironmentKey, object?> Empty =
        ImmutableDictionary<EnvironmentKey, object?>.Empty;

    /// <summary>
    /// The environment below the modifiers of a chain after <paramref name="after"/> (children: -1). The
    /// first write of a key in the chain wins, as the innermost SwiftUI .environment does.
    /// </summary>
    internal static ImmutableDictionary<EnvironmentKey, object?> Below(
        ImmutableDictionary<EnvironmentKey, object?> outer, IReadOnlyList<Modifier> modifiers, int after = -1)
    {
        var result = outer;
        for (var index = modifiers.Count - 1; index > after; index--)
        {
            if (Write(modifiers[index]) is { } write)
                result = result.SetItem(write.Key, write.Value);
        }
        return result;
    }

    private static (EnvironmentKey Key, object? Value)? Write(Modifier modifier) => modifier switch
    {
        AppEnvironmentModifier app => (app.Key, app.Value),
        EnvironmentColorSchemeModifier value => (EnvironmentValues.ColorScheme, value.Value),
        EnvironmentDynamicTypeSizeModifier value => (EnvironmentValues.DynamicTypeSize, value.Value),
        DynamicTypeSizeModifier value => (EnvironmentValues.DynamicTypeSize, value.Size),
        EnvironmentLayoutDirectionModifier value => (EnvironmentValues.LayoutDirection, value.Value),
        EnvironmentLocaleModifier value => (EnvironmentValues.Locale, value.Value),
        _ => null,
    };

    /// <summary>
    /// Parses a NextEnvironmentReader report: name=value pairs separated by ';'. The locale is the last
    /// pair, and its value is the rest of the report, because a locale identifier can contain ';'
    /// (for example <c>th_TH@calendar=buddhist;numbers=thai</c>).
    /// </summary>
    internal static Dictionary<string, string> ParseReport(string report)
    {
        var values = new Dictionary<string, string>();
        var locale = report.StartsWith("locale=", StringComparison.Ordinal) ? 0 : report.IndexOf(";locale=", StringComparison.Ordinal);
        if (locale >= 0)
        {
            var start = report.IndexOf('=', locale) + 1;
            values["locale"] = report[start..];
            report = report[..locale];
        }
        foreach (var parts in report.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(pair => pair.Split('=', 2)))
        {
            if (parts.Length == 2)
                values[parts[0]] = parts[1];
        }
        return values;
    }
}

/// <summary>
/// The current system values of the built-in keys, used for the first render of a component before the
/// native reader reports. The reader then corrects them, so a wrong guess costs one more render.
/// </summary>
internal static class NativeDefaults
{
    internal static ColorScheme ColorScheme()
    {
#if __IOS__
        return UIKit.UIScreen.MainScreen.TraitCollection.UserInterfaceStyle == UIKit.UIUserInterfaceStyle.Dark
            ? Elements.ColorScheme.Dark : Elements.ColorScheme.Light;
#else
        var name = AppKit.NSApplication.SharedApplication.EffectiveAppearance.Name;
        return name.ToString().Contains("Dark", StringComparison.Ordinal) ? Elements.ColorScheme.Dark : Elements.ColorScheme.Light;
#endif
    }

    internal static DynamicTypeSize DynamicTypeSize()
    {
#if __IOS__
        // The trait collection gives the UIContentSizeCategory string constant.
        return (UIKit.UIScreen.MainScreen.TraitCollection.PreferredContentSizeCategory ?? "") switch
        {
            "UICTContentSizeCategoryXS" => Elements.DynamicTypeSize.XSmall,
            "UICTContentSizeCategoryS" => Elements.DynamicTypeSize.Small,
            "UICTContentSizeCategoryM" => Elements.DynamicTypeSize.Medium,
            "UICTContentSizeCategoryXL" => Elements.DynamicTypeSize.XLarge,
            "UICTContentSizeCategoryXXL" => Elements.DynamicTypeSize.XxLarge,
            "UICTContentSizeCategoryXXXL" => Elements.DynamicTypeSize.XxxLarge,
            "UICTContentSizeCategoryAccessibilityM" => Elements.DynamicTypeSize.Accessibility1,
            "UICTContentSizeCategoryAccessibilityL" => Elements.DynamicTypeSize.Accessibility2,
            "UICTContentSizeCategoryAccessibilityXL" => Elements.DynamicTypeSize.Accessibility3,
            "UICTContentSizeCategoryAccessibilityXXL" => Elements.DynamicTypeSize.Accessibility4,
            "UICTContentSizeCategoryAccessibilityXXXL" => Elements.DynamicTypeSize.Accessibility5,
            _ => Elements.DynamicTypeSize.Large,
        };
#else
        return Elements.DynamicTypeSize.Large;
#endif
    }

    internal static DynamicTypeSize ParseDynamicTypeSize(string text) =>
        Enum.GetValues<DynamicTypeSize>().FirstOrDefault(value => value.Spec() == text, Elements.DynamicTypeSize.Large);

    internal static LayoutDirection LayoutDirection()
    {
#if __IOS__
        return UIKit.UIApplication.SharedApplication.UserInterfaceLayoutDirection == UIKit.UIUserInterfaceLayoutDirection.RightToLeft
            ? Elements.LayoutDirection.RightToLeft : Elements.LayoutDirection.LeftToRight;
#else
        return AppKit.NSApplication.SharedApplication.UserInterfaceLayoutDirection == AppKit.NSUserInterfaceLayoutDirection.RightToLeft
            ? Elements.LayoutDirection.RightToLeft : Elements.LayoutDirection.LeftToRight;
#endif
    }

    internal static string Locale() => NSLocale.CurrentLocale.Identifier ?? "";

    /// <summary>The value of SwiftUI <c>@ScaledMetric(relativeTo:)</c>: the font metrics of the text style at the size.</summary>
    internal static double Scale(double value, TextStyle style, DynamicTypeSize size)
    {
#if __IOS__
        var category = size switch
        {
            Elements.DynamicTypeSize.XSmall => UIKit.UIContentSizeCategory.ExtraSmall,
            Elements.DynamicTypeSize.Small => UIKit.UIContentSizeCategory.Small,
            Elements.DynamicTypeSize.Medium => UIKit.UIContentSizeCategory.Medium,
            Elements.DynamicTypeSize.XLarge => UIKit.UIContentSizeCategory.ExtraLarge,
            Elements.DynamicTypeSize.XxLarge => UIKit.UIContentSizeCategory.ExtraExtraLarge,
            Elements.DynamicTypeSize.XxxLarge => UIKit.UIContentSizeCategory.ExtraExtraExtraLarge,
            Elements.DynamicTypeSize.Accessibility1 => UIKit.UIContentSizeCategory.AccessibilityMedium,
            Elements.DynamicTypeSize.Accessibility2 => UIKit.UIContentSizeCategory.AccessibilityLarge,
            Elements.DynamicTypeSize.Accessibility3 => UIKit.UIContentSizeCategory.AccessibilityExtraLarge,
            Elements.DynamicTypeSize.Accessibility4 => UIKit.UIContentSizeCategory.AccessibilityExtraExtraLarge,
            Elements.DynamicTypeSize.Accessibility5 => UIKit.UIContentSizeCategory.AccessibilityExtraExtraExtraLarge,
            _ => UIKit.UIContentSizeCategory.Large,
        };
        var textStyle = style switch
        {
            TextStyle.LargeTitle => UIKit.UIFontTextStyle.LargeTitle,
            TextStyle.Title => UIKit.UIFontTextStyle.Title1,
            TextStyle.Title2 => UIKit.UIFontTextStyle.Title2,
            TextStyle.Title3 => UIKit.UIFontTextStyle.Title3,
            TextStyle.Headline => UIKit.UIFontTextStyle.Headline,
            TextStyle.Subheadline => UIKit.UIFontTextStyle.Subheadline,
            TextStyle.Callout => UIKit.UIFontTextStyle.Callout,
            TextStyle.Footnote => UIKit.UIFontTextStyle.Footnote,
            TextStyle.Caption => UIKit.UIFontTextStyle.Caption1,
            TextStyle.Caption2 => UIKit.UIFontTextStyle.Caption2,
            _ => UIKit.UIFontTextStyle.Body,
        };
        using var traits = UIKit.UITraitCollection.Create(category);
        return new UIKit.UIFontMetrics(textStyle.GetConstant()!).GetScaledValue((nfloat)value, traits);
#else
        // macOS has no Dynamic Type: SwiftUI returns the value as written.
        return value;
#endif
    }
}
