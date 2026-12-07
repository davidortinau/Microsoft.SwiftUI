using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p26lineheight: LineHeight on Button, TextField, SecureField and TextEditor
// (SentenceStudio SourceUiStyle Button and Input roles use 1.5). Each control is shown without
// and with LineHeight; the test runs at a large Dynamic Type size, where the 44 pt minimum
// height does not hide the difference.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity26Screen : Component
{
    private string _text;
    private string _notes;

    public Parity26Screen()
    {
        _text = "Hello";
        _notes = "One\nTwo\nThree";
    }

    private HStack Pair(string name, Func<string, double, Element> make) => new($"native.p26.{name}")
    {
        Spacing = 8,
        Children = [make($"native.p26.{name}.normal", 0), make($"native.p26.{name}.tall", 1.5)],
    };

    protected override Element Body() => new NavigationStack("native.p26.stack")
    {
        Children =
        [
            new Scroll("native.p26.scroll")
            {
                Children =
                [
                    new VStack("native.p26.page")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 12,
                        Children =
                        [
                            Pair("button", (key, lh) => new Button(key) { Title = "Go" }
                                .ButtonStyle(PrimitiveButtonStyle.Bordered)
                                .LineHeight(lh > 0 ? LineHeight.Multiple(lh) : null)),
                            Pair("field", (key, lh) => new TextField(key)
                            {
                                Placeholder = "Name",
                                Value = _text,
                                LineHeight = lh,
                                Changed = v => SetState(() => _text = v),
                            }),
                            Pair("multiline", (key, lh) => new TextField(key)
                            {
                                Placeholder = "Notes",
                                Value = _notes,
                                Multiline = true,
                                LineHeight = lh,
                                Changed = v => SetState(() => _notes = v),
                            }),
                            Pair("secure", (key, lh) => new SecureField(key)
                            {
                                Placeholder = "Password",
                                Value = "secret",
                                LineHeight = lh,
                            }),
                            Pair("editor", (key, lh) => new TextEditor(key)
                            {
                                Placeholder = "Notes",
                                Value = _notes,
                                MinHeight = 320,
                                LineHeight = lh,
                                Changed = v => SetState(() => _notes = v),
                            }),
                        ],
                    }
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.p26.page"),
                ],
            },
        ],
    };
}
