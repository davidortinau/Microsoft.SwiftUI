using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen g1list / g1form / g1stack: the G1 update-scope probe inside containers. The rows are a
// ForEach equivalent (a keyed Children array built from data). One row ("g.row.b") shows the state; a leaf
// state change must evaluate only that row body and no sibling or container body. "Read" works as in p39 (Parity39Screen).
internal sealed class ScopeIdentity1Screen : Component
{
    private static readonly string[] Ids = ["a", "b", "c", "d"];
    private readonly string _variant;
    private int _count;
    private string _readout = "none";
    private SwiftUICounters _last;
    private int _lastTotal;
    private readonly Dictionary<string, int> _lastBodies = new();
    private readonly string[] _keys;

    public ScopeIdentity1Screen(string variant)
    {
        _variant = variant;
        _keys = [.. ContainerKeys(), .. Ids.Select(id => "g.row." + id), "g.bump", "g.read", "g.readout"];
        SwiftUIDiagnostics.CountersEnabled = true;
    }

    private string[] ContainerKeys() => _variant switch
    {
        "list" => ["g.root", "g.list"],
        "form" => ["g.root", "g.form", "g.section"],
        _ => ["g.root", "g.nav", "g.navbody"],
    };

    private Element[] Rows() =>
        [.. Ids.Select(id => new Text("g.row." + id) { Value = id == "b" ? $"row b {_count}" : $"row {id}" })];

    protected override Element Body()
    {
        Element container = _variant switch
        {
            "list" => new List("g.list") { Children = Rows() },
            "form" => new Form("g.form") { Children = [new Section("g.section") { Title = "Rows", Children = Rows() }] },
            _ => new NavigationStack("g.nav") { Children = [new VStack("g.navbody") { Children = Rows() }] },
        };
        return new VStack("g.root")
        {
            Spacing = 8,
            Children =
            [
                new Button("g.bump") { Title = "Bump", Action = () => _count++ },
                new Button("g.read") { Title = "Read", Action = Read },
                new Text("g.readout") { Value = _readout },
                container,
            ],
        };
    }

    private void Read()
    {
        var now = SwiftUIDiagnostics.Snapshot();
        var delta = now - _last;
        _last = now;
        var listed = 0;
        var bodies = _keys.Select(key =>
        {
            var (view, common, chain) = (Change(key), Change("common:" + key), Change("chain:" + key));
            listed += view + common + chain;
            return $"{key}={view}/{common}/{chain}";
        }).ToList();
        var total = SwiftUIDiagnostics.TotalBodyEvaluations;
        var unlisted = total - _lastTotal - listed;
        _lastTotal = total;
        _readout =
            $"renders={delta.Renders} nodes={delta.NodesCreated} sets={delta.PropertySets} " +
            $"modifiers={delta.ModifierSets} structure={delta.StructureSets} " +
            $"bodies {string.Join(" ", bodies)} unlisted={unlisted}";
    }

    private int Change(string key)
    {
        var total = SwiftUIDiagnostics.BodyEvaluations(key);
        var change = total - _lastBodies.GetValueOrDefault(key);
        _lastBodies[key] = total;
        return change;
    }
}

// -SwiftUIScreen g3identity: the G3 identity probe. 40 keyed rows in a scroll view; each row is a component
// with row-local state (a count and a controlled text draft). "Parent" changes only the parent header;
// "Move" swaps rows 20 and 21 by key. Row state, text focus, and scroll position must stay.
internal sealed class ScopeIdentity3Screen : Component
{
    private readonly Dictionary<int, RowComponent> _rows = new();
    private readonly List<int> _order = [.. Enumerable.Range(0, 40)];
    private int _generation;

    protected override Element Body() => new VStack("i.root")
    {
        Spacing = 4,
        Children =
        [
            new Text("i.gen") { Value = $"gen {_generation}" },
            new HStack("i.controls")
            {
                Spacing = 16,
                Children =
                [
                    new Button("i.parent") { Title = "Parent", Action = () => _generation++ },
                    new Button("i.move") { Title = "Move", Action = Move },
                ],
            },
            new Scroll("i.scroll")
            {
                Spacing = 0,
                Children = [.. _order.Select(id => new ComponentHost("i.host." + id, Row(id)))],
            },
        ],
    };

    private RowComponent Row(int id)
    {
        if (!_rows.TryGetValue(id, out var row))
            _rows[id] = row = new RowComponent(id);
        return row;
    }

    private void Move()
    {
        var a = _order.IndexOf(20);
        var b = _order.IndexOf(21);
        (_order[a], _order[b]) = (_order[b], _order[a]);
    }

    private sealed class RowComponent(int id) : Component
    {
        private int _count;
        private string _draft = "";

        protected override Element Body() => new HStack("i.row." + id)
        {
            Spacing = 8,
            Children =
            [
                new Text("i.count." + id) { Value = $"{id} count {_count}" },
                new Button("i.inc." + id) { Title = "+1", Action = () => _count++ },
                new TextField("i.field." + id) { Value = _draft, Placeholder = "draft " + id, Changed = v => _draft = v },
            ],
        }.Frame(height: 56);
    }
}

// -SwiftUIScreen g3selection: the G3 selection probe. 40 keyed Button rows in a List; the selection is
// app-owned C# state (the List element has no native selection binding) shown with the native
// .isSelected trait and a check mark. "Parent" changes only the header; "Move" swaps rows 20 and 21.
// The selected row must stay selected by key, and the scroll position must stay.
internal sealed class ScopeIdentitySelectionScreen : Component
{
    private readonly List<int> _order = [.. Enumerable.Range(0, 40)];
    private int _generation;
    private int _selected = -1;

    protected override Element Body() => new VStack("s.root")
    {
        Spacing = 4,
        Children =
        [
            new Text("s.gen") { Value = $"gen {_generation} selected {_selected}" },
            new HStack("s.controls")
            {
                Spacing = 16,
                Children =
                [
                    new Button("s.parent") { Title = "Parent", Action = () => _generation++ },
                    new Button("s.move") { Title = "Move", Action = Move },
                ],
            },
            new List("s.list")
            {
                Children = [.. _order.Select(id => new Button("s.row." + id)
                {
                    Title = id == _selected ? $"row {id} ✓" : $"row {id}",
                    AccessibilitySelected = id == _selected,
                    Action = () => _selected = id,
                })],
            },
        ],
    };

    private void Move()
    {
        var a = _order.IndexOf(20);
        var b = _order.IndexOf(21);
        (_order[a], _order[b]) = (_order[b], _order[a]);
    }
}
