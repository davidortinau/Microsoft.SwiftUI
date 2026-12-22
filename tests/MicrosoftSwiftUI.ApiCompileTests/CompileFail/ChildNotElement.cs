// EXPECT: CS0029
// CONTRACT: children must be elements; a raw value is not a child.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new VStack("k") { Children = ["text"] }; }
