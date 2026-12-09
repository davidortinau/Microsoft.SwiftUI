// EXPECT: NEXT1004
// CONTRACT (G5 unknown property value): Button.Role accepts "", destructive, cancel, close, and confirm;
// another value must not compile.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal static class Case { internal static Element Make() => new Button("k") { Role = "dismiss" }; }
