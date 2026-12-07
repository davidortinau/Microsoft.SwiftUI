using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The .14 SentenceStudio items:
// - Form Button rows take a tap on all of the row, as a native Form button does.
// - Tab.BadgeCount (App/ApplicationScene.Sam.cs:141, _samTab.WithBadge(_app.NoticeUnread)). 0 shows no badge.
// - A blocking overlay around the whole tab shell with an optional Cancel
//   (App/ApplicationScene.cs:336-341, the Sam slot check).
// Launch with -NextScreen p14. Do not rely on field initializers: Hot Reload does not run them.
internal sealed class Parity14Screen : Component
{
    private string _tab;
    private string _last;
    private int _taps;
    private int _unread;
    private bool _checking;
    private bool _cancellable;
    private int _checks;

    public Parity14Screen()
    {
        _tab = "native.p14.tab.sam";
        _last = "none";
        _unread = 3;
        _cancellable = true;
    }

    private void Log(string value)
    {
        _last = value;
        Console.WriteLine($"NEXT_P14 {value}");
    }

    private void StartCheck()
    {
        _checking = true;
        var check = ++_checks;
        Log("check:start");
        // Without Cancel the check ends by itself, as the source slot check does when it cannot be cancelled.
        if (_cancellable)
            return;
        _ = Task.Run(async () =>
        {
            await Task.Delay(3000);
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(() => SetState(() =>
            {
                if (_checking && _checks == check)
                {
                    _checking = false;
                    Log("check:done");
                }
            }));
        });
    }

    protected override Element Body() => new BlockingOverlay("native.p14.overlay")
    {
        IsPresented = _checking,
        Status = "Checking for a free slot…",
        CancelTitle = _cancellable ? "Cancel" : "",
        CancelIdentifier = "native.p14.overlay.cancelButton",
        Cancelled = reason => SetState(() => { _checking = false; Log("check:" + reason); }),
        Children =
        [
            new Tabs("native.p14.tabs")
            {
                Selection = _tab,
                Changed = v => SetState(() => { _tab = v; Log("tab:" + v); }),
                Children =
                [
                    new Tab("native.p14.tab.sam") { Title = "Sam", Symbol = "person.wave.2", BadgeCount = _unread, Children = [Sam()] },
                    new Tab("native.p14.tab.other") { Title = "Other", Symbol = "square.grid.2x2", Children = [Other()] },
                ],
            },
        ],
    };

    private static Element Row(string key, string symbol, string title) => new HStack(key + ".row")
    {
        Children = [new Symbol(key + ".symbol") { Name = symbol }, new Text(key + ".title") { Value = title }],
    };

    private Element Sam() => new NavigationStack("native.p14.stack")
    {
        Children =
        [
            new Form("native.p14.form")
            {
                Title = "Sam",
                TitleDisplayMode = "inline",
                Children =
                [
                    new Section("native.p14.hit")
                    {
                        Children =
                        [
                            new Caption("native.p14.status") { Value = $"last={_last} taps={_taps} unread={_unread} checking={(_checking ? 1 : 0)}" },
                            new Button("native.p14.reset")
                            {
                                Style = "plain",
                                Action = () => SetState(() => Log("none")),
                                Children = [new Text("native.p14.reset.title") { Value = "Reset" }],
                            },
                            // "automatic" is the SwiftUI default style: a Form row takes the tap on all of its width.
                            new Button("native.p14.textButton")
                            {
                                Style = "automatic",
                                Action = () => SetState(() => { _taps++; Log("text"); }),
                                Children = [new Text("native.p14.textButton.title") { Value = "Text button" }],
                            },
                            new Button("native.p14.iconButton")
                            {
                                Style = "automatic",
                                Action = () => SetState(() => { _taps++; Log("icon"); }),
                                Children = [Row("native.p14.iconButton", "doc", "Icon button")],
                            },
                            // The "plain" style takes the tap only on its label, as SwiftUI .plain does.
                            new Button("native.p14.plainButton")
                            {
                                Style = "plain",
                                Action = () => SetState(() => { _taps++; Log("plain"); }),
                                Children = [new Text("native.p14.plainButton.title") { Value = "Plain button" }],
                            },
                        ],
                    },
                    new Section("native.p14.badge")
                    {
                        Children =
                        [
                            new Button("native.p14.unreadAdd")
                            {
                                Style = "plain",
                                Action = () => SetState(() => { _unread++; Log("unread:" + _unread); }),
                                Children = [new Text("native.p14.unreadAdd.title") { Value = "Add notice" }],
                            },
                            new Button("native.p14.unreadClear")
                            {
                                Style = "plain",
                                Action = () => SetState(() => { _unread = 0; Log("unread:0"); }),
                                Children = [new Text("native.p14.unreadClear.title") { Value = "Read all notices" }],
                            },
                        ],
                    },
                    new Section("native.p14.overlaySection")
                    {
                        Children =
                        [
                            new Toggle("native.p14.cancellable")
                            {
                                Title = "Check can be cancelled",
                                IsOn = _cancellable,
                                Changed = v => SetState(() => { _cancellable = v; Log("cancellable:" + v); }),
                            },
                            new Button("native.p14.check")
                            {
                                Style = "plain",
                                Action = () => SetState(StartCheck),
                                Children = [new Text("native.p14.check.title") { Value = "Check slot" }],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private static Element Other() => new NavigationStack("native.p14.otherStack")
    {
        Children = [new Form("native.p14.otherForm") { Title = "Other", Children = [new Text("native.p14.other.text") { Value = "Other tab" }] }],
    };
}
