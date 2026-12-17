#if __IOS__
using System.Text;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p42: G8b Swift extension ABI. The sample extension (samples/MicrosoftSwiftUI.SampleExtension)
// registers "sample.rating"; a provider built for ABI 2, a missing provider and a provider with a
// colliding kind must be rejected (the colliding provider's other kind is rolled back).
// The rating view gets its payload and child from C# and sends "rate:<n>" back.
internal sealed class Parity42Screen : Component
{
    private readonly string _registration;
    private int _value = 2;
    private string _message = "none";

    public Parity42Screen()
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

    protected override Element Body() => new VStack("p42.stack")
    {
        Spacing = 8,
        Children =
        [
            new Text("x.registration") { Value = _registration },
            new Text("x.message") { Value = $"message={_message} value={_value}" },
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
#endif
