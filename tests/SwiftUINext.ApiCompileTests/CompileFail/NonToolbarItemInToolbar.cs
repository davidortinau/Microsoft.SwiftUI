// EXPECT: NEXT1003
// CONTRACT (G5 invalid element combination): a Toolbar has one content child, then ToolbarItem children only
// (schema Toolbar: "The first child is the content; the other children are ToolbarItem nodes").
// NOTE (G5 analyzer slice): the 17730c6 case had only [Slider], which is the content child and is valid.
// The case now adds a content child first, so the Slider is in an item position.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toolbar("k") { Children = [new Text("c") { Value = "content" }, new Slider("s")] }; }
