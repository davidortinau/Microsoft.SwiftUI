using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class ButtonRoleProbe : Component
{
    private string _event = "No action";

    protected override Element Body() =>
        System.Environment.GetEnvironmentVariable("GAP_MODE") == "rolestyle"
        ? new VStack("styled")
        {
            Children = [
                new Button("close")
                {
                    Title = "Close role", Role = "close", Action = () => _event = "Close action"
                },
                new Button("confirm")
                {
                    Title = "Confirm role", Role = "confirm", Action = () => _event = "Confirm action"
                },
                new Button("none") { Title = "No role", Action = () => _event = "No role action" },
                new Text("event") { Value = _event }
            ]
        }.ButtonStyle(new RoleReportingStyle())
        : new NavigationStack("nav")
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

    private sealed class RoleReportingStyle : ButtonStyle
    {
        public override Element MakeBody(ButtonStyleConfiguration configuration) => new VStack("style")
        {
            Children = [
                configuration.Label,
                new Text("role") { Value = "role=" + configuration.Role }
            ]
        };
    }
}
