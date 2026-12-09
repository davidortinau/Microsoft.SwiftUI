// EXPECT: CS0534
// CONTRACT: an app cannot make a new native kind by subclassing Element; the kinds come from the schema.
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal sealed class MyKind : Element { public MyKind() : base("k") { } }
