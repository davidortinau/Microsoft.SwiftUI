using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen p39counters: the G1/G2 update-scope probe. A leaf state change must evaluate only the
// leaf body and send only the leaf value; a modifier-only change must send only the modifier chain.
// "Read" shows the counter change since the previous read (taken before its own render), so the test
// sees the work of the renders between two reads. Each body count is "view/common/chain" (the three
// native layers of a node). "unlisted" is the count of all other bodies (other keys and runtime helper
// views), so a body that no listed key explains is seen. The TextField has a controlled value, which is
// read on each patch. The nested component checks that a component host does not count a second node.
internal sealed class Parity39Screen : Component
{
    private int _count;
    private bool _dim;
    private string _readout = "none";
    private SwiftUICounters _last;
    private int _lastTotal;
    private readonly Dictionary<string, int> _lastBodies = new();
    private readonly Inner _inner = new();

    private static readonly string[] Keys =
        ["native.p39.counters", "c.leaf", "c.sibling", "c.field", "c.bump", "c.dim", "c.read", "c.readout", "c.inner"];

    public Parity39Screen() => SwiftUIDiagnostics.CountersEnabled = true;

    protected override Element Body() => new VStack("native.p39.counters")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 16,
        Children =
        [
            new Text("c.leaf") { Value = $"count {_count}" }.Opacity(_dim ? 0.5 : 1),
            new Text("c.sibling") { Value = "sibling" },
            new TextField("c.field") { Value = "fixed" },
            new Button("c.bump") { Title = "Bump", Action = () => _count++ },
            new Button("c.dim") { Title = "Dim", Action = () => _dim = !_dim },
            new Button("c.read") { Title = "Read", Action = Read },
            new Text("c.readout") { Value = _readout },
            new ComponentHost("c.nested", _inner),
        ],
    };

    private sealed class Inner : Component
    {
        protected override Element Body() => new Text("c.inner") { Value = "inner" };
    }

    private void Read()
    {
        var now = SwiftUIDiagnostics.Snapshot();
        var delta = now - _last;
        _last = now;
        var listed = 0;
        var bodies = Keys.Select(key =>
        {
            var (view, common, chain) = (Change(key), Change("common:" + key), Change("chain:" + key));
            listed += view + common + chain;
            return $"{key}={view}/{common}/{chain}";
        }).ToList();
        var total = SwiftUIDiagnostics.TotalBodyEvaluations;
        var unlisted = total - _lastTotal - listed;
        _lastTotal = total;
        // A native event renders after its handler, so the handler only changes the field.
        _readout =
            $"renders={delta.Renders} nodes={delta.NodesCreated} sets={delta.PropertySets} bytes={delta.PropertyBytes} " +
            $"modifiers={delta.ModifierSets} objects={delta.ModifierObjects} structure={delta.StructureSets} " +
            $"reads={delta.NativeReads} bodies {string.Join(" ", bodies)} unlisted={unlisted}";
    }

    private int Change(string key)
    {
        var total = SwiftUIDiagnostics.BodyEvaluations(key);
        var change = total - _lastBodies.GetValueOrDefault(key);
        _lastBodies[key] = total;
        return change;
    }
}
