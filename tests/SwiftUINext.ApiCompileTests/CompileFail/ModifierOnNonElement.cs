// EXPECT: CS0311
// CONTRACT: modifiers apply only to elements (T : Element); a modifier on another type is a compile error.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static object Make() => "plain string".Padding(4); }
