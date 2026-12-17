// EXPECT: MSUI1001
// CONTRACT (G5 invalid element/modifier combination): .TextFieldStyle applies to a TextField, not to a Toggle.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make() => new Toggle("k").TextFieldStyle(TextFieldStyle.Plain); }
