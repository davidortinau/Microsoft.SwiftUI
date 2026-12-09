using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class EditorProbe : Component
{
    private string _value = "";
    protected override Element Body() => new VStack("root")
    {
        Children = [
            new TextEditor("editor")
            {
                Placeholder = "Write notes", Value = _value, Changed = value => _value = value,
                AccessibilityText = System.Environment.GetEnvironmentVariable("EDITOR_LABEL") ?? ""
            }.Frame(height: 180),
            new Button("fill") { Title = "Fill editor", Action = () => _value = "Saved notes" },
            new Button("clear") { Title = "Clear editor", Action = () => _value = "" }
        ]
    }.Padding(20);
}
