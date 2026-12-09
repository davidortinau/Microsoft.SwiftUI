using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class ApiValidationProbe : Component
{
    protected override Element Body()
    {
        static string Result(Action action)
        {
            try { action(); return "accepted"; }
            catch (ArgumentException error) { Console.WriteLine(error); return error.GetType().Name; }
            catch (PlatformNotSupportedException error) { Console.WriteLine(error); return error.GetType().Name; }
        }
        Text Check(string key, Action action) => new(key) { Value = $"{key}={Result(action)}" };
        return new VStack("checks")
        {
            Children = [
                Check("invalid-button", () => _ = new Button("button") { Role = "invalid" }),
                Check("invalid-dialog", () => _ = new DialogAction { Role = "invalid" }),
                Check("null-role", () => _ = new Button("button") { Role = null! }),
                Check("invalid-toolbar", () => _ = new Text("root").Toolbar(new Text("invalid"))),
                Check("null-toolbar-item", () => _ = new Text("root").Toolbar([null!])),
                Check("valid-roles", () => {
                    foreach (var role in new[] { "", "cancel", "destructive" })
                        _ = new Button("button") { Role = role };
                }),
                Check("close", () => _ = new Button("button") { Role = "close" }),
                Check("confirm", () => _ = new DialogAction { Role = "confirm" }),
                Check("toolbar-spacer", () => _ = new Text("root").Toolbar(new ToolbarSpacer("space"))),
                Check("window-toolbar", () => _ = new Text("root").ToolbarVisibility(Visibility.Visible, Enum.Parse<ToolbarPlacement>("WindowToolbar")))
            ]
        };
    }
}
