// EXPECT: CS-REJECT
// CONTRACT (G5 invalid element/modifier combination): a ComponentHost has no native modifiers
// (Reconciler.cs NEXT_MODIFIER_ERROR "Apply the modifiers to a view inside the component").
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
namespace SwiftUINext.ApiCompileTests;
internal sealed class Child : Component { protected override Element Body() => new Text("c"); }
internal static class Case { internal static Element Make() => new ComponentHost("k", new Child()).Padding(8); }
