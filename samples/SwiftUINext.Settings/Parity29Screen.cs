using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p29hit: the .35 purity batch. Next adds no hit shapes that plain SwiftUI does not
// have. The plain SwiftUI probe app (PlainProbe, -Probe hit) has the same composition, and the test
// taps the same spots in both.
// A Surface with a fill and a double tap: a double tap on the padded fill counts (the fill is drawn).
// A Surface with no fill and a double tap: a double tap on the empty padding counts (+10), as in
// plain SwiftUI (PLAIN_HIT surf.clear: a padded VStack with no background and the same gesture).
// A Button with two texts 80 points apart, the default (automatic, as in SwiftUI) and plain style:
// a tap in the gap.
// Do not rely on field initializers: Hot Reload does not run them.
// -NextScreen p29seg: Slice 1 difference #11. Two full-width bootstrap ActionButtons in a horizontal
// Surface with spacing 0 (SentenceStudio DashboardChooseOwn.cs Mode, NextStyle.Button: padding 16/10
// and 16/6, minimum height 44, font 16). The plain probe (-Probe seg) has the same composition.
// -NextScreen p29spell: Slice 1 difference #5. An email TextField in a LabeledContent row, trailing,
// Return dismisses (SentenceStudio AccountParts.Field). Sign In removes the focus.
internal sealed class Parity29Screen : Component
{
    private int _taps;
    private readonly string _mode;
    private string _email;
    private bool _focused;
    private bool _today;

    public Parity29Screen(string mode)
    {
        _taps = 0;
        _mode = mode;
        _email = "";
        _focused = false;
        _today = true;
    }

    private void Add(int value)
    {
        Console.WriteLine($"NEXT_P29 +{value}");
        SetState(() => _taps += value);
    }

    protected override Element Body() => _mode switch
    {
        "seg" => Segments(),
        "spell" => Spell(),
        _ => Hit(),
    };

    private ActionButton Mode(string key, string title, bool selected, bool value) => new(key)
    {
        Title = title,
        Style = "bootstrap",
        FlexibleWidth = true,
        FrameAlignment = "center",
        MinHeight = 44,
        PaddingTop = selected ? 10 : 6,
        PaddingBottom = selected ? 10 : 6,
        PaddingLeading = 16,
        PaddingTrailing = 16,
        CornerRadius = 6,
        FontSize = 16,
        FillLight = selected ? "#6E8EFB" : "",
        FillDark = selected ? "#6E8EFB" : "",
        BorderLight = selected ? "#6E8EFB" : "#3A3F55",
        BorderDark = selected ? "#6E8EFB" : "#3A3F55",
        BorderWidth = 1,
        ForegroundLight = selected ? "#FFFFFF" : "#000000",
        ForegroundDark = selected ? "#FFFFFF" : "#FFFFFF",
        AccessibilitySelected = selected,
        Action = () => SetState(() => _today = value),
    };

    private Element Segments() => new Scroll("native.p29seg")
    {
        Title = "Segments",
        Children =
        [
            new Surface("native.p29.mode")
            {
                Axis = "horizontal",
                Spacing = 0,
                FlexibleWidth = true,
                Children =
                [
                    Mode("native.p29.mode.today", "Today's Plan", _today, true),
                    Mode("native.p29.mode.chooseown", "Choose My Own", !_today, false),
                ],
            },
        ],
    };

    private Element Spell() => new Form("native.p29spell")
    {
        Title = "Spell",
        Children =
        [
            new Section("native.p29.spell.fields")
            {
                Children =
                [
                    new LabeledContent("native.p29.spell.row")
                    {
                        Title = "Email",
                        Children =
                        [
                            new TextField("native.p29.spell.email")
                            {
                                Placeholder = "you@example.com", Value = _email, Focused = _focused,
                                TextAlignment = "trailing", SubmitBehavior = "dismiss",
                                Changed = v => _email = v,
                                FocusChanged = f => _focused = f,
                            },
                        ],
                    },
                ],
            },
            new Section("native.p29.spell.actions")
            {
                Children = [new Button("native.p29.spell.submit") { Action = () => SetState(() => _focused = false), Children = [new Text("native.p29.spell.submit.text") { Value = "Sign In" }] }],
            },
        ],
    };

    private Element Hit() => new Scroll("native.p29")
    {
        Title = "Hit test",
        Children =
        [
            new Caption("native.p29.taps") { Value = $"Taps: {_taps}" },
            new Surface("native.p29.surf.fill")
            {
                FillLight = "#CCE0FF",
                FillDark = "#CCE0FF",
                CornerRadius = 12,
                PaddingTop = 24,
                PaddingLeading = 24,
                PaddingBottom = 24,
                PaddingTrailing = 24,
                FlexibleWidth = true,
                DoubleTapEnabled = true,
                DoubleTapped = _ => Add(1),
                Children = [new Text("native.p29.surf.fill.text") { Value = "Filled" }],
            },
            new Surface("native.p29.surf.clear")
            {
                FillLight = "",
                FillDark = "",
                CornerRadius = 12,
                PaddingTop = 24,
                PaddingLeading = 24,
                PaddingBottom = 24,
                PaddingTrailing = 24,
                FlexibleWidth = true,
                DoubleTapEnabled = true,
                DoubleTapped = _ => Add(10),
                Children = [new Text("native.p29.surf.clear.text") { Value = "Clear" }],
            },
            new Button("native.p29.gap")
            {
                Action = () => Add(100),
                Children = [new HStack("native.p29.gap.row") { Spacing = 80, Children = [new Text("native.p29.gap.a") { Value = "AAAA" }, new Text("native.p29.gap.b") { Value = "BBBB" }] }],
            },
            new Button("native.p29.gapplain")
            {
                Style = "plain",
                Action = () => Add(1000),
                Children = [new HStack("native.p29.gapplain.row") { Spacing = 80, Children = [new Text("native.p29.gapplain.a") { Value = "AAAA" }, new Text("native.p29.gapplain.b") { Value = "BBBB" }] }],
            },
        ],
    };
}
