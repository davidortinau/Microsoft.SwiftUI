using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class ButtonRoleProbe : Component
{
    private string _event = "No action";

    protected override Element Body() => new NavigationStack("nav")
    {
        Children = [
            new Text("event") { Value = _event }.Toolbar(
                new ToolbarItem("close-item")
                {
                    Placement = "cancellationAction",
                    Children = [
                        new Button("close")
                        {
                            Title = "Close role", Role = "close",
                            Action = () => _event = "Close action"
                        }
                    ]
                },
                new ToolbarItem("confirm-item")
                {
                    Placement = "confirmationAction",
                    Children = [
                        new Button("confirm")
                        {
                            Title = "Confirm role", Role = "confirm",
                            Action = () => _event = "Confirm action"
                        }
                    ]
                })
        ]
    };
}
