using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// The SentenceStudio theme system on Microsoft.SwiftUI: palette roles, theme fonts with a scale, grouped form colors,
// surface cards, Bootstrap buttons, circles in a grid, symbol colors, and text field placeholders.
// Values come from SentenceStudio NativeThemeColorTable.cs, SourceUiAppearance.cs, and SourceUiStyle.cs.
// Launch with -SwiftUIScreen styling. A theme change sets only root modifier values, so no node is created again.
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
        Console.WriteLine($"MSUI_STYLING start preset={Presets[_preset].Id}");
    }

    private Preset Current => Presets[_preset];

    private SwiftUIPaletteReader Palette => new(Current.Palette);

    // _breakRoot proves that a changed root key gives a diagnostic and does not end the app.
    // The app owns its theme (G9): palette roles resolve in C#, and the root applies the tint,
    // the text and page colors, the scheme and the body face with core modifiers.
    protected override Element Body()
    {
        var root = SampleTheme.Root(_breakRoot ? "native.styling.theme.changed" : "native.styling.theme",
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
        ])
        .ForegroundStyle(Palette.Role("text"))
        .Background(Palette.Role("page"))
        .Tint(Palette.Role("primary"))
        .PreferredColorScheme(SampleTheme.Scheme(Current.Scheme))
        .Font(Current.Font.Length > 0 ? ThemeFont(17 * _scale, 400, false, true) : Font.Body);
        return root;
    }

    private Element ThemePicker(string key) => new Picker(key)
    {
        Title = "Theme",
        Style = "segmented",
        Options = Presets.Select(p => new PickerOption { Value = p.Id, Title = p.Title }).ToArray(),
        Selection = Current.Id,
        Changed = id => SetState(() =>
        {
            _preset = Math.Max(0, Array.FindIndex(Presets, p => p.Id == id));
            Console.WriteLine($"MSUI_STYLING theme={Current.Id}");
        }),
    };

    private Element FormTab() => new NavigationStack("native.styling.form.stack")
    {
        Children =
        [
            new Form("native.styling.form")
            {
                Title = "Appearance",
                BackgroundLight = Palette.Light("page"),
                BackgroundDark = Palette.Dark("page"),
                RowBackgroundLight = Palette.Light("card"),
                RowBackgroundDark = Palette.Dark("card"),
                NavigationBarBackgroundLight = Palette.Light("page"),
                NavigationBarBackgroundDark = Palette.Dark("page"),
                NavigationBarColorScheme = Current.Scheme,
                TabBarBackgroundLight = Palette.Light("surface"),
                TabBarBackgroundDark = Palette.Dark("surface"),
                TabBarColorScheme = Current.Scheme,
                Children =
                [
                    new Section("native.styling.form.theme")
                    {
                        Title = "Theme",
                        HeaderSize = 13,
                        HeaderWeight = 700,
                        HeaderColorLight = Palette.Light("secondary"),
                        HeaderColorDark = Palette.Dark("secondary"),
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
                        HeaderColorLight = Palette.Light("secondary"),
                        HeaderColorDark = Palette.Dark("secondary"),
                        Children =
                        [
                            new Toggle("native.styling.form.reminders") { Title = "Daily reminders", IsOn = _reminders, Changed = on => SetState(() => _reminders = on) },
                            new TextField("native.styling.form.notes")
                            {
                                Placeholder = "Notes for your tutor",
                                Value = _notes,
                                PlaceholderColorLight = Palette.Light("secondary"),
                                PlaceholderColorDark = Palette.Dark("secondary"),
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
                // The sheet content pads itself and fills a rectangle in the safe area, as Swift code writes it.
                Destination = _sheet
                    ? SheetContent()
                        .Padding(24)
                        .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                        .Background(Shape.Rectangle.Fill(Palette.Role("surface")))
                    : null,
                Dismissed = _ => _sheet = false,
                Children = [Cards()],
            },
        ],
    };

    private Element SheetContent() => new VStack("native.styling.sheet.content")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            ThemeText("native.styling.sheet.title", "Sheet padding", 20, "text", heading: true, weight: 700),
            ThemeText("native.styling.sheet.body", "The sheet content has 24 points of padding on each side.", 15, "secondary"),
        ],
    }
    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier("native.styling.sheet.content");

    private Element Cards() => new Scroll("native.styling.cards")
            {
                Title = "Dashboard",
                BackgroundLight = Palette.Light("page"),
                BackgroundDark = Palette.Dark("page"),
                NavigationBarBackgroundLight = Palette.Light("page"),
                NavigationBarBackgroundDark = Palette.Dark("page"),
                NavigationBarColorScheme = Current.Scheme,
                TabBarBackgroundLight = Palette.Light("surface"),
                TabBarBackgroundDark = Palette.Dark("surface"),
                TabBarColorScheme = Current.Scheme,
                Children =
                [
                    ThemePicker("native.styling.cards.theme.picker"),
                    Card("native.styling.card.progress",
                        ThemeText("native.styling.card.progress.title", "Today's plan", 20, "text", heading: true, weight: 700),
                        ThemeText("native.styling.card.progress.body", "3 of 5 activities done", 15, "secondary"),
                        new HStack("native.styling.card.progress.symbols")
                        {
                            Children =
                            [
                                new Symbol("native.styling.card.symbol.flame") { Name = "flame.fill", Size = 22, ColorLight = Palette.Light("accent"), ColorDark = Palette.Dark("accent") },
                                new Symbol("native.styling.card.symbol.star") { Name = "star.circle.fill", Size = 22, RenderingMode = "hierarchical", ColorLight = Palette.Light("primary"), ColorDark = Palette.Dark("primary") },
                                new Symbol("native.styling.card.symbol.cloud") { Name = "cloud.sun.fill", Size = 22, RenderingMode = "multicolor" },
                            ],
                        }),
                    Card("native.styling.card.buttons",
                        Button("native.styling.button.primary", "Start", Current.Radius, enabled: true),
                        Button("native.styling.button.disabled", "Disabled", Current.Radius, enabled: false),
                        Button("native.styling.button.group", "Group corners", Current.SmallRadius, enabled: true),
                        ThemeText("native.styling.button.taps", $"Taps: {_taps}", 13, "secondary", scaled: false),
                        new Button("native.styling.sheet.open") { Title = "Open sheet", Action = () => _sheet = true },
                        new Button("native.styling.root.probe")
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
                        ThemeText("native.styling.root.probes", $"Probes: {_probes}", 13, "secondary", scaled: false)),
                    Card("native.styling.card.swatches",
                        ThemeText("native.styling.card.swatches.title", "Themes", 17, "text", heading: true, weight: 700),
                        new VGrid("native.styling.swatches")
                        {
                            Columns = 3,
                            Spacing = 12,
                            RowSpacing = 12,
                            Children = Presets.Select((p, i) => (Element)new SampleCircle($"native.styling.swatch.{p.Id}")
                            {
                                Diameter = 40,
                                FillLight = SwatchColor(p),
                                FillDark = SwatchColor(p),
                                BorderLight = i == _preset ? Palette.Light("accent") : "",
                                BorderDark = i == _preset ? Palette.Dark("accent") : "",
                                BorderWidth = i == _preset ? 3 : 0,
                            }).ToArray(),
                        }),
                    // Enough content to scroll, so the tab bar minimizes on scroll down.
                    Card("native.styling.card.recent",
                        [ThemeText("native.styling.card.recent.title", "Recent activity", 17, "text", heading: true, weight: 700),
                         .. Enumerable.Range(1, 12).Select(i => (Element)ThemeText($"native.styling.card.recent.{i}", $"Session {i}: 10 words reviewed", 15, "secondary"))]),
                ],
            };

    private static string SwatchColor(Preset preset) =>
        new SwiftUIPaletteReader(preset.Palette).Primary;

    private Element Card(string key, params Element[] children) => new VStack(key)
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 10,
        Children = children,
    }
    .Padding(16)
    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
    .Background(Shape.RoundedRectangle(16).Fill(Palette.Role("card")))
    .Overlay(Shape.RoundedRectangle(16).StrokeBorder(Palette.Role("border"), lineWidth: 1))
    .Shadow(15, color: Color.Black.Opacity(0.15), y: 4)
    .AccessibilityElement(children: AccessibilityChildBehavior.Contain)
    .AccessibilityIdentifier(key);

    // The app's Bootstrap button as Swift code writes it: a custom label (theme font, palette
    // colors, padding, a filled and stroked rounded rectangle) on a plain-style button.
    // The Sketchy preset's elliptical per-corner radii (GroupCorners) need a custom Shape, which
    // Microsoft.SwiftUI cannot express yet; this button uses one corner radius.
    private Element Button(string key, string title, double radius, bool enabled) => new Button(key)
    {
        Action = () => SetState(() => _taps++),
        Children =
        [
            new Text(key + ".title") { Value = title }
                .Font(ThemeFont(16 * _scale, 600, false))
                .ForegroundStyle(Palette.Role("onPrimary"))
                .Padding(new EdgeInsets(10, 16, 10, 16))
                .Frame(maxWidth: double.PositiveInfinity, minHeight: 44)
                .Background(Shape.RoundedRectangle(radius).Fill(Palette.Role("primary")))
                .Overlay(Shape.RoundedRectangle(radius).StrokeBorder(Palette.Role("primary"), lineWidth: Current.ButtonBorder)),
        ],
    }
    .ButtonStyle(PrimitiveButtonStyle.Plain)
    .Disabled(!enabled)
    .Opacity(enabled ? 1 : 0.65);

    // The app owns its theme: a text in the theme face, at the theme scale, in a palette role color.
    // `scaled` texts also follow Dynamic Type: a theme face uses Font.custom(_:size:) (relative to body,
    // as in SwiftUI). The system face at a point size does not scale in SwiftUI either; that needs a
    // @ScaledMetric adapter, which Microsoft.SwiftUI does not have yet.
    private Element ThemeText(string key, string value, double size, string role, bool heading = false, double weight = 400, bool scaled = true) =>
        new Text(key) { Value = value }
            .Font(ThemeFont(size * _scale, weight, heading, scaled))
            .ForegroundStyle(new SwiftUIPaletteReader(Current.Palette).Role(role));

    private Font ThemeFont(double points, double weight, bool heading, bool scaled = false)
    {
        var bold = weight >= 600;
        var body = bold && Current.BoldFont.Length > 0 ? Current.BoldFont : Current.Font;
        var headingFace = bold && Current.HeadingBoldFont.Length > 0 ? Current.HeadingBoldFont : Current.HeadingFont;
        var face = heading && headingFace.Length > 0 ? headingFace : body;
        if (face.Length > 0)
            return scaled ? Font.Custom(face, points) : Font.CustomFixedSize(face, points);
        return Font.System(points).Weight(bold ? FontWeight.Bold : FontWeight.Regular);
    }

    // Reads a palette string ("role=#light/#dark;...") for the theme swatches and the text colors.
    private readonly record struct SwiftUIPaletteReader(string Palette)
    {
        public string Primary => Hexes("primary")[0];

        public string Light(string role) => Hexes(role)[0];

        public string Dark(string role) => Hexes(role)[^1];

        public Color Role(string role)
        {
            var hexes = Hexes(role);
            return hexes.Length > 1 ? Color.Dynamic(Color.FromHex(hexes[0]), Color.FromHex(hexes[1])) : Color.FromHex(hexes[0]);
        }

        private string[] Hexes(string role) => Palette.Split(';')
            .Select(entry => entry.Split('='))
            .Where(parts => parts.Length == 2 && parts[0] == role)
            .Select(parts => parts[1].Split('/'))
            .FirstOrDefault() ?? [""];
    }
}
