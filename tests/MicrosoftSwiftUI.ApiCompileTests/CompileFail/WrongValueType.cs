// EXPECT: CS0029
// CONTRACT: a property accepts only its schema value type (Text.Value is a string).
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k") { Value = 3 }; }
