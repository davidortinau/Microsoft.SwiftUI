#if __IOS__
using System.Text;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

namespace MicrosoftSwiftUI.Settings;

// -SwiftUIScreen g5diag: G5 runtime contract. Unknown kinds and unknown property values must give a
// diagnostic and must not trap. The screen sends:
//   - an unregistered ExtensionView kind (the kind changes on each bump),
//   - unknown string values for Tabs.Style and Picker.Style (they change on each bump),
//   - an out-of-range ListStyle enum value (it changes on each bump),
//   - an out-of-range Alignment enum value that does not change, beside a Padding that changes on each
//     bump. The changed Padding sends the chain again; the unchanged Alignment is reported once only,
//   - an undefined FontWeight in a Font that does not change, beside a Padding that changes on each bump.
//     It is reported once only, with the element key,
//   - a native modifier on a ComponentHost (the argument changes on each bump). Since 2153b22 the
//     modifier is applied to the component, so it gives no diagnostic; the test checks that.
// The screen copies the runtime's Console lines that start with "MSUI_" and shows them, so the UI test
// can read the C# diagnostics. Swift NSLog diagnostics are read from the simulator log by the run script.
internal sealed class G5DiagnosticsScreen : Component
{
    private static readonly List<string> s_lines = [];
    private int _bump;

    public G5DiagnosticsScreen()
    {
        Console.SetOut(new SwiftUILineTee(Console.Out, line =>
        {
            if (line.StartsWith("MSUI_", StringComparison.Ordinal))
                lock (s_lines) s_lines.Add(line);
        }));
    }

    private static string Summary()
    {
        lock (s_lines)
        {
            int Count(string prefix) => s_lines.Count(line => line.StartsWith(prefix, StringComparison.Ordinal));
            return $"modifier={Count("MSUI_MODIFIER_ERROR")} render={Count("MSUI_RENDER_ERROR")} errors={s_lines.Count(line => line.Contains("_ERROR ", StringComparison.Ordinal))}";
        }
    }

    private static string AllLines()
    {
        lock (s_lines) return string.Join(" | ", s_lines);
    }

    protected override Element Body() => new VStack("g5.stack")
    {
        Spacing = 8,
        Children =
        [
            new Text("g5.bumps") { Value = $"bumps={_bump}" },
            new Text("g5.summary") { Value = Summary() },
            new Text("g5.lines") { Value = AllLines() }.Font(Font.Caption2).LineLimit(6),
            new Button("g5.bump") { Title = "Bump", Action = () => _bump++ },
            new ExtensionView("g5.unknownkind") { Kind = _bump % 2 == 0 ? "g5.unknown.a" : "g5.unknown.b" },
            new Picker("g5.picker")
            {
                Title = "Picker",
                Options = [new PickerOption { Value = "a", Title = "A" }, new PickerOption { Value = "b", Title = "B" }],
                Selection = "a",
                Style = _bump % 2 == 0 ? "carousel" : "wheelz",
            },
            new ComponentHost("g5.host", _child).Padding(_bump % 2 == 0 ? 4 : 8),
            new Text("g5.constant") { Value = "Constant alignment" }
                .Frame(width: 200, alignment: (Alignment)77)
                .Padding(_bump % 2 == 0 ? 2 : 6),
            new Text("g5.font") { Value = "Constant font weight" }
                .Font(Font.Body.Weight((FontWeight)88))
                .Padding(_bump % 2 == 0 ? 2 : 6),
            new List("g5.list")
            {
                Children = [new Text("g5.list.row") { Value = "List row" }],
            }
            .ListStyle((ListStyle)(99 + _bump % 2))
            .Frame(height: 90),
            new Tabs("g5.tabs")
            {
                Style = _bump % 2 == 0 ? "carousel" : "pages",
                Children = [new Tab("g5.tab") { Title = "One", Children = [new Text("g5.tab.text") { Value = "Tab one" }] }],
            }
            .Frame(height: 120),
        ],
    };

    private readonly G5Child _child = new();

    private sealed class G5Child : Component
    {
        protected override Element Body() => new Text("g5.child") { Value = "Hosted child" };
    }

    // Writes every character to the original writer and reports each completed line.
    private sealed class SwiftUILineTee(TextWriter inner, Action<string> onLine) : TextWriter
    {
        private readonly StringBuilder _line = new();

        public override Encoding Encoding => inner.Encoding;

        public override void Write(char value)
        {
            inner.Write(value);
            if (value == '\n')
            {
                onLine(_line.ToString().TrimEnd('\r'));
                _line.Clear();
            }
            else
            {
                _line.Append(value);
            }
        }

        public override void Write(string? value)
        {
            if (value is null) return;
            foreach (var c in value) Write(c);
        }

        public override void Flush() => inner.Flush();
    }
}
#endif
