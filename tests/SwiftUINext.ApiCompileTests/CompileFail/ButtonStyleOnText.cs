// EXPECT: NEXT1001
// CONTRACT (G5 invalid element/modifier combination): .ButtonStyle applies to a view that is a SwiftUI Button
// (Button, Menu, PhotosPicker, Toggle). NXTTextView is a Text and cannot contain a button.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k") { Value = "x" }.ButtonStyle(PrimitiveButtonStyle.Bordered); }
