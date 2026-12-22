using System.Globalization;

namespace Microsoft.SwiftUI;

/// <summary>
/// Gets UI text from the app's localized strings. The app supplies the lookup (for example a
/// ResourceManager over its .resx files). Changing <see cref="Culture"/> renders all components again.
/// </summary>
public static class SwiftUILocalization
{
    private static Func<string, CultureInfo, string?>? lookup;

    public static event Action<CultureInfo>? CultureChanged;

    public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    public static void Configure(Func<string, CultureInfo, string?> stringLookup)
    {
        ArgumentNullException.ThrowIfNull(stringLookup);
        lookup = stringLookup;
    }

    /// <summary>The localized text for <paramref name="key"/>. A missing key is an error, not a silent fallback.</summary>
    public static string Text(string key)
    {
        var source = lookup ?? throw new InvalidOperationException("Call SwiftUILocalization.Configure before Text.");
        return source(key, Culture) ?? throw new KeyNotFoundException($"No localized string for '{key}' ({Culture.Name}).");
    }

    public static string Format(string key, params object?[] args) =>
        string.Format(Culture, Text(key), args);

    /// <summary>Sets the UI and formatting culture for the app and renders all mounted components.</summary>
    public static void SetCulture(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        if (culture.Equals(Culture))
            return;
        Culture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureChanged?.Invoke(culture);
        Elements.Component.RenderAll("culture");
    }
}
