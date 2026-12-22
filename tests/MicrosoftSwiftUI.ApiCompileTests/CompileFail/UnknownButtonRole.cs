// EXPECT: MSUI1004
// CONTRACT (G5 unknown property value): Button.Role accepts "", destructive, cancel, close, and confirm;
// another value must not compile.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Button("k") { Role = "dismiss" }; }
