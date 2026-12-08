using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G4: inherited environment values. A parent sets a value with .Environment(key, value) (SwiftUI
// .environment(\.key, value)); a child component reads it with EnvironmentValue(key) (SwiftUI
// @Environment). App keys and built-in keys use the same typed API. The runtime inheritance is
// checked by Parity37 E1-E7.
internal static class EnvironmentKeys
{
    internal static readonly EnvironmentKey<string> Accent = new("compile.accent", "blue");
    internal static readonly EnvironmentKey<int> Depth = new("compile.depth", 0);
}

internal sealed class AccentReader : Component
{
    protected override Element Body()
    {
        string accent = EnvironmentValue(EnvironmentKeys.Accent);
        int depth = EnvironmentValue(EnvironmentKeys.Depth);
        ColorScheme scheme = EnvironmentValue(EnvironmentValues.ColorScheme);
        return new Text("env.reader") { Value = $"{accent} {depth} {scheme}" };
    }
}

internal sealed class EnvironmentParent : Component
{
    private readonly AccentReader _child = new();

    protected override Element Body() => new VStack("env.parent")
    {
        Children =
        [
            new VStack("env.inner") { Children = [new ComponentHost("env.host", _child)] }
                .Environment(EnvironmentKeys.Depth, 2),
        ],
    }
    .Environment(EnvironmentKeys.Accent, "red")
    .Environment(EnvironmentValues.ColorScheme, ColorScheme.Dark)
    .Environment(EnvironmentValues.LayoutDirection, LayoutDirection.RightToLeft);
}
