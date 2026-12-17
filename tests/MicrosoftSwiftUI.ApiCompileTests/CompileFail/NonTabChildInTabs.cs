// EXPECT: MSUI1003
// CONTRACT (G5 invalid element combination): a TabView (Tabs) contains Tab children only.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Tabs("k") { Children = [new Text("t") { Value = "not a tab" }] }; }
