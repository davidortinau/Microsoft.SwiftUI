using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p40: the BaristaNotes Phase 1 shape (Tabs > Tab > Navigation > Form) for the .40 gaps.
// The root Form and the pushed Form get only .NavigationTitle (no Form.Title), as in plain SwiftUI
// (PlainProbeTests.test31NavTitle). The Map tab has pins that the test changes.
internal sealed class Parity40Screen : Component
{
    private string _tab = "native.p40.tab.beans";
    private bool _pushed;
    private int _pinSet;
    private string _position = "automatic";
    private string _camera = "none";
    private bool _ignorePosition;
    private string _formTitle = "";
    private bool _near;
    private int _reset;
    private bool _mapPushed;
    private string _note = "";
    private string _story = "";
    private bool _storyFocused;
    private bool _hostPadded;
    private readonly HostChild _hostChild = new();

    private static readonly MapPin[][] PinSets =
    [
        [
            new MapPin { Identifier = "sea", Title = "Seattle", Latitude = 47.61, Longitude = -122.33 },
            new MapPin { Identifier = "por", Title = "Portland", Latitude = 45.52, Longitude = -122.68 },
        ],
        [
            new MapPin { Identifier = "eth", Title = "Ethiopia", Latitude = 9.15, Longitude = 40.49 },
            new MapPin { Identifier = "ken", Title = "Kenya", Latitude = -0.02, Longitude = 37.91 },
        ],
    ];

    protected override Element Body() => new Tabs("native.p40.tabs")
    {
        Selection = _tab,
        Changed = value => _tab = value,
        Children =
        [
            new Tab("native.p40.tab.beans")
            {
                Title = "Beans", Symbol = "cup.and.saucer",
                Children =
                [
                    new NavigationStack("native.p40.nav")
                    {
                        Path = _pushed ? [Detail()] : [],
                        PathChanged = count => { if (count == 0) _pushed = false; },
                        Children = [Root()],
                    },
                ],
            },
            new Tab("native.p40.tab.map")
            {
                Title = "Map", Symbol = "map",
                Children =
                [
                    new NavigationStack("native.p40.map.nav")
                    {
                        Path = _mapPushed ? [MapDetail()] : [],
                        PathChanged = count => { if (count == 0) _mapPushed = false; },
                        Children = [MapRoot()],
                    },
                ],
            },
        ],
    };

    // Pins must follow the camera and the layout: a region or ResetToken change with the same pins,
    // and a pop back to the map page (with the keyboard open or not), keep each pin over its coordinate.
    private Element MapRoot() => new VStack("native.p40.map.stack")
                    {
                        Children =
                        [
                            new HStack("p40.map.buttons")
                            {
                                Children =
                                [
                                    new Button("p40.pins") { Title = "Other pins", Action = () => _pinSet = 1 - _pinSet },
                                    new Button("p40.region") { Title = "Region", Action = () => _position = "region" },
                                    new Button("p40.auto") { Title = "Auto", Action = () => _position = "automatic" },
                                    new Button("p40.ignore") { Title = "Ignore", Action = () => _ignorePosition = true },
                                ],
                            },
                            new HStack("p40.map.buttons2")
                            {
                                Children =
                                [
                                    new Button("p40.near") { Title = "Near", Action = () => { _near = true; _position = "region"; } },
                                    new Button("p40.reset") { Title = "Reset", Action = () => _reset++ },
                                    new Button("p40.mappush") { Title = "Edit", Action = () => _mapPushed = true },
                                ],
                            },
                            new Text("p40.cam") { Value = _camera },
                            new Text("p40.pos") { Value = "position=" + _position },
                            new Map("p40.map")
                            {
                                Pins = PinSets[_pinSet],
                                Position = _position,
                                PositionChanged = value => { if (!_ignorePosition) _position = value; },
                                CenterLatitude = _near ? 46.5 : 51.5, CenterLongitude = _near ? -122.5 : -0.12,
                                LatitudeSpan = _near ? 4 : 2, LongitudeSpan = _near ? 4 : 2,
                                ResetToken = _reset.ToString(),
                                CameraChanged = c => _camera = $"{c.Camera.CenterCoordinate.Latitude:0.0},{c.Camera.CenterCoordinate.Longitude:0.0}",
                                Height = 400,
                            },
                        ],
                    }.NavigationTitle("Map");

    private Element MapDetail() => new Form("native.p40.mapdetail")
    {
        Children =
        [
            new Section("p40.md0")
            {
                Children =
                [
                    new TextField("p40.note") { Placeholder = "Note", Value = _note, Changed = v => _note = v },
                    // Focused + FocusChanged is a binding (SwiftUI @FocusState): setting false closes the keyboard.
                    new TextEditor("p40.story")
                    {
                        Value = _story, Changed = v => _story = v, MinHeight = 80,
                        Focused = _storyFocused, FocusChanged = f => _storyFocused = f,
                    },
                    new Text("p40.focus") { Value = "focus=" + _storyFocused },
                    new Button("p40.done") { Title = "Done", Action = () => _storyFocused = false },
                    new Button("p40.cancel") { Title = "Cancel", Action = () => { _storyFocused = false; _mapPushed = false; } },
                ],
            },
        ],
    }.NavigationTitle("Edit pin");

    private Element Root() => new Form("native.p40.root")
    {
        Children =
        [
            new Section("p40.s0") { Children = [new Text("p40.body") { Value = "root" }] },
            new Section("p40.s1") { Children = [new Button("p40.push") { Title = "Push", Action = () => _pushed = true }] },
            // SwiftUI applies a modifier to any View: a modifier on a ComponentHost applies to the component.
            new Section("p40.s4")
            {
                Children =
                [
                    new Button("p40.hostpad") { Title = "Host padding", Action = () => _hostPadded = !_hostPadded },
                    new Text("p40.hostref") { Value = "ref" },
                    _hostPadded
                        ? new ComponentHost("p40.host", _hostChild).Padding(EdgeSet.Top, 40)
                        : new ComponentHost("p40.host", _hostChild),
                ],
            },
            // A title change must keep the Form's scroll position (one structural identity).
            new Section("p40.s2") { Children = [.. Enumerable.Range(0, 30).Select(i => (Element)new Text("p40.row" + i) { Value = "row " + i })] },
            new Section("p40.s3") { Children = [new Button("p40.title") { Title = "Toggle title", Action = () => _formTitle = _formTitle.Length == 0 ? "Renamed" : "" }] },
        ],
        Title = _formTitle,
    }.NavigationTitle("Beans");

    private static Element Detail() => new Form("native.p40.detail")
    {
        Children = [new Section("p40.d0") { Children = [new Text("p40.detailbody") { Value = "detail" }] }],
    }.NavigationTitle("Edit bean");
}

internal sealed class HostChild : Component
{
    private int _count;

    protected override Element Body() =>
        new Text("p40.hostcount") { Value = "count=" + _count }.OnTapGesture(() => _count++);
}
