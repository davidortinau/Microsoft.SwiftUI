using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p27rowtap: a page's main button in its own Form row (R8-18). The row copies the
// SentenceStudio sign-in submit row (SignInComponent.cs, NextStyle.CenteredRow and Prominent): a
// flexible-width centred Surface with no row background around a borderedProminent button. As in
// the 0.1.x bridge, a tap anywhere in the row presses the button (R8-18 user decision). A second
// row with two buttons is the scope control: its empty area presses neither button. A third row
// is narrow (not flexible width) and has a second child that is hidden in compact width. A fourth
// row has a text label beside its only button. -NextScreen p27list puts the label-and-button row in
// a plain List: the scope control, because a List row does not press its button (only Form rows do).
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
            },
        ],
    };

    private Element LabeledRow() => new Surface("native.p27.labeled.row")
    {
        Axis = "horizontal",
        Spacing = 12,
        Children =
        [
            new Text("native.p27.labeled.label") { Value = "Account" },
            new ActionButton("native.p27.labeled")
            {
                Title = "Thousand",
                Style = "bordered",
                Action = () => SetState(() => _taps += 1000),
            },
        ],
    };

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
                            new Surface("native.p27.submit.row")
                            {
                                FlexibleWidth = true,
                                FrameAlignment = "center",
                                RowBackgroundHidden = true,
                                Children =
                                [
                                    new ActionButton("native.p27.submit")
                                    {
                                        Title = "Sign In",
                                        Style = "borderedProminent",
                                        Action = () => SetState(() => _taps++),
                                    },
                                ],
                            },
                        ],
                    },
                    new Section("native.p27.pair.section")
                    {
                        Children =
                        [
                            new Surface("native.p27.pair.row")
                            {
                                Axis = "horizontal",
                                Spacing = 12,
                                RowBackgroundHidden = true,
                                Children =
                                [
                                    new ActionButton("native.p27.pair.a")
                                    {
                                        Title = "One",
                                        Style = "bordered",
                                        Action = () => SetState(() => _taps++),
                                    },
                                    new ActionButton("native.p27.pair.b")
                                    {
                                        Title = "Ten",
                                        Style = "bordered",
                                        Action = () => SetState(() => _taps += 10),
                                    },
                                ],
                            },
                        ],
                    },
                    new Section("native.p27.narrow.section")
                    {
                        Children =
                        [
                            new Surface("native.p27.narrow.row")
                            {
                                Axis = "horizontal",
                                Spacing = 12,
                                Children =
                                [
                                    new ActionButton("native.p27.narrow")
                                    {
                                        Title = "Hundred",
                                        Style = "bordered",
                                        Action = () => SetState(() => _taps += 100),
                                    },
                                    new Text("native.p27.narrow.note")
                                    {
                                        Value = "Wide layouts only",
                                        HiddenInCompactWidth = true,
                                    },
                                ],
                            },
                        ],
                    },
                    new Section("native.p27.labeled.section") { Children = [LabeledRow()] },
                ],
            },
        ],
    };
}
