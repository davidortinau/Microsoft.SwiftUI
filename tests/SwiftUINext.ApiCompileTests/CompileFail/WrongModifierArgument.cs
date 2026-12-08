// EXPECT: CS1503
// CONTRACT: a modifier accepts only its schema argument type (Opacity takes a double).
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k").Opacity("half"); }
