using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// Compile-only calls. The sample build fails if the public C# call shapes stop resolving.
internal static class ApiCompileFixtures
{
    // SwiftUI scaleEffect(_ s:) with a positional value. Without the one-argument adapter,
    // C# reports CS0121 between the uniform and per-axis overloads.
    internal static Text PositionalScaleEffect() => new Text("fixture.scale").ScaleEffect(1.5);
}
