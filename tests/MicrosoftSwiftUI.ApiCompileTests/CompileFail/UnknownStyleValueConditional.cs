// EXPECT: MSUI1004
// CONTRACT (G5 unknown property value, nonconstant): each constant branch of a conditional must be a
// Tabs.Style value. "carousel" is not one; the native side falls back to .automatic with no diagnostic.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make(bool wide) => new Tabs("k") { Style = wide ? "sidebarAdaptable" : "carousel" }; }
