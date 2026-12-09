using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G5: button and label styles that the analyzer (NEXT1001) must accept, and closed values that it cannot
// or need not reject (NEXT1004).
internal static class ButtonAndLabelStyles
{
    internal static Element[] ButtonStyles() =>
    [
        new Button("bs.button").ButtonStyle(PrimitiveButtonStyle.Bordered),
        new Menu("bs.menu").ButtonStyle(PrimitiveButtonStyle.Plain),
        new PhotosPicker("bs.photos").ButtonStyle(PrimitiveButtonStyle.Bordered),
        new Toggle("bs.toggle").ButtonStyle(PrimitiveButtonStyle.Bordered),
        new Picker("bs.picker").ButtonStyle(PrimitiveButtonStyle.Plain),
        new HStack("bs.stack") { Children = [new Button("bs.inner")] }.ButtonStyle(PrimitiveButtonStyle.Bordered),
    ];

    internal static Element[] LabelStyles() =>
    [
        new Button("ls.button") { SystemImage = "star" }.LabelStyle(LabelStyle.IconOnly),
        new Menu("ls.menu").LabelStyle(LabelStyle.TitleOnly),
        new PhotosPicker("ls.photos").LabelStyle(LabelStyle.IconOnly),
        new VStack("ls.stack") { Children = [new Button("ls.inner")] }.LabelStyle(LabelStyle.IconOnly),
    ];

    internal static Element[] Values(bool wide, int mode, string fromData, string? maybe) =>
    [
        new Tabs("v.tabs") { Style = wide ? "sidebarAdaptable" : "tabBarOnly" },
        new Picker("v.picker") { Style = mode switch { 0 => "menu", 1 => "segmented", _ => "inline" } },
        new Picker("v.data") { Style = fromData },
        new SplitView("v.split") { Style = maybe ?? "balanced" },
    ];
}
