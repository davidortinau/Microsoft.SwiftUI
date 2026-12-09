using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class ToolbarProbe : Component
{
    private bool _focus;
    private string _input = "";
    private readonly List<string> _events = [];

    protected override Element Body() => new NavigationStack("nav")
    {
        Children = [
            new VStack("toolbar-root")
            {
                Children = [
                    new TextField("input")
                    {
                        Placeholder = "Type here", Value = _input,
                        Changed = value => _input = value,
                        Focused = _focus, FocusChanged = value => _focus = value
                    },
                    new Text("toolbar-events") { Value = string.Join(",", _events) }
                ]
            }.Padding(20).Toolbar(
                new ToolbarItemGroup("keyboard-group")
                {
                    Placement = "keyboard",
                    Children = [
                        new Button("left") { Title = "Left", Action = () => _events.Add("left") },
                        new Spacer("keyboard-gap"),
                        new Button("right") { Title = "Right", Action = () => _events.Add("right") }
                    ]
                },
                new ToolbarSpacer("toolbar-space") { Placement = "keyboard" },
                new ToolbarItem("done-item")
                {
                    Placement = "keyboard",
                    Children = [new Button("done") { Title = "Done", Action = () => _focus = false }]
                })
        ]
    };
}

sealed class TrailingToolbarProbe : Component
{
    private bool _focus;
    private string _input = "";
    private int _count;
    private int _closed;

    protected override Element Body() => new NavigationStack("nav")
    {
        Children = [
            new VStack("root")
            {
                Children = [
                    new TextField("input")
                    {
                        Placeholder = "Type here", Value = _input, Changed = value => _input = value,
                        Focused = _focus, FocusChanged = value => _focus = value
                    },
                    new Text("count") { Value = $"Count {_count}" },
                    new Text("closed") { Value = $"Closed {_closed}" },
                    new Button("rerender") { Title = "Rerender", Action = () => _count++ }
                ]
            }.Padding(20).Toolbar(
                new ToolbarItemGroup("keyboard-group")
                {
                    Placement = "keyboard",
                    Children = [
                        new Spacer("keyboard-gap"),
                        new Button("done")
                        {
                            Title = "Done", SystemImage = "xmark",
                            Action = () => { _closed++; _focus = false; }
                        }.LabelStyle(LabelStyle.IconOnly)
                    ]
                })
        ]
    };
}
