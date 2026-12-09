using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.ApiCompileTests;

// G5: every SwiftUI ButtonRole that the runtime accepts must compile with no NEXT1004.
internal static class ButtonRoles
{
    internal static Element[] Buttons() =>
    [
        new Button("role.none") { Role = "" },
        new Button("role.destructive") { Role = "destructive" },
        new Button("role.cancel") { Role = "cancel" },
        new Button("role.close") { Role = "close" },
        new Button("role.confirm") { Role = "confirm" },
    ];

    internal static DialogAction[] Actions() =>
    [
        new DialogAction { Role = "close" },
        new DialogAction { Role = "confirm" },
    ];
}
