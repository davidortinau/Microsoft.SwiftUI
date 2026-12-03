using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Native;

namespace SwiftUINext.Beans;

internal sealed class ShopMapScreen
{
    private readonly NXTMap _map;
    private readonly NXTText _selection;
    private readonly NXTCaption _camera;
    private string _selectedId = "";
    private int _tapCount;
    private int _cameraCount;
    private int _resetCount;
    private bool _separated;

    public ShopMapScreen()
    {
        _map = NextUI.Map("shops.map", Pins(false), "", "", 37.77, -122.43, 0.12, 0.12, 320);
        _selection = NextUI.Text("shops.selection", "Selection: None; events: 0");
        _camera = NextUI.Caption("shops.camera", "Camera: waiting");
        _map.SetPinTapped(OnPinTapped);
        _map.SetCameraChanged(OnCameraChanged);

        var reset = NextUI.Button("shops.reset", NextUI.Text("shops.reset.label", "Reset camera"));
        reset.SetAction(() => _map.ResetToken = (++_resetCount).ToString());
        var separate = NextUI.Button("shops.separate", NextUI.Text("shops.separate.label", "Separate / overlap pins"));
        separate.SetAction(() =>
        {
            _separated = !_separated;
            _map.Pins = Pins(_separated);
        });
        var resize = NextUI.Button("shops.resize", NextUI.Text("shops.resize.label", "Change map height"));
        resize.SetAction(() => _map.Height = _map.Height == 320 ? 240 : 320);

        Root = NextUI.Page("shops.page", "Shop map",
            NextUI.Caption("shops.fixture", "Sample locations, not saved shops"),
            _map, _selection, _camera, reset, separate, resize,
            NextUI.Caption("shops.help", "Tap a pin twice to clear. Tap the map to clear. The last pin is on top at an overlap."));
    }

    public NXTPage Root { get; }

    private static NXTMapPin[] Pins(bool separated) =>
    [
        NextUI.MapPin("market", "Market", 37.79, -122.42),
        NextUI.MapPin("mission", "Mission", 37.755, -122.44),
        NextUI.MapPin("annex", "Annex", 37.755, separated ? -122.405 : -122.44)
    ];

    private void OnPinTapped(string id)
    {
        if (id.Length != 0 && !_map.Pins.Any(pin => pin.Identifier == id))
            throw new InvalidOperationException($"Unknown shop pin: {id}");
        _selectedId = id.Length == 0 || _selectedId == id ? "" : id;
        _map.SelectedId = _selectedId;
        _tapCount++;
        var title = _map.Pins.FirstOrDefault(pin => pin.Identifier == _selectedId)?.Title ?? "None";
        _selection.Value = $"Selection: {title}; events: {_tapCount}";
        Console.WriteLine($"MAP_PIN id={id} selected={_selectedId} events={_tapCount} main={Foundation.NSThread.IsMain}");
    }

    private void OnCameraChanged(NXTMapCamera camera)
    {
        _cameraCount++;
        _camera.Value = $"Camera: {camera.Reason}; events: {_cameraCount}";
        Console.WriteLine(FormattableString.Invariant(
            $"MAP_CAMERA reason={camera.Reason} events={_cameraCount} lat={camera.Latitude:F7} lon={camera.Longitude:F7} distance={camera.Distance:F2} heading={camera.Heading:F3} pitch={camera.Pitch:F3} size={camera.Width}x{camera.Height}"));
    }
}
