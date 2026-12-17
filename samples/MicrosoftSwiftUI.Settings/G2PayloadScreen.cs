using CoreFoundation;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// G2 bounded interop work (iOS: -SwiftUIScreen g2payload; macOS: MSUI_G2=1). A settings-like screen
// with a record array (Picker options), modifier chains, and keyed children. The screen runs its own
// steps: mount, one leaf value change, one record change, one modifier change, and one child insert.
// For each step it reads the change in SwiftUICounters and SwiftUIPayloadCounters and asserts the exact
// expected value of each payload counter. The expected values come from the data that the screen
// gives to the runtime, not from a measured run. Each step writes a "MSUI_G2 step=" line and sets
// the g2.check.<step> text to "ok" or "fail"; the last line is "MSUI_G2 result=PASS|FAIL" (g2.result).
//
// Negative control: MSUI_G2_INFLATE=1 or the -G2Inflate launch argument appends text to each
// sent option title but not to the expected value. The record steps must then fail.
internal sealed class G2PayloadScreen : Component
{
    private const string InflateText = " (inflated)";
    private static readonly string[] Steps = ["mount", "leaf", "record", "modifier", "child"];

    private readonly bool _exitWhenDone;
    private readonly bool _inflate = System.Environment.GetEnvironmentVariable("MSUI_G2_INFLATE") == "1"
        // Environment.GetCommandLineArgs does not get the iOS launch arguments; NSProcessInfo does.
        || Foundation.NSProcessInfo.ProcessInfo.Arguments.Contains("-G2Inflate");
    private readonly List<string> _tags = ["swift", "csharp", "maui"];
    private readonly List<string> _failures = [];
    private readonly Dictionary<string, string> _checks = Steps.ToDictionary(step => step, _ => "running");
    private string[] _optionTitles = ["Beginner", "Elementary", "Intermediate", "Upper", "Advanced", "Native"];
    private int _count;
    private bool _dim;
    private string _result = "running";
    private SwiftUICounters _last;
    private SwiftUIPayloadCounters _lastPayload;

