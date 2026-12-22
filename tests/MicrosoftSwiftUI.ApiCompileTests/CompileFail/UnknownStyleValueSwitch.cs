// EXPECT: MSUI1004
// CONTRACT (G5 unknown property value, nonconstant): each constant arm of a switch expression must be a
// Picker.Style value. "wheel" is not one.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case { internal static Element Make(int mode) => new Picker("k") { Style = mode switch { 0 => "menu", 1 => "segmented", _ => "wheel" } }; }
