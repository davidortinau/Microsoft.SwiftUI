using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G5: style modifiers that the analyzer (NEXT1001) must accept. The kind is not known when the
// static type is Element, and a container can hold the styled kind, as in SwiftUI.
internal static class StyleOnContainer
{
    private static Element Rows() => new List("style.rows");

    internal static Element StyleOnElementTypedReceiver() => Rows().ListStyle(ListStyle.Plain);

    internal static Element StyleOnStackWithField() =>
        new VStack("style.stack") { Children = [new TextField("style.field")] }.TextFieldStyle(TextFieldStyle.Plain);
}
