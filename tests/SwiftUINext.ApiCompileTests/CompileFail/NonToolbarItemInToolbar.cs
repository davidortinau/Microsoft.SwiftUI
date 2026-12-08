// EXPECT: CS-REJECT
// CONTRACT (G5 invalid element combination): a Toolbar contains ToolbarItem children only.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toolbar("k") { Children = [new Slider("s")] }; }
