// EXPECT: CS0117
// CONTRACT: an element has only its schema properties; an unknown property name is a compile error.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k") { Bogus = 1 }; }
