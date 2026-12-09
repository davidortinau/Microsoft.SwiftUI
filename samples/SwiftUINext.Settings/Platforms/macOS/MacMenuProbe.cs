using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACMENU=<folder> shows the rows of the plain-SwiftUI menu-width probe (62661a98
// menu-width-probe.swift) in a 600 pt column and prints the width of each row ("NEXT_MACMENU A=...").
// The "Switch" button changes the row D label, to check the label patch from outside (AX press).
// After SWIFTUINEXT_MACMENU_HOLD seconds (default 3) it captures the window to <folder> and exits.
internal sealed class MacMenuProbe : Component
{
    private string _s = "a", _d = "Korean";

    private static Element[] Items(string key) =>
        [new Button($"{key}.korean") { Title = "Korean" }, new Button($"{key}.english") { Title = "English" }];

    private static Element Row(string name, Element row) =>
        row.OnGeometryChange(size => Console.WriteLine($"NEXT_MACMENU {name}={size.Width}"));

    private static Element ChevronLabel(string key, string value = "Korean") => new HStack($"{key}.label")
    {
        Children =
        [
            new Text($"{key}.text") { Value = value },
            new Spacer($"{key}.spacer"),
            new Symbol($"{key}.chevron") { Name = "chevron.down" },
        ],
    };

    // SWIFTUINEXT_MACMENU_ONLY=<variant> shows only a row D variant, to isolate AX nodes.
    private static readonly string? Only = Environment.GetEnvironmentVariable("SWIFTUINEXT_MACMENU_ONLY");

    private Element OnlyD()
    {
        var menu = new Menu("native.macmenu.d")
        {
            Children = [new Button("d.korean") { Title = "Korean" }],
            // "dupkeys": two label views with one key. The first mount must reject them (Duplicate key).
            Label = Only == "dupkeys" ? [new Text("d.text") { Value = "Korean" }, new Text("d.text") { Value = "English" }]
                : Only == "text" ? [new Text("d.text") { Value = "Korean" }]
                : Only == "hstack" ? [ChevronLabel("d")]
                : [ChevronLabel("d").Padding(8).Frame(maxWidth: double.PositiveInfinity).ContentShape(Shape.Rectangle)],
        };
        Element row = Only switch
        {
            "nostyle" => menu,
            "menustyle" => menu.MenuStyle(MenuStyle.Button),
            "buttonstyle" => menu.ButtonStyle(PrimitiveButtonStyle.Plain),
            _ => menu.MenuStyle(MenuStyle.Button).ButtonStyle(PrimitiveButtonStyle.Plain).MenuIndicator(Visibility.Hidden),
        };
        if (Only == "geometry")
            row = Row("D", row);
        return new VStack("native.macmenu") { Alignment = HorizontalAlignment.Leading, Children = [row] }.Padding().Frame(width: 600);
    }

    protected override Element Body() => Only is { Length: > 0 } ? OnlyD() : new VStack("native.macmenu")
    {
        Alignment = HorizontalAlignment.Leading,
        Children =
        [
            Row("A", new Menu("native.macmenu.a")
            {
                Children = Items("a"),
                Label = [new Text("a.text") { Value = "Korean" }.Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)],
            }).Frame(maxWidth: double.PositiveInfinity),
            Row("B", new Menu("native.macmenu.b")
            {
                Children = Items("b"),
                Label = [new Text("b.text") { Value = "Korean" }],
            }.Frame(maxWidth: double.PositiveInfinity)),
            Row("C", new Menu("native.macmenu.c")
            {
                Children = Items("c"),
                Label = [ChevronLabel("c").Frame(maxWidth: double.PositiveInfinity)],
            }.MenuStyle(MenuStyle.BorderlessButton).MenuIndicator(Visibility.Hidden)),
            Row("D", new Menu("native.macmenu.d")
            {
                Children = [new Button("d.korean") { Title = "Korean", Action = () => _d = "Korean" }, new Button("d.english") { Title = "English", Action = () => _d = "English" }],
                // The label key follows the value, so a change replaces the label node (Reconciler SetLabel).
                Label = [ChevronLabel($"d.{_d}", _d).Padding(8).Frame(maxWidth: double.PositiveInfinity).ContentShape(Shape.Rectangle)],
            }.MenuStyle(MenuStyle.Button).ButtonStyle(PrimitiveButtonStyle.Plain).MenuIndicator(Visibility.Hidden)),
            new Button("native.macmenu.switch") { Title = "Switch", Action = () => _d = _d == "Korean" ? "English" : "Korean" },
            Row("E", new Picker("native.macmenu.e")
            {
                Style = "menu", Selection = _s, Changed = v => _s = v,
                Options = [new PickerOption { Value = "a", Title = "Korean" }],
            }.Frame(maxWidth: double.PositiveInfinity)),
        ],
    }.Padding().Frame(width: 600);

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACMENU") is not { Length: > 0 } folder)
            return false;
        var hold = double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_MACMENU_HOLD"),
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 3;
        MacToggleProbe.ActivateAtLaunch();
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(hold)), () =>
        {
            var windows = NSApplication.SharedApplication.DangerousWindows;
            if (windows.Count > 0 && windows[0] is { ContentView: { } content })
                MacToggleProbe.Capture(content.Superview ?? content, Path.Combine(folder, "macmenu-next.png"));
            NSApplication.SharedApplication.Terminate(null);
        });
        NextApplication.Run(() => new MacMenuProbe());
        return true;
    }
}
