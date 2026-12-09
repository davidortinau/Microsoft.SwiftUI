// EXPECT: CS8852
// CONTRACT: elements are immutable descriptions; a property cannot be set after the element is made.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() { var text = new Text("k"); text.Value = "x"; return text; } }
