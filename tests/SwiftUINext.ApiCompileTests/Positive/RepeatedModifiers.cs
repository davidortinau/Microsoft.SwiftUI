using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G4: repeated modifiers. SwiftUI allows the same modifier more than once in a chain
// (for example two paddings or two backgrounds); the C# API must allow it too.
internal static class RepeatedModifiers
{
    internal static Element TwoPaddings() =>
        new Text("repeat.a") { Value = "A" }.Padding(4).Background(Color.Red).Padding(12).Background(Color.Blue);

    internal static Element TwoFrames() =>
        new VStack("repeat.b") { Children = [new Spacer("repeat.b.s")] }.Frame(width: 100).Frame(maxWidth: double.PositiveInfinity);

    internal static Element ThreeOverlaysAndOpacities() =>
        new Circle("repeat.c")
            .Overlay(Color.Red).Opacity(0.9)
            .Overlay(Color.Blue).Opacity(0.8)
            .Overlay(Color.Red, Shape.Rectangle).Opacity(0.7);
}
