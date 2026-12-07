using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p24controls: the SentenceStudio slice 1 control gaps.
// F-1: a TextField or SecureField with AccessibilityText stays a text field that accepts typing.
// F-11/F-24: Toggle and Picker tint. F-16: Progress track color and height.
// Slider: AccessibilityText names the slider without the Title, and the name is read once.
// Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity24Screen : Component
{
    private string _email;
    private string _password;
    private bool _on;
    private string _speed;
    private string _mode;
    private double _duration;

    public Parity24Screen()
    {
        _email = "";
        _password = "";
        _on = true;
        _speed = "slow";
        _mode = "system";
        _duration = 3;
    }

    protected override Element Body() => new NavigationStack("native.p24.stack")
    {
        Children =
        [
            new VStack("native.p24.page")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 16,
                Children =
                [
                    new TextField("native.p24.email")
                    {
                        Placeholder = "Email",
                        AccessibilityText = "Email address",
                        Value = _email,
                        Changed = value => SetState(() => _email = value),
                    },
                    new SecureField("native.p24.password")
                    {
                        Placeholder = "Password",
                        AccessibilityText = "Account password",
                        Value = _password,
                        Changed = value => SetState(() => _password = value),
                    },
                    new Text("native.p24.status")
                    {
                        Value = $"email={_email} password={_password.Length} speed={_speed} mode={_mode}",
                    }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new Toggle("native.p24.toggle")
                    {
                        Title = "Red toggle",
                        IsOn = _on,
                        AccessibilityText = "Red switch",
                        TintLight = "#FF0000",
                        TintDark = "#FF0000",
                        Changed = value => SetState(() => _on = value),
                    },
                    new Picker("native.p24.picker")
                    {
                        Title = "Speed",
                        AccessibilityText = "Speed choice",
                        Style = "segmented",
                        TintLight = "#FF0000",
                        TintDark = "#FF0000",
                        Selection = _speed,
                        Options =
                        [
                            new PickerOption { Value = "slow", Title = "Slow" },
                            new PickerOption { Value = "fast", Title = "Fast" },
                        ],
                        Changed = value => SetState(() => _speed = value),
                    },
                    new Picker("native.p24.menu")
                    {
                        Title = "Menu speed",
                        AccessibilityText = "Menu choice",
                        TintLight = "#FF0000",
                        TintDark = "#FF0000",
                        Selection = _speed,
                        Options =
                        [
                            new PickerOption { Value = "slow", Title = "Slow" },
                            new PickerOption { Value = "fast", Title = "Fast" },
                        ],
                        Changed = value => SetState(() => _speed = value),
                    },
                    // R4-3: an untinted segmented Picker with AccessibilityText (SentenceStudio
                    // native.settings.mode) keeps one element per segment.
                    new Picker("native.p24.mode")
                    {
                        Title = "Mode",
                        AccessibilityText = "Theme mode",
                        Style = "segmented",
                        Selection = _mode,
                        Options =
                        [
                            new PickerOption { Value = "system", Title = "System" },
                            new PickerOption { Value = "light", Title = "Light" },
                            new PickerOption { Value = "dark", Title = "Dark" },
                        ],
                        Changed = value => SetState(() => _mode = value),
                    },
                    new Progress("native.p24.native")
                    {
                        Title = "Native progress",
                        Value = 0.5,
                    },
                    new Progress("native.p24.bar")
                    {
                        Title = "Drawn progress",
                        Value = 0.5,
                        Height = 12,
                        TintLight = "#FF0000",
                        TintDark = "#FF0000",
                        TrackLight = "#00C800",
                        TrackDark = "#00C800",
                    },
                    new Slider("native.p24.duration")
                    {
                        Title = "Duration title",
                        AccessibilityText = $"Duration {_duration:0} s",
                        Minimum = 1,
                        Maximum = 10,
                        Value = _duration,
                        Changed = value => SetState(() => _duration = Math.Round(value)),
                    },
                    new Slider("native.p24.volume")
                    {
                        Title = "Volume",
                        Value = 0.5,
                    },
                    // Symbol ImageScale (the 0.1.x Views.Image used large) and an OnPrimary-style
                    // label color on an enabled borderedProminent Button.
                    new HStack("native.p24.row")
                    {
                        Spacing = 12,
                        Children =
                        [
                            new Symbol("native.p24.symbol") { Name = "star.fill", AccessibilityText = "Star" },
                            new Symbol("native.p24.symbol.large") { Name = "star.fill", AccessibilityText = "Large star" }.ImageScale(ImageScale.Large),
                            new Button("native.p24.prominent")
                            {
                                Title = "WWWW",
                            }.ButtonStyle(PrimitiveButtonStyle.BorderedProminent).Tint(Color.FromHex("#00C800")).ForegroundStyle(Color.FromHex("#FF0000")),
                            new Button("native.p24.prominent.white")
                            {
                                Title = "WWWW",
                            }.ButtonStyle(PrimitiveButtonStyle.BorderedProminent).Tint(Color.FromHex("#00C800")),
                        ],
                    },
                    // F-27: LineHeight sets the height of one line too (0.1.x lineHeight(.multiple)).
                    new HStack("native.p24.lines")
                    {
                        Spacing = 12,
                        Children =
                        [
                            new Text("native.p24.line.normal") { Value = "Line" }.Font(Font.System(17)),
                            new Text("native.p24.line.tall") { Value = "Tall" }.Font(Font.System(17)).LineHeight(LineHeight.Multiple(2)),
                        ],
                    },
                ],
            }
            .NavigationTitle("Controls")
            .ToolbarTitleDisplayMode(ToolbarTitleDisplayMode.Inline)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.p24.page"),
        ],
    };
}
