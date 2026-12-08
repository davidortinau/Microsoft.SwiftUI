// EXPECT: CS-REJECT
// CONTRACT (G5 invalid element combination): a TabView (Tabs) contains Tab children only.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Tabs("k") { Children = [new Text("t") { Value = "not a tab" }] }; }
