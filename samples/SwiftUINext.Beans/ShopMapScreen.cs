using Microsoft.SwiftUI.Next.Elements;
using Microsoft.SwiftUI.Next.Native;
using Microsoft.SwiftUI.Next.Native.Map;

namespace SwiftUINext.Beans;

// State is in C# fields. Body() describes the UI; the reconciler updates only changed native properties.
// Do not rely on field initializers for state: Hot Reload does not run them on a live instance.
internal sealed class ShopMapScreen : Component
{
    private string _selectedId = "";
    private int _tapCount;
    private int _cameraCount;
    private int _resetCount;
    private bool _separated;
    private bool _small;
    private bool _continuous;
    private string _cameraReason = "waiting";

    protected override Element Body()
    {
        var pins = Pins(_separated);
        var title = pins.FirstOrDefault(pin => pin.Identifier == _selectedId)?.Title ?? "None";
        return new List("shops.page")
        {
            Children =
            [
                new Text("shops.fixture") { Value = "Sample locations, not saved shops" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                new Map("shops.map")
                {
                    Pins = pins,
                    SelectedId = _selectedId,
                    ResetToken = _resetCount == 0 ? "" : _resetCount.ToString(),
                    CenterLatitude = 37.77,
                    CenterLongitude = -122.43,
                    LatitudeSpan = 0.12,
                    LongitudeSpan = 0.12,
                    Height = _small ? 240 : NextMapDefaults.MapHeight,
                    PinTapped = id => OnPinTapped(pins, id),
                    CameraChangeFrequency = _continuous ? MapCameraUpdateFrequency.Continuous : MapCameraUpdateFrequency.OnEnd,
                    CameraChanged = OnCameraChanged,
                },
                new Text("shops.selection") { Value = $"Selection: {title}; events: {_tapCount}" },
                new Text("shops.camera") { Value = $"Camera: {_cameraReason}; events: {_cameraCount}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                Button("shops.reset", "Reset camera", () => _resetCount++),
                Button("shops.separate", "Separate / overlap pins", () => _separated = !_separated),
                Button("shops.resize", "Change map height", () => _small = !_small),
                Button("shops.frequency", _continuous ? "Camera events: continuous" : "Camera events: on end", () => _continuous = !_continuous),
                new Text("shops.help") { Value = "Tap a pin twice to clear. Tap the map to clear. The last pin is on top at an overlap." }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
            ],
        }.NavigationTitle("Shop map");
    }

    private static Button Button(string key, string label, Action action) =>
        new(key) { Action = action, Children = [new Text(key + ".label") { Value = label }] };

    private static MapPin[] Pins(bool separated) =>
    [
        new() { Identifier = "market", Title = "Market", Latitude = 37.79, Longitude = -122.42 },
        new() { Identifier = "mission", Title = "Mission", Latitude = 37.755, Longitude = -122.44 },
        new() { Identifier = "annex", Title = "Annex", Latitude = 37.755, Longitude = separated ? -122.405 : -122.44 },
    ];

    private void OnPinTapped(MapPin[] pins, string id)
    {
        if (id.Length != 0 && !pins.Any(pin => pin.Identifier == id))
            throw new InvalidOperationException($"Unknown shop pin: {id}");
        _selectedId = id.Length == 0 || _selectedId == id ? "" : id;
        _tapCount++;
        Console.WriteLine($"MAP_PIN id={id} selected={_selectedId} events={_tapCount} main={Foundation.NSThread.IsMain}");
    }

    private void OnCameraChanged(MapCameraUpdateContext context)
    {
        _cameraCount++;
        _cameraReason = context.Reason;
        var camera = context.Camera;
        var region = context.Region;
        var rect = context.Rect;
        Console.WriteLine(FormattableString.Invariant(
            $"MAP_CAMERA reason={context.Reason} events={_cameraCount} lat={camera.CenterCoordinate.Latitude:F7} lon={camera.CenterCoordinate.Longitude:F7} distance={camera.Distance:F2} heading={camera.Heading:F3} pitch={camera.Pitch:F3} size={context.Width}x{context.Height} region={region.Center.Latitude:F7},{region.Center.Longitude:F7} span={region.Span.LatitudeDelta:F7}x{region.Span.LongitudeDelta:F7} rect={rect.Origin.X:F1},{rect.Origin.Y:F1},{rect.Size.Width:F1}x{rect.Size.Height:F1} frequency={(_continuous ? "continuous" : "onEnd")}"));
    }
}
