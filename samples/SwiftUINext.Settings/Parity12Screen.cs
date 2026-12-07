using System.Text;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .12 SentenceStudio item: Sheet.Dismissed has the SwiftUI onDismiss semantics. It runs after the
// sheet is gone, for a user dismiss ("dismissed") and for a C# close ("programmatic").
// Source order (ApplicationScene.cs:700): the FileImporter wraps the Sheet, a sheet button closes the
// sheet, and the Sheet dismiss handler opens the file chooser.
// Launch with -NextScreen p12. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity12Screen : Component
{
    private bool _sheet;
    private bool _importAfterDismiss;
    private bool _importerOpen;
    private string _last;
    private int _sheetDismissed;
    private string _file;

    public Parity12Screen()
    {
        _last = "none";
        _file = "none";
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        File.WriteAllText(Path.Combine(folder, "p11-words.csv"), "word,meaning\n사과,apple\n바다,sea\n하늘,sky\n");
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P12 {DateTime.Now:HH:mm:ss.fff} {value}");
    }

    protected override Element Body() => new NavigationStack("native.p12.stack")
    {
        Children =
        [
            new FileImporter("native.p12.importer")
            {
                IsPresented = _importerOpen,
                ContentTypes = Parity11Screen.TextTypes,
                MaxBytes = 1_048_576,
                Imported = file => SetState(() => { _file = $"{file.Name} {file.Bytes.Length}B"; Log("imported:" + file.Name); }),
                Cancelled = _ => SetState(() => { _importerOpen = false; Log("importer:cancelled"); }),
                Failed = code => SetState(() => { _importerOpen = false; Log("importer:failed:" + code); }),
                Dismissed = _ => SetState(() => _importerOpen = false),
                Children =
                [
                    new Sheet("native.p12.sheet")
                    {
                        Detents = "medium",
                        Destination = _sheet ? SheetContent() : null,
                        Dismissed = reason => SetState(() =>
                        {
                            _sheet = false;
                            _sheetDismissed++;
                            Log("sheet:" + reason);
                            if (_importAfterDismiss)
                            {
                                _importAfterDismiss = false;
                                _importerOpen = true;
                                Log("importer:open");
                            }
                        }),
                        Children = [Page()],
                    },
                ],
            },
        ],
    };

    private Element Page() => new Form("native.p12.form")
    {
        Title = "Bulk import",
        TitleDisplayMode = "inline",
        Children =
        [
            new Section("native.p12.status.section")
            {
                Children =
                [
                    new Text("native.p12.status") { Value = $"last={_last} sheetDismissed={_sheetDismissed}" }.Font(Font.Caption).ForegroundStyle(ShapeStyle.Secondary),
                    new Text("native.p12.file") { Value = _file },
                    new Button("native.p12.open") { Title = "Import options", Action = () => SetState(() => { _sheet = true; Log("sheet:open"); }) },
                    new Button("native.p12.direct") { Title = "Choose File now", Action = () => SetState(() => { _importerOpen = true; Log("importer:open"); }) },
                ],
            },
        ],
    };

    private Element SheetContent() => new Form("native.p12.sheet.form")
    {
        Title = "Import options",
        Children =
        [
            new Section("native.p12.sheet.section")
            {
                Children =
                [
                    new Text("native.p12.sheet.text") { Value = "Import a CSV or text file" },
                    // The source order: close the sheet here, then open the chooser in Sheet.Dismissed.
                    new Button("native.p12.sheet.choose")
                    {
                        Title = "Choose File",
                        Action = () => SetState(() => { _importAfterDismiss = true; _sheet = false; Log("sheet:close-for-import"); }),
                    }.ButtonStyle(PrimitiveButtonStyle.BorderedProminent),
                    new Button("native.p12.sheet.close") { Title = "Close", Action = () => SetState(() => { _sheet = false; Log("sheet:close"); }) },
                ],
            },
        ],
    };
}
