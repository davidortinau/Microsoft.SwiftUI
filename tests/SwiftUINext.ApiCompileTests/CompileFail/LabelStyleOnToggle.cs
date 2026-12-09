// EXPECT: NEXT1001
// CONTRACT (G5 invalid element/modifier combination): .LabelStyle applies to a SwiftUI Label. NXTToggleView
// draws a Text label (Views.g.swift NXTToggleView), so a label style has no effect on a Toggle.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toggle("k") { Title = "x" }.LabelStyle(LabelStyle.IconOnly); }
