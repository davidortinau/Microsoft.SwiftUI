// EXPECT: CS0534
// CONTRACT: an app cannot make a new native kind by subclassing Element; the kinds come from the schema.
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal sealed class MyKind : Element { public MyKind() : base("k") { } }
