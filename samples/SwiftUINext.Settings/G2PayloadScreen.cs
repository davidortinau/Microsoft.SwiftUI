using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// G2 bounded interop work (iOS: -NextScreen g2payload; macOS: SWIFTUINEXT_G2=1). A settings-like screen
// with a record array (Picker options), modifier chains, and keyed children. The screen runs its own
// steps: mount, one leaf value change, one record change, one modifier change, and one child insert.
// For each step it reads the counter change and asserts a bound for the record, modifier, and child
// payload bytes (NextCounters.RecordBytes, ModifierBytes, ChildBytes). Each step writes a NEXT_G2 line;
// the last line is "NEXT_G2 result=PASS|FAIL", which is also the g2.result text.
internal sealed class G2PayloadScreen : Component
{
    // The bounds are set before the run. Mount: 6 options (a 1-unit value and a title of at most 18
    // UTF-16 units), 4 modifier chains, and 9 child handles. Each step changes one thing only.
    private const long MountRecordMax = 512, MountModifierMax = 512, MountChildMax = 256;
    private const long RecordStepMax = 256, ModifierStepMax = 128;

    private readonly bool _exitWhenDone;
    private readonly List<string> _tags = ["swift", "csharp", "maui"];
    private readonly List<string> _failures = [];
    private string[] _optionTitles = ["Beginner", "Elementary", "Intermediate", "Upper", "Advanced", "Native"];
    private int _count;
    private bool _dim;
    private string _result = "running";
    private NextCounters _last;

    public G2PayloadScreen(bool exitWhenDone)
    {
        _exitWhenDone = exitWhenDone;
        NextDiagnostics.CountersEnabled = true;
        NextDiagnostics.Reset();
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(2)), RunSteps);
    }

    protected override Element Body() => new VStack("g2.root")
    {
        Alignment = HorizontalAlignment.Leading,
        Spacing = 12,
        Children =
        [
            new Text("g2.title") { Value = "Quiz settings" }.Font(Font.Title).Padding(8),
            new Picker("g2.level")
            {
                Title = "Level",
                Selection = "b",
                Options = _optionTitles.Select((title, index) => new PickerOption { Value = ((char)('a' + index)).ToString(), Title = title }).ToArray(),
            }.Padding(EdgeSet.Horizontal, 8),
            new HStack("g2.tags") { Spacing = 6, Children = [.. _tags.Select(tag => new Text("g2.tag." + tag) { Value = tag })] },
            new Toggle("g2.sound") { Title = "Sound", IsOn = true },
            new Text("g2.leaf") { Value = $"count {_count}" }.Opacity(_dim ? 0.5 : 1).ForegroundStyle(Color.Blue),
            new Text("g2.result") { Value = _result },
        ],
    };

    private void RunSteps()
    {
        var mount = Delta();
        Check("mount", mount, recordMin: 1, recordMax: MountRecordMax, modifierMin: 1, modifierMax: MountModifierMax,
            childMin: 1, childMax: MountChildMax, renders: null);

        _count++;
        Render("g2.leaf");
        Check("leaf", Delta(), 0, 0, 0, 0, 0, 0, renders: 1);

        _optionTitles = [.. _optionTitles];
        _optionTitles[3] = "Upper intermediate";
        Render("g2.record");
        Check("record", Delta(), 1, RecordStepMax, 0, 0, 0, 0, renders: 1);

        _dim = true;
        Render("g2.modifier");
        Check("modifier", Delta(), 0, 0, 1, ModifierStepMax, 0, 0, renders: 1);

        _tags.Add("swiftui");
        Render("g2.child");
        // One children assignment of the HStack: one handle for each child (4).
        var childBytes = _tags.Count * (long)IntPtr.Size;
        Check("child", Delta(), 0, 0, 0, 0, childBytes, childBytes, renders: 1);

        _result = _failures.Count == 0 ? "PASS" : "FAIL " + string.Join(";", _failures);
        Console.WriteLine($"NEXT_G2 result={_result}");
        Render("g2.result");
        if (_exitWhenDone)
            DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(1)),
                () => Environment.Exit(_failures.Count == 0 ? 0 : 1));
    }

    private NextCounters Delta()
    {
        var now = NextDiagnostics.Snapshot();
        var delta = now - _last;
        _last = now;
        return delta;
    }

    private void Check(string step, NextCounters d, long recordMin, long recordMax, long modifierMin, long modifierMax,
        long childMin, long childMax, int? renders)
    {
        var ok = d.RecordBytes >= recordMin && d.RecordBytes <= recordMax
            && d.ModifierBytes >= modifierMin && d.ModifierBytes <= modifierMax
            && d.ChildBytes >= childMin && d.ChildBytes <= childMax
            && (renders is null || d.Renders == renders);
        Console.WriteLine(
            $"NEXT_G2 step={step} ok={ok} renders={d.Renders} nodes={d.NodesCreated} sets={d.PropertySets} " +
            $"propertyBytes={d.PropertyBytes} recordBytes={d.RecordBytes} [{recordMin},{recordMax}] " +
            $"modifierSets={d.ModifierSets} modifierObjects={d.ModifierObjects} modifierBytes={d.ModifierBytes} [{modifierMin},{modifierMax}] " +
            $"structureSets={d.StructureSets} childBytes={d.ChildBytes} [{childMin},{childMax}] reads={d.NativeReads}");
        if (!ok)
            _failures.Add(step);
    }
}
