using System.Text;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// G8b on macOS: the same registrations and view as Parity42Screen (iOS). MSUI_G8_SCREEN=p42.
internal sealed class MacParity42Screen : Component
{
    private readonly string _registration;
    private int _value = 2;
    private string _message = "none";

    public MacParity42Screen()
    {
        var rating = SwiftUIExtensions.Register("MSUISampleRatingExtension");
        var future = SwiftUIExtensions.Register("MSUISampleFutureExtension");
        var missing = SwiftUIExtensions.Register("MSUINoSuchExtension");
        var again = SwiftUIExtensions.Register("MSUISampleRatingExtension");
        var colliding = SwiftUIExtensions.Register("MSUISampleCollidingExtension");
        _registration = $"abi={SwiftUIExtensions.AbiVersion} rating={rating} future={future} missing={missing} again={again} colliding={colliding} " +
            $"known={SwiftUIExtensions.IsRegistered("sample.rating")} futureKnown={SwiftUIExtensions.IsRegistered("sample.future")} " +
            $"extraKnown={SwiftUIExtensions.IsRegistered("sample.extra")}";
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
