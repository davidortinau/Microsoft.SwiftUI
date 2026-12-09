using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The sample owns its theme. The core Theme container is removed (G9, decision D5); a screen
// applies the same SwiftUI modifiers itself: a full-size root, .tint, .preferredColorScheme,
// .environment(\.locale), .dynamicTypeSize and .onGeometryChange.
internal static class SampleTheme
{
    public static Element Root(string key, params Element[] children) =>
        new VStack(key) { Spacing = 0, Children = children }
            .Frame(maxWidth: double.PositiveInfinity, maxHeight: double.PositiveInfinity);

    public static Color Tint(string light, string dark) =>
        Color.Dynamic(Color.FromHex(light), Color.FromHex(dark));

    // "light" and "dark" force a scheme; any other value follows the system.
    public static ColorScheme? Scheme(string name) => name switch
    {
        "light" => ColorScheme.Light,
        "dark" => ColorScheme.Dark,
        _ => null,
    };

    // The SwiftUI case name ("xSmall", "large", "accessibility3").
    public static string Name(DynamicTypeSize size)
    {
        var text = size.ToString();
        return char.ToLowerInvariant(text[0]) + text[1..];
    }

    public static DynamicTypeSize? Size(string name) =>
        name.Length > 0 && Enum.TryParse<DynamicTypeSize>(name, ignoreCase: true, out var size) ? size : null;
}
