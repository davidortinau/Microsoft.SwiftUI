using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The SentenceStudio theme system on SwiftUI Next: palette roles, theme fonts with a scale, grouped form colors,
// surface cards, Bootstrap buttons, circles in a grid, symbol colors, and text field placeholders.
// Values come from SentenceStudio NativeThemeColorTable.cs, SourceUiAppearance.cs, and SourceUiStyle.cs.
// Launch with -NextScreen styling. A theme change sets only Theme properties, so no node is created again.
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed class StylingScreen : Component
{
    private sealed record Preset(
        string Id, string Title, string Scheme, string Palette,
        string Font, string BoldFont, string HeadingFont, string HeadingBoldFont,
        double Radius, double SmallRadius, double ButtonBorder, string GroupCorners);

    // Palette roles: text, secondary, page, surface, card, border, primary, accent, onPrimary.
    private static readonly Preset[] Presets =
    [
        new("seoul-pop", "Seoul Pop", "dark",
            "text=#0B0D12/#F8FAFF;secondary=#394150/#C6D0E7;page=#F7F8FF/#060913;surface=#FFFFFF/#0C1222;" +
            "card=#EEF1FF/#121B33;border=#D6DAF0/#263457;primary=#1E4DFF/#6B8CFF;accent=#FF6A3D/#FF7A4D;onPrimary=#FFFFFF/#081022",
            "", "", "", "", 6, 4, 1, ""),
        new("sketchy", "Sketchy", "light",
            "text=#212529;secondary=#595C5F;page=#FFFFFF;surface=#F7F7F9;card=#F8F9FA;border=#212529;" +
            "primary=#333333;accent=#868E96;onPrimary=#FFFFFF",
            "Neucha", "Neucha", "CabinSketch-Regular", "CabinSketch-Bold", 25, 15, 2, "255,25,25,225,225,25,25,255"),
        new("vapor", "Vapor", "dark",
            "text=#32FBE2;secondary=#2CBEB6;page=#1A0933;surface=#E9ECEF;card=#2B1350;border=#6F42C1;" +
            "primary=#6F42C1;accent=#EA39B8;onPrimary=#FFFFFF",
            "Lato-Regular", "Lato-Bold", "Lato-Regular", "Lato-Bold", 2.4, 0.8, 1, ""),
    ];

    private int _preset;
    private string _tab = "native.styling.tab.form";
    private string _notes = "";
    private bool _reminders;
    private double _scale;
    private int _taps;
    private bool _sheet;
    private bool _breakRoot;
    private int _probes;

    public StylingScreen(string? preset)
    {
        _preset = Math.Max(0, Array.FindIndex(Presets, p => p.Id == preset));
        _reminders = true;
        _scale = 1;
        Console.WriteLine($"NEXT_STYLING start preset={Presets[_preset].Id}");
    }

    private Preset Current => Presets[_preset];

    // _breakRoot proves that a changed root key gives a diagnostic and does not end the app.
    protected override Element Body() => new Theme(_breakRoot ? "native.styling.theme.changed" : "native.styling.theme")
    {
        Palette = Current.Palette,
        ColorScheme = Current.Scheme,
        TintLight = "@primary",
        TintDark = "@primary",
        ForegroundLight = "@text",
        ForegroundDark = "@text",
        BackgroundLight = "@page",
        BackgroundDark = "@page",
        FontName = Current.Font,
        BoldFontName = Current.BoldFont,
        HeadingFontName = Current.HeadingFont,
        HeadingBoldFontName = Current.HeadingBoldFont,
        FontScale = _scale,
        Children =
        [
            new Tabs("native.styling.tabs")
            {
                Selection = _tab,
                MinimizeBehavior = "onScrollDown",
                Changed = tab => SetState(() => _tab = tab),
                Children =
                [
                    new Tab("native.styling.tab.form") { Title = "Form", Symbol = "list.bullet.rectangle", Children = [FormTab()] },
                    new Tab("native.styling.tab.cards") { Title = "Cards", Symbol = "rectangle.stack", Children = [CardsTab()] },
                    new Tab("native.styling.tab.search") { Title = "Sam", Symbol = "magnifyingglass", Role = "search", Children = [new Text("native.styling.search.text") { Value = "Sam" }] },
                ],
            },
        ],
    };

    private Element ThemePicker(string key) => new Picker(key)
    {
        Title = "Theme",
        Style = "segmented",
        Options = Presets.Select(p => new PickerOption { Value = p.Id, Title = p.Title }).ToArray(),
        Selection = Current.Id,
        Changed = id => SetState(() =>
        {
            _preset = Math.Max(0, Array.FindIndex(Presets, p => p.Id == id));
            Console.WriteLine($"NEXT_STYLING theme={Current.Id}");
        }),
    };

    private Element FormTab() => new NavigationStack("native.styling.form.stack")
    {
        Children =
        [
            new Form("native.styling.form")
            {
                Title = "Appearance",
                BackgroundLight = "@page",
                BackgroundDark = "@page",
                RowBackgroundLight = "@card",
                RowBackgroundDark = "@card",
                NavigationBarBackgroundLight = "@page",
                NavigationBarBackgroundDark = "@page",
                NavigationBarColorScheme = Current.Scheme,
                TabBarBackgroundLight = "@surface",
                TabBarBackgroundDark = "@surface",
                TabBarColorScheme = Current.Scheme,
                Children =
                [
                    new Section("native.styling.form.theme")
                    {
                        Title = "Theme",
                        HeaderSize = 13,
                        HeaderWeight = 700,
                        HeaderColorLight = "@secondary",
                        HeaderColorDark = "@secondary",
                        Children =
                        [
                            ThemePicker("native.styling.form.theme.picker"),
                            new Slider("native.styling.form.scale")
                            {
                                Title = "Font scale",
                                Value = _scale,
                                Minimum = 0.85,
                                Maximum = 1.5,
                                Step = 0.05,
                                Changed = value => SetState(() => _scale = value),
                            },
                        ],
                    },
                    new Section("native.styling.form.study")
                    {
                        Title = "Study",
                        HeaderSize = 13,
                        HeaderWeight = 700,
                        HeaderColorLight = "@secondary",
                        HeaderColorDark = "@secondary",
                        Children =
                        [
                            new Toggle("native.styling.form.reminders") { Title = "Daily reminders", IsOn = _reminders, Changed = on => SetState(() => _reminders = on) },
                            new TextField("native.styling.form.notes")
                            {
                                Placeholder = "Notes for your tutor",
                                Value = _notes,
                                PlaceholderColorLight = "@secondary",
                                PlaceholderColorDark = "@secondary",
                                Multiline = true,
                                MinHeight = 88,
                                Changed = text => SetState(() => _notes = text),
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private Element CardsTab() => new NavigationStack("native.styling.cards.stack")
    {
        Children =
        [
            new Sheet("native.styling.sheet")
            {
                Detents = "medium",
                DragIndicator = "visible",
                PaddingTop = 24,
                PaddingLeading = 24,
                PaddingBottom = 24,
                PaddingTrailing = 24,
                FillLight = "@surface",
                FillDark = "@surface",
                FlexibleWidth = true,
                Destination = _sheet ? SheetContent() : null,
                Dismissed = _ => _sheet = false,
                Children = [Cards()],
            },
        ],
    };

    private Element SheetContent() => new Surface("native.styling.sheet.content")
    {
        Spacing = 12,
        FlexibleWidth = true,
        Children =
        [
            new StyledText("native.styling.sheet.title") { Value = "Sheet padding", Size = 20, Weight = 700, Heading = true, Scaled = true, ColorLight = "@text", ColorDark = "@text" },
            new StyledText("native.styling.sheet.body") { Value = "The sheet content has 24 points of padding on each side.", Size = 15, Scaled = true, ColorLight = "@secondary", ColorDark = "@secondary" },
        ],
    };

    private Element Cards() => new Scroll("native.styling.cards")
            {
                Title = "Dashboard",
                BackgroundLight = "@page",
                BackgroundDark = "@page",
                NavigationBarBackgroundLight = "@page",
                NavigationBarBackgroundDark = "@page",
                NavigationBarColorScheme = Current.Scheme,
                TabBarBackgroundLight = "@surface",
                TabBarBackgroundDark = "@surface",
                TabBarColorScheme = Current.Scheme,
                Children =
                [
                    ThemePicker("native.styling.cards.theme.picker"),
                    Card("native.styling.card.progress",
                        new StyledText("native.styling.card.progress.title") { Value = "Today's plan", Size = 20, Weight = 700, Heading = true, Scaled = true, ColorLight = "@text", ColorDark = "@text" },
                        new StyledText("native.styling.card.progress.body") { Value = "3 of 5 activities done", Size = 15, Scaled = true, ColorLight = "@secondary", ColorDark = "@secondary" },
                        new HStack("native.styling.card.progress.symbols")
                        {
                            Children =
                            [
                                new Symbol("native.styling.card.symbol.flame") { Name = "flame.fill", Size = 22, ColorLight = "@accent", ColorDark = "@accent" },
                                new Symbol("native.styling.card.symbol.star") { Name = "star.circle.fill", Size = 22, RenderingMode = "hierarchical", ColorLight = "@primary", ColorDark = "@primary" },
                                new Symbol("native.styling.card.symbol.cloud") { Name = "cloud.sun.fill", Size = 22, RenderingMode = "multicolor" },
                            ],
                        }),
                    Card("native.styling.card.buttons",
                        Button("native.styling.button.primary", "Start", Current.Radius, enabled: true, corners: ""),
                        Button("native.styling.button.disabled", "Disabled", Current.Radius, enabled: false, corners: ""),
                        Button("native.styling.button.group", "Group corners", Current.SmallRadius, enabled: true, corners: Current.GroupCorners),
                        new StyledText("native.styling.button.taps") { Value = $"Taps: {_taps}", Size = 13, ColorLight = "@secondary", ColorDark = "@secondary" },
                        new ActionButton("native.styling.sheet.open") { Title = "Open sheet", Action = () => _sheet = true },
                        new ActionButton("native.styling.root.probe")
                        {
                            Title = "Change root key",
                            Action = () =>
                            {
                                _breakRoot = true;
                                Render("probe");
                                _breakRoot = false;
                                _probes++;
                            },
                        },
                        new StyledText("native.styling.root.probes") { Value = $"Probes: {_probes}", Size = 13, ColorLight = "@secondary", ColorDark = "@secondary" }),
                    Card("native.styling.card.swatches",
                        new StyledText("native.styling.card.swatches.title") { Value = "Themes", Size = 17, Weight = 700, Heading = true, Scaled = true, ColorLight = "@text", ColorDark = "@text" },
                        new VGrid("native.styling.swatches")
                        {
                            Columns = 3,
                            Spacing = 12,
                            RowSpacing = 12,
                            Children = Presets.Select((p, i) => (Element)new Circle($"native.styling.swatch.{p.Id}")
                            {
                                Diameter = 40,
                                FillLight = SwatchColor(p),
                                FillDark = SwatchColor(p),
                                BorderLight = i == _preset ? "@accent" : "",
                                BorderDark = i == _preset ? "@accent" : "",
                                BorderWidth = i == _preset ? 3 : 0,
                            }).ToArray(),
                        }),
                    // Enough content to scroll, so the tab bar minimizes on scroll down.
                    Card("native.styling.card.recent",
                        [new StyledText("native.styling.card.recent.title") { Value = "Recent activity", Size = 17, Weight = 700, Heading = true, Scaled = true, ColorLight = "@text", ColorDark = "@text" },
                         .. Enumerable.Range(1, 12).Select(i => (Element)new StyledText($"native.styling.card.recent.{i}") { Value = $"Session {i}: 10 words reviewed", Size = 15, Scaled = true, ColorLight = "@secondary", ColorDark = "@secondary" })]),
                ],
            };

    private static string SwatchColor(Preset preset) =>
        new NextPaletteReader(preset.Palette).Primary;

    private Element Card(string key, params Element[] children) => new Surface(key)
    {
        Spacing = 10,
        FlexibleWidth = true,
        PaddingTop = 16,
        PaddingLeading = 16,
        PaddingBottom = 16,
        PaddingTrailing = 16,
        CornerRadius = 16,
        FillLight = "@card",
        FillDark = "@card",
        BorderLight = "@border",
        BorderDark = "@border",
        BorderWidth = 1,
        ShadowColorLight = "#000000",
        ShadowColorDark = "#000000",
        ShadowRadius = 15,
        ShadowOpacity = 0.15,
        ShadowY = 4,
        Children = children,
    };

    private Element Button(string key, string title, double radius, bool enabled, string corners) => new ActionButton(key)
    {
        Title = title,
        Style = "bootstrap",
        IsEnabled = enabled,
        FlexibleWidth = true,
        FrameAlignment = "center",
        MinHeight = 44,
        PaddingTop = 10,
        PaddingBottom = 10,
        PaddingLeading = 16,
        PaddingTrailing = 16,
        CornerRadius = radius,
        Corners = corners,
        FillLight = "@primary",
        FillDark = "@primary",
        BorderLight = "@primary",
        BorderDark = "@primary",
        BorderWidth = Current.ButtonBorder,
        ForegroundLight = "@onPrimary",
        ForegroundDark = "@onPrimary",
        DisabledOpacity = 0.65,
        FontSize = 16,
        FontWeight = 600,
        Action = () => SetState(() => _taps++),
    };

    // Reads the light primary hex from a palette string for the theme swatches.
    private readonly record struct NextPaletteReader(string Palette)
    {
        public string Primary => Palette.Split(';')
            .Select(entry => entry.Split('='))
            .Where(parts => parts.Length == 2 && parts[0] == "primary")
            .Select(parts => parts[1].Split('/')[0])
            .FirstOrDefault() ?? "";
    }
}