    public G2PayloadScreen(bool exitWhenDone)
    {
        _exitWhenDone = exitWhenDone;
        SwiftUIDiagnostics.CountersEnabled = true;
        SwiftUIDiagnostics.Reset();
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
                Options = Options(_inflate),
            }.Padding(EdgeSet.Horizontal, 8),
            new HStack("g2.tags") { Spacing = 6, Children = [.. _tags.Select(tag => new Text("g2.tag." + tag) { Value = tag })] },
            new Toggle("g2.sound") { Title = "Sound", IsOn = true },
            new Text("g2.leaf") { Value = $"count {_count}" }.Opacity(_dim ? 0.5 : 1).ForegroundStyle(Color.Blue),
            new HStack("g2.checks") { Spacing = 4, Children = [.. Steps.Select(step => new Text("g2.check." + step) { Value = _checks[step] })] },
            new Text("g2.result") { Value = _result },
        ],
    };

    private PickerOption[] Options(bool inflate) => _optionTitles
        .Select((title, index) => new PickerOption { Value = ((char)('a' + index)).ToString(), Title = inflate ? title + InflateText : title })
        .ToArray();

    // The UTF-16 bytes of each string field of each option, as the runtime sends them (Value and Title).
    private long OptionBytes() => Options(inflate: false).Sum(option => 2L * (option.Value.Length + option.Title.Length));

    private static long StringBytes(object spec) => 2L * (spec.ToString()?.Length ?? 0);

    private void RunSteps()
    {
        var ptr = (long)IntPtr.Size;
        var fontBytes = StringBytes(Font.Title);
        var blueBytes = StringBytes((ShapeStyle)Color.Blue);

        // Mount. Records: 6 options. Modifier calls: Font + PaddingLength (title), PaddingEdges (picker),
        // Opacity + ForegroundStyle (leaf), EnvironmentReader (component root, one action pointer).
        // Modifier handles: those 6 objects. Children: VStack 7 + tags 3 + checks 5 = 15 handles.
        // Environment: one report from SwiftUI (onChange initial: true).
        var (mount, mountPayload) = Delta();
        Check("mount", mount, mountPayload, new Expected(
            Renders: 1, RecordBytes: OptionBytes(),
            ModifierBytes: fontBytes + 8 + 16 + 8 + blueBytes + ptr, ModifierHandleBytes: 6 * ptr, ModifierSets: 4,
            ChildBytes: 15 * ptr, StructureSets: 3, EnvironmentReports: 1));

        _count++;
        Render("g2.leaf");
        var (leaf, leafPayload) = Delta();
        Check("leaf", leaf, leafPayload, new Expected(Renders: 1));

        _optionTitles = [.. _optionTitles];
        _optionTitles[3] = "Upper intermediate";
        Render("g2.record");
        var (record, recordPayload) = Delta();
        // One Options assignment: the runtime sends all 6 options again.
        Check("record", record, recordPayload, new Expected(Renders: 1, RecordBytes: OptionBytes()));

        _dim = true;
        Render("g2.modifier");
        var (modifier, modifierPayload) = Delta();
        // The leaf chain is sent again as one array: Opacity (8) + ForegroundStyle ("blue"), 2 handles.
        Check("modifier", modifier, modifierPayload, new Expected(
            Renders: 1, ModifierBytes: 8 + blueBytes, ModifierHandleBytes: 2 * ptr, ModifierSets: 1));

        _tags.Add("swiftui");
        Render("g2.child");
        var (child, childPayload) = Delta();
        // One children assignment of the HStack: one handle for each child (4). One new Text node.
        Check("child", child, childPayload, new Expected(
            Renders: 1, ChildBytes: _tags.Count * ptr, StructureSets: 1, NodesCreated: 1));

        _result = _failures.Count == 0 ? "PASS" : "FAIL " + string.Join(";", _failures);
        Console.WriteLine($"MSUI_G2 inflate={_inflate} result={_result}");
        Render("g2.result");
        if (_exitWhenDone)
            DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(1)),
                () => System.Environment.Exit(_failures.Count == 0 ? 0 : 1));
    }

    private (SwiftUICounters, SwiftUIPayloadCounters) Delta()
    {
        var now = SwiftUIDiagnostics.Snapshot();
        var nowPayload = SwiftUIDiagnostics.PayloadSnapshot();
        var delta = (now - _last, nowPayload - _lastPayload);
        _last = now;
        _lastPayload = nowPayload;
        return delta;
    }

    // The G2 payload counters are exact. PropertySets/PropertyBytes are logged only (not a G2 bound).
    // NodesCreated is checked only when given (the mount makes many nodes).
    private sealed record Expected(
        long Renders, long RecordBytes = 0, long ModifierBytes = 0, long ModifierHandleBytes = 0, long ModifierSets = 0,
        long ChildBytes = 0, long StructureSets = 0, long EnvironmentReports = 0, long? NodesCreated = null);

    private void Check(string step, SwiftUICounters d, SwiftUIPayloadCounters p, Expected e)
    {
        var misses = new List<string>();
        void Equal(string name, long actual, long expected)
        {
            if (actual != expected)
                misses.Add($"{name}={actual}!={expected}");
        }

        Equal("renders", d.Renders, e.Renders);
        Equal("recordBytes", p.RecordBytes, e.RecordBytes);
        Equal("modifierBytes", p.ModifierBytes, e.ModifierBytes);
        Equal("modifierHandleBytes", p.ModifierHandleBytes, e.ModifierHandleBytes);
        Equal("modifierSets", d.ModifierSets, e.ModifierSets);
        Equal("childBytes", p.ChildBytes, e.ChildBytes);
        Equal("structureSets", d.StructureSets, e.StructureSets);
        Equal("environmentReports", p.EnvironmentReports, e.EnvironmentReports);
        if (e.EnvironmentReports > 0 && p.EnvironmentReportBytes <= 0)
            misses.Add($"environmentReportBytes={p.EnvironmentReportBytes}<=0");
        if (e.EnvironmentReports == 0)
            Equal("environmentReportBytes", p.EnvironmentReportBytes, 0);
        if (e.NodesCreated is { } nodes)
            Equal("nodesCreated", d.NodesCreated, nodes);

        var ok = misses.Count == 0;
        Console.WriteLine(
            $"MSUI_G2 step={step} ok={ok} renders={d.Renders} nodes={d.NodesCreated} sets={d.PropertySets} " +
            $"propertyBytes={d.PropertyBytes} recordBytes={p.RecordBytes} modifierSets={d.ModifierSets} " +
            $"modifierObjects={d.ModifierObjects} modifierBytes={p.ModifierBytes} modifierHandleBytes={p.ModifierHandleBytes} " +
            $"structureSets={d.StructureSets} childBytes={p.ChildBytes} envReports={p.EnvironmentReports} " +
            $"envBytes={p.EnvironmentReportBytes} reads={d.NativeReads}" + (ok ? "" : " misses=" + string.Join(",", misses)));
        _checks[step] = ok ? "ok" : "fail";
        if (!ok)
            _failures.Add(step);
    }
}
