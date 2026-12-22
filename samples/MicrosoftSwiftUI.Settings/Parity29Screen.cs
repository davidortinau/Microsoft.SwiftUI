using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p29hit: the .35 purity batch. Microsoft.SwiftUI adds no hit shapes that plain SwiftUI does not
// have. The plain SwiftUI probe app (PlainProbe, -Probe hit) has the same composition, and the test
// taps the same spots in both.
// The double tap is the last chain modifier (after padding, frame and background), as in the probe.
// A padded VStack with a fill and a double tap: a double tap on the padded fill counts (the fill is drawn).
// A padded VStack with no fill and a double tap: a double tap on the empty padding counts (+10), as in
// plain SwiftUI (PLAIN_HIT surf.clear: a padded VStack with no background and the same gesture).
// A Button with two texts 80 points apart, the default (automatic, as in SwiftUI) and plain style:
// a tap in the gap.
// Do not rely on field initializers: Hot Reload does not run them.
// -SwiftUIScreen p29seg: Slice 1 difference #11. Two full-width bootstrap buttons in a horizontal
// HStack with spacing 0 (SentenceStudio DashboardChooseOwn.cs Mode, SwiftUIStyle.Button: padding 16/10
// and 16/6, minimum height 44, font 16). The plain probe (-Probe seg) has the same composition.
// -SwiftUIScreen p29spell: Slice 1 difference #5. An email TextField in a LabeledContent row, trailing,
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
        Console.WriteLine($"MSUI_P29 +{value}");
        SetState(() => _taps += value);
    }

    protected override Element Body() => _mode switch
    {
        "seg" => Segments(),
        "spell" => Spell(),
        _ => Hit(),
    };

    // The same composition as the plain probe's BoxStyle, written as the button label (Microsoft.SwiftUI
    // has no ButtonStyle adapter yet), on a plain-style button.
    private Element Mode(string key, string title, bool selected, bool value) => new Button(key)
    {
        AccessibilitySelected = selected,
        Action = () => SetState(() => _today = value),
        Children =
        [
            new Text(key + ".title") { Value = title }
                .Font(Font.System(16))
                .ForegroundStyle(selected ? Color.White : ShapeStyle.Primary)
                .Padding(new EdgeInsets(selected ? 10 : 6, 16, selected ? 10 : 6, 16))
                .Frame(maxWidth: double.PositiveInfinity, minHeight: 44)
                .Background(Shape.RoundedRectangle(6).Fill(selected ? Color.FromHex("#6E8EFB") : Color.Clear))
                .Overlay(Shape.RoundedRectangle(6).StrokeBorder(selected ? Color.FromHex("#6E8EFB") : Color.Gray, lineWidth: 1)),
        ],
    }
    .ButtonStyle(PrimitiveButtonStyle.Plain);

    private Element Segments() => new Scroll("native.p29seg")
    {
        Title = "Segments",
        Children =
        [
            new HStack("native.p29.mode")
            {
                Spacing = 0,
                Children =
                [
                    Mode("native.p29.mode.today", "Today's Plan", _today, true),
                    Mode("native.p29.mode.chooseown", "Choose My Own", !_today, false),
                ],
            }
            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p29.mode"),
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
            new Text("native.p29.taps") { Value = $"Taps: {_taps}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            new VStack("native.p29.surf.fill")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 0,
                Children = [new Text("native.p29.surf.fill.text") { Value = "Filled" }],
            }
            .Padding(24)
            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
            .Background(Shape.RoundedRectangle(12).Fill(Color.FromHex("#CCE0FF")))
            .OnTapGesture(count: 2, () => Add(1))
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p29.surf.fill"),
            new VStack("native.p29.surf.clear")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 0,
                Children = [new Text("native.p29.surf.clear.text") { Value = "Clear" }],
            }
            .Padding(24)
            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
            .OnTapGesture(count: 2, () => Add(10))
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p29.surf.clear"),
            new Button("native.p29.gap")
            {
                Action = () => Add(100),
                Children = [new HStack("native.p29.gap.row") { Spacing = 80, Children = [new Text("native.p29.gap.a") { Value = "AAAA" }, new Text("native.p29.gap.b") { Value = "BBBB" }] }],
            },
            new Button("native.p29.gapplain")
            {
                Action = () => Add(1000),
                Children = [new HStack("native.p29.gapplain.row") { Spacing = 80, Children = [new Text("native.p29.gapplain.a") { Value = "AAAA" }, new Text("native.p29.gapplain.b") { Value = "BBBB" }] }],
            }.ButtonStyle(PrimitiveButtonStyle.Plain),
        ],
    };
}
