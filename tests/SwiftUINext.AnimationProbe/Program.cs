using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

NextApplication.Run<Component>(() => System.Environment.GetEnvironmentVariable("GAP_MODE") switch
{
    "apichecks" => new ApiValidationProbe(),
    "date" => new DatePickerProbe(),
    "datechecks" => new DatePickerChecks(),
    "toolbar" => new ToolbarProbe(),
    "trailing" => new TrailingToolbarProbe(),
    "roles" => new ButtonRoleProbe(),
    "rolestyle" => new ButtonRoleProbe(),
    "editor" => new EditorProbe(),
    "gradient" => new GradientProbe(),
    "press" or "sheet" or "transition" => new RuntimeApiProbe(),
    "hit" => new HitTestingProbe(),
    _ => new AnimationProbe()
});

sealed class AnimationProbe : Component
{
    private int _value = 2;
    private double _offset = 80;

    private sealed record Collision(int Value)
    {
        public override int GetHashCode() => 0;
    }

    protected override Element Body() => new VStack("root")
    {
        Children = [
            new Button("coalesce")
            {
                Title = "Coalesce 2 to 3 to 2",
                Action = () => DispatchQueue.MainQueue.DispatchAfter(
                    new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(2)), () =>
                    {
                        SetState(() => { _value = 3; _offset = -80; });
                        SetState(() => _value = 2);
                        GC.Collect();
                    })
            },
            new Text("motion") { Value = "Motion" }.Frame(width: 120, height: 60)
                .Background(Color.Red).Offset(x: _offset)
        ]
    }.Animation(Animation.Linear(4), new Collision(_value));
}
