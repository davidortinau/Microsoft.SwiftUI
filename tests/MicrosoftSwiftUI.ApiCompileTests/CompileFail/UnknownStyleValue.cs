// EXPECT: MSUI1004
// CONTRACT (G5 unknown property value): Tabs.Style has the schema values automatic/tabBarOnly/sidebarAdaptable;
// another value must not compile (the native side falls back to .automatic with no diagnostic).
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Tabs("k") { Style = "carousel" }; }
