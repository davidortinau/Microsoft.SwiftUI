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
    private WaveformBar[] _bars;

    public ParityScreen()
    {
        _mode = "inline";
        _themed = true;
        _segment = "day";
        _position = 0.25;
        _confirm = "";
        _last = "none";
        _bars = [.. Enumerable.Range(0, 80).Select(i => new WaveformBar { Height = 0.15 + 0.8 * Math.Abs(Math.Sin(i * 0.37)) })];
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_PARITY {value}");
    }

    protected override Element Body() => new Theme("native.parity.theme")
    {
        ColorScheme = "light",
        FontName = "Neucha",
        BoldFontName = "Neucha",
        HeadingFontName = "CabinSketch-Regular",
        HeadingBoldFontName = "CabinSketch-Bold",
        Children = [new NavigationStack("native.parity.stack") { Children = [Root()] }],
    };

    private Element Root() => new BottomInset("native.parity.inset")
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
                            new ActionButton("native.parity.toolbar.add")
                            {
                                Symbol = "plus",
                                AccessibilityText = "Add item",
                                Action = () => Log("toolbar-add"),
                            },
                        ],
                    },
                ],
            },
            new Surface("native.parity.inset.surface")
            {
                PaddingTop = 10,
                PaddingBottom = 10,
                PaddingLeading = 20,
                PaddingTrailing = 20,
                FlexibleWidth = true,
                Children =
                [
                    new HStack("native.parity.inset.bar")
                    {
                        Children =
                        [
                            new Caption("native.parity.inset.text") { Value = $"position={_position:0.00}" },
                            new Spacer("native.parity.inset.spacer"),
                            new ActionButton("native.parity.inset.play")
                            {
                                Symbol = "play.fill",
                                AccessibilityText = "Play",
                                Action = () => Log("play"),
                            },
                            // R8-8: the same symbol at the large image scale, as the SentenceStudio Diary buttons.
                            new ActionButton("native.parity.inset.playLarge")
                            {
                                Symbol = "play.fill",
                                ImageScale = "large",
                                AccessibilityText = "Play large",
                                Action = () => Log("play-large"),
                            },
                        ],
                    },
                ],
            },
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
                    new Caption("native.parity.status") { Value = $"last={_last} mode={_mode} themed={_themed}" },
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
                    new StyledText("native.parity.strike") { Value = "Finished task", Strikethrough = _done, Opacity = _done ? 0.5 : 1 },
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
                    new Waveform("native.parity.wave")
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
                    new Flow("native.parity.flow")
                    {
                        Spacing = 8,
                        LineSpacing = 8,
                        Children =
                        [
                            .. new[] { "나는", "학교에", "갑니다", "오늘은", "날씨가", "좋습니다", "친구와", "함께" }
                                .Select((w, i) => (Element)new ActionButton("native.parity.flow.word." + i)
                                {
                                    Title = w,
                                    Style = "bordered",
                                    Action = () => Log("word:" + i),
                                }),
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
                    new Surface("native.parity.centered")
                    {
                        FlexibleWidth = true,
                        FrameAlignment = "center",
                        RowBackgroundHidden = true,
                        Children =
                        [
                            new ActionButton("native.parity.delete")
                            {
                                Title = "Delete profile",
                                Role = "destructive",
                                Action = () => { _alert = true; Log("alert-open"); },
                            },
                        ],
                    },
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
