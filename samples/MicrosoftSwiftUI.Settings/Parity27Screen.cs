using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p27rowtap: a page's main button in its own Form row (R8-18). The row copies the
// SentenceStudio sign-in submit row (SignInComponent.cs, SwiftUIStyle.CenteredRow and Prominent): a
// flexible-width centred VStack with no row background around a borderedProminent button. As in
// plain SwiftUI and the released 0.1.x app (.35), only a tap on the button presses it; a tap on the
// empty row area does nothing. A second row has two buttons. A third row is narrow (not flexible
// width) and has a second child that is hidden in compact width. A fourth row has a text label
// beside its only button. -SwiftUIScreen p27list puts the label-and-button row in a plain List.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity27Screen : Component
{
    private int _taps;
    private readonly bool _list;

    public Parity27Screen(bool list)
    {
        _taps = 0;
        _list = list;
    }

    protected override Element Body() => _list ? ListPage() : FormPage();

    private Element ListPage() => new NavigationStack("native.p27.stack")
    {
        Children =
        [
            new List("native.p27.list")
            {
                Children =
                [
                    new Text("native.p27.taps") { Value = $"Taps: {_taps}" },
                    LabeledRow(),
                ],
            }.ListStyle(ListStyle.Plain),
        ],
    };

    private Element LabeledRow() => new HStack("native.p27.labeled.row")
    {
        Spacing = 12,
        Children =
        [
            new Text("native.p27.labeled.label") { Value = "Account" },
            new Button("native.p27.labeled")
            {
                Title = "Thousand",
                Action = () => SetState(() => _taps += 1000),
            }.ButtonStyle(PrimitiveButtonStyle.Bordered),
        ],
    }
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier("native.p27.labeled.row");

    private Element FormPage() => new NavigationStack("native.p27.stack")
    {
        Children =
        [
            new Form("native.p27.form")
            {
                Title = "Sign In",
                Children =
                [
                    new Section("native.p27.fields")
                    {
                        Children = [new Text("native.p27.taps") { Value = $"Taps: {_taps}" }],
                    },
                    new Section("native.p27.submit.section")
                    {
                        Children =
                        [
                            new VStack("native.p27.submit.row")
                            {
                                Alignment = HorizontalAlignment.Leading,
                                Spacing = 0,
                                RowBackgroundHidden = true,
                                Children =
                                [
                                    new Button("native.p27.submit")
                                    {
                                        Title = "Sign In",
                                        Action = () => SetState(() => _taps++),
                                    }.ButtonStyle(PrimitiveButtonStyle.BorderedProminent),
                                ],
                            }
                            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Center)
                            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                            .AccessibilityIdentifier("native.p27.submit.row"),
                        ],
                    },
                    new Section("native.p27.pair.section")
                    {
                        Children =
                        [
                            new HStack("native.p27.pair.row")
                            {
                                Spacing = 12,
                                RowBackgroundHidden = true,
                                Children =
                                [
                                    new Button("native.p27.pair.a")
                                    {
                                        Title = "One",
                                        Action = () => SetState(() => _taps++),
                                    }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                                    new Button("native.p27.pair.b")
                                    {
                                        Title = "Ten",
                                        Action = () => SetState(() => _taps += 10),
                                    }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                                ],
                            }
                            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                            .AccessibilityIdentifier("native.p27.pair.row"),
                        ],
                    },
                    new Section("native.p27.narrow.section")
                    {
                        Children =
                        [
                            new HStack("native.p27.narrow.row")
                            {
                                Spacing = 12,
                                Children =
                                [
                                    new Button("native.p27.narrow")
                                    {
                                        Title = "Hundred",
                                        Action = () => SetState(() => _taps += 100),
                                    }.ButtonStyle(PrimitiveButtonStyle.Bordered),
                                    new Text("native.p27.narrow.note")
                                    {
                                        Value = "Wide layouts only",
                                        HiddenInCompactWidth = true,
                                    },
                                ],
                            }
                            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                            .AccessibilityIdentifier("native.p27.narrow.row"),
                        ],
                    },
                    new Section("native.p27.labeled.section") { Children = [LabeledRow()] },
                ],
            },
        ],
    };
}
