using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class RuntimeApiProbe : Component
{
    private readonly string _mode = System.Environment.GetEnvironmentVariable("GAP_MODE") ?? "";
    private readonly List<string> _events = [];
    private bool _show;
    private bool _blue;

    protected override Element Body() => _mode switch
    {
        "press" => new VStack("root")
        {
            Children = [
                new Text("target") { Value = "Hold here" }.Frame(width: 240, height: 100)
                    .Background(Color.Blue)
                    .OnLongPressGesture(perform: () => _events.Add("perform"),
                        onPressingChanged: value => _events.Add(value ? "true" : "false")),
                new Text("events") { Value = string.Join(",", _events) }
            ]
        },
        "sheet" => new Sheet("sheet")
        {
            Detents = "medium",
            Children = [new Button("show") { Title = "Show sheet", Action = () => _show = true }],
            Destination = _show ? new VStack("destination")
            {
                Children = [
                    new Text("label") { Value = "Sheet content" },
                    new Button("change") { Title = "Change color", Action = () => _blue = true },
                    new Button("close") { Title = "Close sheet", Action = () => _show = false }
                ]
            }.PresentationBackground(_blue ? Color.Blue : Color.Red) : null
        },
        _ => new VStack("root")
        {
            Spacing = 0,
            Children = [
                new Button("toggle")
                {
                    Title = "Toggle transition",
                    Action = () => DispatchQueue.MainQueue.DispatchAfter(
                        new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(2)),
                        () => SetState(() => _show = !_show))
                }.Frame(width: 240, height: 44),
                new VStack("container")
                {
                    Children = _show ? [
                        new Text("toast") { Value = "Toast" }.Frame(width: 200, height: 60)
                            .Background(Color.Blue)
                            .Transition(AnyTransition.Move(TransitionEdge.Bottom).Combined(AnyTransition.Opacity))
                    ] : []
                }.Frame(width: 300, height: 100)
            ]
        }.Animation(Animation.Linear(4), _show)
    };
}
