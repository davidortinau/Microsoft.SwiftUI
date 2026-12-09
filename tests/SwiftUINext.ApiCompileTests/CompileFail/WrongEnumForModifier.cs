// EXPECT: CS1503
// CONTRACT: an enum modifier accepts only its own enum (ListStyle does not take a TextFieldStyle).
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new List("k").ListStyle(TextFieldStyle.Plain); }
