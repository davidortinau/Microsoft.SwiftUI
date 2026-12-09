using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SentenceStudio .9 parity items: inline and themed titles, the theme font on a segmented Picker,
// a system-font opt-out, icon-only button labels, strikethrough and opacity, a bottom inset,
// a waveform, a flow layout, a centered row, a ToolbarItem id, a disabled alert action, and a
// label that keeps its width in a crowded row.
// Launch with -NextScreen parity. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class ParityScreen : Component
{
    private string _mode;
    private bool _themed;
    private string _segment;
    private bool _toggle;
    private double _position;
    private bool _alert;
    private string _confirm;
    private string _last;
    private bool _done;
    private double[] _bars;

    public ParityScreen()
    {
        _mode = "inline";
        _themed = true;
        _segment = "day";
        _position = 0.25;
        _confirm = "";
        _last = "none";
        _bars = [.. Enumerable.Range(0, 80).Select(i => 0.15 + 0.8 * Math.Abs(Math.Sin(i * 0.37)))];
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_PARITY {value}");
    }

    // The core Theme fonts (Neucha body, CabinSketch headings) left with the Theme container (G9).
    // The sample sets only the body face; theme-font titles and controls now use the system font.
    protected override Element Body() =>
        SampleTheme.Root("native.parity.theme", new NavigationStack("native.parity.stack") { Children = [Root()] })
            .Font(Font.Custom("Neucha", 17))
            .PreferredColorScheme(ColorScheme.Light);

    private Element Root() => new SampleBottomInset("native.parity.inset")
    {
        // R8-6: one identifier for the content and the pinned bar, as the source editor ID.
        Identifier = "native.parity.screen",
        Spacing = 0,
        BackgroundLight = "#E7F5FF",
        Children =
        [
            new Toolbar("native.parity.toolbar")
            {
                Children =
                [
                    ParityForm(),
                    new ToolbarItem("native.parity.toolbar.item")
                    {
                        Placement = "primaryAction",
                        Children =
                        [
                            new Button("native.parity.toolbar.add")
                            {
                                SystemImage = "plus",
                                Title = "Add item",
                                Action = () => Log("toolbar-add"),
                            }.LabelStyle(LabelStyle.IconOnly),
                        ],
                    },
                ],
            },
            new VStack("native.parity.inset.surface")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 0,
                Children =
                [
                    new HStack("native.parity.inset.bar")
                    {
                        Children =
                        [
                            new Text("native.parity.inset.text") { Value = $"position={_position:0.00}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                            new Spacer("native.parity.inset.spacer"),
                            new Button("native.parity.inset.play")
                            {
                                SystemImage = "play.fill",
                                Title = "Play",
                                Action = () => Log("play"),
                            }.LabelStyle(LabelStyle.IconOnly),
                            // R8-8: the same symbol at the large image scale, as the SentenceStudio Diary buttons.
                            new Button("native.parity.inset.playLarge")
                            {
                                SystemImage = "play.fill",
                                Title = "Play large",
                                Action = () => Log("play-large"),
                            }.ImageScale(ImageScale.Large).LabelStyle(LabelStyle.IconOnly),
                        ],
                    },
                ],
            }
            .Padding(new EdgeInsets(10, 20, 10, 20))
            .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
            .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
            .AccessibilityIdentifier("native.parity.inset.surface"),
        ],
    };

    private Element ParityForm() => new Form("native.parity.form")
    {
        Title = "Parity",
        TitleDisplayMode = _mode,
        ThemedTitle = _themed,
        Children =
        [
            new Section("native.parity.titles")
            {
                Title = "Titles",
                Children =
                [
                    new Text("native.parity.status") { Value = $"last={_last} mode={_mode} themed={_themed}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new Picker("native.parity.mode")
                    {
                        Title = "Title mode",
                        Style = "segmented",
                        Selection = _mode,
                        Options = [new() { Value = "inline", Title = "Inline" }, new() { Value = "large", Title = "Large" }],
                        Changed = v => { _mode = v; Log("mode:" + v); },
                    },
                    new Toggle("native.parity.themed") { Title = "Theme font title", IsOn = _themed, Changed = v => { _themed = v; Log("themed:" + v); } },
                ],
            },
            new Section("native.parity.fonts")
            {
                Title = "Fonts",
                Children =
                [
                    new Picker("native.parity.segment")
                    {
                        Title = "Range",
                        Style = "segmented",
                        Selection = _segment,
                        Options = [new() { Value = "day", Title = "Day" }, new() { Value = "week", Title = "Week" }, new() { Value = "month", Title = "Month" }],
                        Changed = v => { _segment = v; Log("segment:" + v); },
                    },
                    new Toggle("native.parity.system.toggle")
                    {
                        Title = "System font toggle",
                        SystemFont = true,
                        IsOn = _toggle,
                        Changed = v => _toggle = v,
                    },
                    new Picker("native.parity.system.picker")
                    {
                        Title = "System font picker",
                        SystemFont = true,
                        Selection = _segment,
                        Options = [new() { Value = "day", Title = "Day" }, new() { Value = "week", Title = "Week" }, new() { Value = "month", Title = "Month" }],
                        Changed = v => { _segment = v; Log("segment:" + v); },
                    },
                    new Toggle("native.parity.theme.toggle") { Title = "Theme font toggle", IsOn = _toggle, Changed = v => _toggle = v },
                ],
            },
            new Section("native.parity.text")
            {
                Title = "Text",
                Children =
                [
                    new Text("native.parity.strike") { Value = "Finished task" }.Strikethrough(_done).Opacity(_done ? 0.5 : 1),
                    new Toggle("native.parity.done") { Title = "Done", IsOn = _done, Changed = v => { _done = v; Log("done:" + v); } },
                    new HStack("native.parity.crowded")
                    {
                        Children =
                        [
                            new HStack("native.parity.crowded.label")
                            {
                                FixedWidth = true,
                                LayoutPriority = 1,
                                Children =
                                [
                                    new Symbol("native.parity.crowded.icon") { Name = "flame.fill" },
                                    new Text("native.parity.crowded.title") { Value = "Streak 12" },
                                ],
                            },
                            new Text("native.parity.crowded.text") { Value = "A long description that takes the rest of the row and wraps" },
                        ],
                    },
                ],
            },
            new Section("native.parity.audio")
            {
                Title = "Audio",
                Children =
                [
                    new SampleWaveform("native.parity.wave")
                    {
                        Bars = _bars,
                        Position = _position,
                        PlayedLight = "#FF6A3D",
                        UnplayedLight = "#ADB5BD",
                        Label = "Playback position",
                        ValueText = $"{_position * 100:0} percent",
                        Seeked = v => { _position = Math.Round(v, 2); Log($"seek:{_position:0.00}"); },
                    },
                ],
            },
            new Section("native.parity.flow.section")
            {
                Title = "Flow",
                Children =
                [
                    new CustomLayout("native.parity.flow")
                    {
                        Layout = new ProbeFlowLayout(8),
                        Children =
                        [
                            .. new[] { "나는", "학교에", "갑니다", "오늘은", "날씨가", "좋습니다", "친구와", "함께" }
                                .Select((w, i) => (Element)new Button("native.parity.flow.word." + i)
                                {
                                    Title = w,
                                    Action = () => Log("word:" + i),
                                }.ButtonStyle(PrimitiveButtonStyle.Bordered)),
                        ],
                    },
                ],
            },
            new Section("native.parity.centered.section")
            {
                Children =
                [
                    new TextField("native.parity.confirm")
                    {
                        Placeholder = "Confirm text",
                        Value = _confirm,
                        Changed = v => { _confirm = v; Log("confirm:" + v); },
                    },
                    new VStack("native.parity.centered")
                    {
                        Alignment = HorizontalAlignment.Leading,
                        Spacing = 0,
                        RowBackgroundHidden = true,
                        Children =
                        [
                            new Button("native.parity.delete")
                            {
                                Title = "Delete profile",
                                Role = "destructive",
                                Action = () => { _alert = true; Log("alert-open"); },
                            },
                        ],
                    }
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Center)
                    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
                    .AccessibilityIdentifier("native.parity.centered"),
                ],
            },
            new Alert("native.parity.alert")
            {
                Title = "Delete profile?",
                Message = "Type DELETE to confirm.",
                IsPresented = _alert,
                Actions =
                [
                    new DialogAction { Identifier = "delete", Title = "Delete", Role = "destructive", IsEnabled = _confirm == "DELETE" },
                    new DialogAction { Identifier = "cancel", Title = "Cancel", Role = "cancel" },
                ],
                Selected = id => { _alert = false; Log("alert:" + id); },
                Dismissed = _ => _alert = false,
            },
        ],
    };
}
