using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// -NextScreen p39counters: the G1/G2 update-scope probe. A leaf state change must evaluate only the
// leaf body and send only the leaf value; a modifier-only change must send only the modifier chain.
// "Read" shows the counter change since the previous read (taken before its own render), so the test
// sees the work of the renders between two reads. Each body count is "view/common/chain" (the three
// native layers of a node). The TextField has a controlled value, which is read on each patch.
internal sealed class Parity39Screen : Component
{
    private int _count;
    private bool _dim;
    private string _readout = "none";
    private NextCounters _last;
    private readonly Dictionary<string, int> _lastBodies = new();

    private static readonly string[] Keys = ["native.p39.counters", "c.leaf", "c.sibling", "c.field", "c.readout"];

    public Parity39Screen() => NextDiagnostics.CountersEnabled = true;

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
        ],
    };

    private void Read()
    {
        var now = NextDiagnostics.Snapshot();
        var delta = now - _last;
        _last = now;
        var bodies = Keys.Select(key => $"{key}={Change(key)}/{Change("common:" + key)}/{Change("chain:" + key)}");
        // A native event renders after its handler, so the handler only changes the field.
        _readout =
            $"renders={delta.Renders} nodes={delta.NodesCreated} sets={delta.PropertySets} bytes={delta.PropertyBytes} " +
            $"modifiers={delta.ModifierSets} structure={delta.StructureSets} reads={delta.NativeReads} " +
            $"bodies {string.Join(" ", bodies)}";
    }

    private int Change(string key)
    {
        var total = NextDiagnostics.BodyEvaluations(key);
        var change = total - _lastBodies.GetValueOrDefault(key);
        _lastBodies[key] = total;
        return change;
    }
}
