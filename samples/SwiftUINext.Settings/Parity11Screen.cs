using System.Text;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .11 SentenceStudio items (slice 5, Library resources):
// - FileImporter: LearningResourcesCoordinator.cs:285-302,615-637 and ApplicationScene.cs:700-703.
//   Plain text and CSV, one file, bytes up to 1 MiB, the source error codes, and a cancel event.
// - A Form whose drag closes the keyboard: LearningResourceView.cs:228 (interactively).
// The sample files are in the app's Documents folder, which Files shows under On My iPhone.
// Launch with -NextScreen p11. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity11Screen : Component
{
    public const string TextTypes = "public.plain-text;public.comma-separated-values-text";
    private const double SourceLimit = 1_048_576;

    private bool _importerOpen;
    private bool _multiple;
    private string _last;
    private int _imported;
    private int _dismissed;
    private string _file;
    private string _preview;
    private string _keyboardMode;
    private string _name;

    public Parity11Screen()
    {
        _last = "none";
        _file = "none";
        _preview = "";
        _keyboardMode = "interactively";
        _name = "";
        WriteSampleFiles();
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P11 {value}");
    }

    private static void WriteSampleFiles()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        File.WriteAllText(Path.Combine(folder, "p11-words.csv"), "word,meaning\n사과,apple\n바다,sea\n하늘,sky\n");
        File.WriteAllText(Path.Combine(folder, "p11-notes.txt"), "오늘은 날씨가 좋아요.\nThe weather is nice today.\n");
        var large = Path.Combine(folder, "p11-large.csv");
        if (!File.Exists(large) || new FileInfo(large).Length <= SourceLimit)
            File.WriteAllText(large, string.Concat(Enumerable.Repeat("word,meaning,example,notes\n", 50_000)));
    }

    protected override Element Body() => new NavigationStack("native.p11.stack")
    {
        Children =
        [
            new FileImporter("native.p11.importer")
            {
                IsPresented = _importerOpen,
                ContentTypes = TextTypes,
                AllowsMultiple = _multiple,
                MaxBytes = SourceLimit,
                Imported = file => SetState(() =>
                {
                    _imported++;
                    _file = $"{file.Name} {file.Bytes.Length}B {file.MimeType}";
                    _preview = Encoding.UTF8.GetString(file.Bytes).Split('\n')[0];
                    Log("imported:" + file.Name);
                }),
                Cancelled = _ => SetState(() => { _importerOpen = false; Log("cancelled"); }),
                Failed = code => SetState(() => { _importerOpen = false; Log("failed:" + code); }),
                Dismissed = _ => SetState(() => { _importerOpen = false; _dismissed++; }),
                Children = [Page()],
            },
        ],
    };

    private static Element Row(string key, string symbol, string title) => new HStack(key + ".row")
    {
        Children = [new Symbol(key + ".symbol") { Name = symbol }, new Text(key + ".title") { Value = title }],
    };

    private Element Page() => new Form("native.p11.form")
    {
        Title = "Resource",
        TitleDisplayMode = "inline",
        ScrollDismissesKeyboard = _keyboardMode,
        Children =
        [
            new Section("native.p11.import")
            {
                Children =
                [
                    new Text("native.p11.status") { Value = $"last={_last} imported={_imported} dismissed={_dismissed}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new Text("native.p11.file") { Value = _file },
                    new Text("native.p11.preview") { Value = _preview },
                    new Button("native.p11.choose")
                    {
                        Action = () => SetState(() => { _multiple = false; _importerOpen = true; Log("open:one"); }),
                        Children = [Row("native.p11.choose", "doc", "Choose File")],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain),
                    new Button("native.p11.chooseMany")
                    {
                        Action = () => SetState(() => { _multiple = true; _importerOpen = true; Log("open:many"); }),
                        Children = [Row("native.p11.chooseMany", "doc.on.doc", "Choose Files")],
                    }.ButtonStyle(PrimitiveButtonStyle.Plain),
                ],
            },
            new Section("native.p11.keyboard")
            {
                Children =
                [
                    new Picker("native.p11.keyboardMode")
                    {
                        Title = "Scroll",
                        Style = "segmented",
                        Options = [new PickerOption { Value = "interactively", Title = "Interactively" }, new PickerOption { Value = "never", Title = "Never" }],
                        Selection = _keyboardMode,
                        Changed = v => SetState(() => { _keyboardMode = v; Log("keyboard:" + v); }),
                    },
                    new TextField("native.p11.name")
                    {
                        Placeholder = "Resource title",
                        Value = _name,
                        Changed = v => _name = v,
                    },
                ],
            },
            new Section("native.p11.rows")
            {
                Children = [.. Enumerable.Range(1, 30).Select(i => (Element)new Text("native.p11.row." + i) { Value = $"Word {i}" })],
            },
        ],
    };
}
