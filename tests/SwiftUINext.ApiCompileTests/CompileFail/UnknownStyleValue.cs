// EXPECT: CS-REJECT
// CONTRACT (G5 unknown property value): Tabs.Style has the schema values automatic/tabBarOnly/sidebarAdaptable;
// another value must not compile (the native side falls back to .automatic with no diagnostic).
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Tabs("k") { Style = "carousel" }; }
