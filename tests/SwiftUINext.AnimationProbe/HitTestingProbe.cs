using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

sealed class HitTestingProbe : Component
{
    private int _a;
    private int _b;
    private double _c;
    private double _d;

    protected override Element Body() => new VStack("root")
    {
        Spacing = 0,
        Children = [
            new Text("state") { Value = $"a={_a} b={_b} c={(_c > 0.5 ? 1 : 0)} d={(_d > 0.5 ? 1 : 0)}" },
            new Button("buttonA") { Title = "Button A", Action = () => _a++ }.Frame(width: 240, height: 80),
            Cover("coverA").AllowsHitTesting(false),
            new Button("buttonB") { Title = "Button B", Action = () => _b++ }.Frame(width: 240, height: 80),
            Cover("coverB"),
            new Slider("sliderC") { Value = _c, Changed = value => _c = value }.Frame(width: 240, height: 80),
            Cover("coverC").AllowsHitTesting(false),
            new Slider("sliderD") { Value = _d, Changed = value => _d = value }.Frame(width: 240, height: 80),
            Cover("coverD")
        ]
    };

    private static Text Cover(string id) => new Text(id) { Value = id }
        .Frame(width: 240, height: 80).Background(Color.Red.Opacity(0.3)).Offset(y: -80);
}
