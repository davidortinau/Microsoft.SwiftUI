// EXPECT: CS-REJECT
// CONTRACT (G5 invalid element/modifier combination): .TextFieldStyle applies to a TextField, not to a Toggle.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toggle("k").TextFieldStyle(TextFieldStyle.Plain); }
