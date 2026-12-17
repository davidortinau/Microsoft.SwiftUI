// EXPECT: MSUI1001
// CONTRACT (G5 invalid element/modifier combination): .LabelStyle applies to a SwiftUI Label. MSUIToggleView
// draws a Text label (Views.g.swift MSUIToggleView), so a label style has no effect on a Toggle.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toggle("k") { Title = "x" }.LabelStyle(LabelStyle.IconOnly); }
