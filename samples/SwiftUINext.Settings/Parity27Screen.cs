using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p27rowtap: a page's main button in its own Form row (R8-18). The row copies the
// SentenceStudio sign-in submit row (SignInComponent.cs, NextStyle.CenteredRow and Prominent): a
// flexible-width centred Surface with no row background around a borderedProminent button. As in
// the 0.1.x bridge, an element (VoiceOver) tap on the button triggers it.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity27Screen : Component
{
    private int _taps;

    public Parity27Screen()
    {
        _taps = 0;
    }

    protected override Element Body() => new NavigationStack("native.p27.stack")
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
                ],
            },
        ],
    };
}
