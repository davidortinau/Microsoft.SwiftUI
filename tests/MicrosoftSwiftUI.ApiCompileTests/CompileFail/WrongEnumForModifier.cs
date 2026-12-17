// EXPECT: CS1503
// CONTRACT: an enum modifier accepts only its own enum (ListStyle does not take a TextFieldStyle).
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new List("k").ListStyle(TextFieldStyle.Plain); }
