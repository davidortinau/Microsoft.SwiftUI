// EXPECT: CS0411
// CONTRACT: an environment value must have the key's value type (Accent is EnvironmentKey<string>).
// NOTE: first run expected CS1503; the compiler rejects it earlier at generic type inference (CS0411).
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;
namespace MicrosoftSwiftUI.ApiCompileTests;
internal static class Case
{
    private static readonly EnvironmentKey<string> Accent = new("accent", "blue");
    internal static Element Make() => new VStack("k").Environment(Accent, 5);
}
