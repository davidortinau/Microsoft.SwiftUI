// EXPECT: CS-REJECT
// CONTRACT (G5 invalid element/modifier combination): .ListStyle applies to a List or Form, not to a Text.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k") { Value = "x" }.ListStyle(ListStyle.Plain); }
