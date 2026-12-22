// EXPECT: CS1503
// CONTRACT: a modifier accepts only its schema argument type (Opacity takes a double).
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Text("k").Opacity("half"); }
