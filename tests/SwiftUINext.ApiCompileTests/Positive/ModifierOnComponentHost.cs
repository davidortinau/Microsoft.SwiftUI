using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G5: a ComponentHost takes native modifiers. The runtime applies them to the component, as SwiftUI does
// for a custom View (Microsoft.SwiftUI 2153b22, Parity40 test8). A style reaches the views in the body.
internal static class ModifierOnComponentHost
{
    private sealed class Child : Component { protected override Element Body() => new Text("c"); }

    internal static Element Padded() => new ComponentHost("host.pad", new Child()).Padding(8);

    internal static Element Styled() =>
        new ComponentHost("host.style", new Child()).ButtonStyle(PrimitiveButtonStyle.Bordered).LabelStyle(LabelStyle.IconOnly);
}
