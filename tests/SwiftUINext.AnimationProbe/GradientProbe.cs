using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class GradientProbe : Component
{
    private bool _reversed;
    protected override Element Body()
    {
        var gradient = new LinearGradient(
            [Color.Red, Color.Blue],
            _reversed ? UnitPoint.Trailing : UnitPoint.Leading,
            _reversed ? UnitPoint.Leading : UnitPoint.Trailing);
        var stops = new LinearGradient(
            [new GradientStop(Color.Red, 0), new GradientStop(Color.Green, 0.2), new GradientStop(Color.Blue, 1)],
            UnitPoint.Top, UnitPoint.Bottom);
        return new VStack("gradient-root")
        {
            Spacing = 16,
            Children = [
                new Text("fill") { Value = "" }.Frame(width: 240, height: 60)
                    .Background(Shape.Rectangle.Fill(gradient)),
                new Text("background") { Value = "" }.Frame(width: 240, height: 60).Background(stops),
                new Text("foreground") { Value = "Gradient" }.Font(Font.System(40)).ForegroundStyle(gradient),
                new Button("reverse") { Title = "Reverse gradient", Action = () => _reversed = !_reversed }
            ]
        };
    }
}
