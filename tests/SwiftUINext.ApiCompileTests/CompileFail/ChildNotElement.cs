// EXPECT: CS0029
// CONTRACT: children must be elements; a raw value is not a child.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new VStack("k") { Children = ["text"] }; }
