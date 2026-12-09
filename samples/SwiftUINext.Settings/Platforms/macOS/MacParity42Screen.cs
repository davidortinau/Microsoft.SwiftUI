using System.Text;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// G8b on macOS: the same registrations and view as Parity42Screen (iOS). SWIFTUINEXT_G8_SCREEN=p42.
internal sealed class MacParity42Screen : Component
{
    private readonly string _registration;
    private int _value = 2;
    private string _message = "none";

    public MacParity42Screen()
    {
        var rating = NextExtensions.Register("NXTSampleRatingExtension");
        var future = NextExtensions.Register("NXTSampleFutureExtension");
        var missing = NextExtensions.Register("NXTNoSuchExtension");
        var again = NextExtensions.Register("NXTSampleRatingExtension");
        var colliding = NextExtensions.Register("NXTSampleCollidingExtension");
        _registration = $"abi={NextExtensions.AbiVersion} rating={rating} future={future} missing={missing} again={again} colliding={colliding} " +
            $"known={NextExtensions.IsRegistered("sample.rating")} futureKnown={NextExtensions.IsRegistered("sample.future")} " +
            $"extraKnown={NextExtensions.IsRegistered("sample.extra")}";
    }

    internal string Registration => _registration;
    internal string MessageText => $"message={_message} value={_value}";

    protected override Element Body() => new VStack("p42.stack")
    {
        Spacing = 8,
        Children =
        [
            new Text("x.registration") { Value = _registration },
            new Text("x.message") { Value = MessageText },
            new Button("x.reset") { Title = "Reset", Action = () => _value = 0 },
            new ExtensionView("x.rating")
            {
                Kind = "sample.rating",
                Payload = Encoding.UTF8.GetBytes($$"""{"value":{{_value}},"max":5}"""),
                Message = message =>
                {
                    _message = message;
                    if (message.StartsWith("rate:", StringComparison.Ordinal))
                        _value = int.Parse(message.AsSpan(5));
                },
                Children = [new Text("x.caption") { Value = $"Caption {_value}" }],
            },
            new ExtensionView("x.unknown") { Kind = "sample.unknown" },
        ],
    };
}
