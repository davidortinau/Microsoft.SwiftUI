using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G4: modifier order. The same modifiers in two orders are both valid C#, as in SwiftUI, where
// .padding().background() and .background().padding() are different views. The runtime order is
// checked by Parity36 O1-O6; this file checks that the API lets the app choose the order.
internal static class ModifierOrder
{
    internal static Element PaddingThenBackground() =>
        new Text("order.a") { Value = "A" }.Padding(8).Background(Color.Red);

    internal static Element BackgroundThenPadding() =>
        new Text("order.b") { Value = "B" }.Background(Color.Red).Padding(8);

    // The concrete type flows through the chain: a Text stays a Text after any modifier.
    internal static Text TypeIsKept() =>
        new Text("order.c") { Value = "C" }.Font(Font.Title).Bold().Opacity(0.5).Frame(maxWidth: double.PositiveInfinity);
}
