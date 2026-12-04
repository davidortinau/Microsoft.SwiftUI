using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// The SentenceStudio slice 2 and 3 runtime features: determinate progress, a C#-driven countdown ring,
// button styles with disabled colors, an image from bytes, a sheet with detents, a full-screen cover,
// and toolbar items. Launch with -NextScreen slice2.
// State is in C# fields. Do not rely on field initializers: Hot Reload does not run them on a live instance.
internal sealed class Slice2Screen : Component
{
    private const int CountdownSeconds = 5;

    private readonly byte[] _photo;
    private int _step;
    private bool _enabled;
    private int _remaining;
    private bool _running;
    private int _countdownToken;
    private string _lastAction = "none";
    private bool _sheet;
    private bool _cover;
    private bool _keepSheet;
    private string _lastDismiss = "none";

    public Slice2Screen()
    {
        using var stream = typeof(Slice2Screen).Assembly.GetManifestResourceStream("sample-photo.jpg")
            ?? throw new InvalidOperationException("sample-photo.jpg is not embedded.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        // Keep one array: ByteImage compares bytes by reference, so the image is sent to native code once.
        _photo = copy.ToArray();
        _enabled = true;
        _remaining = CountdownSeconds;
        Console.WriteLine($"NEXT_SLICE2 start photoBytes={_photo.Length}");
    }

    protected override Element Body() => new Theme("native.slice2.theme")
    {
        TintLight = "#3B5BDB",
        TintDark = "#91A7FF",
        ColorScheme = "system",
        Children =
        [
            new NavigationStack("native.slice2.stack")
            {
                Children =
                [
                    new Toolbar("native.slice2.toolbar")
                    {
                        Children =
                        [
                            Presenters(),
                            // A principal item keeps the last action and dismissal visible while the form scrolls.
                            new ToolbarItem("native.slice2.toolbar.status")
                            {
                                Placement = "principal",
                                Children =
                                [
                                    new Caption("native.slice2.status") { Value = $"last={_lastAction} dismissed={_lastDismiss}" },
                                ],
                            },
                            new ToolbarItem("native.slice2.toolbar.sheet")
                            {
                                Placement = "primaryAction",
                                Children =
                                [
                                    new ActionButton("native.slice2.sheet.open")
                                    {
                                        Title = "Options",
                                        Symbol = "slider.horizontal.3",
                                        Action = () => _sheet = true,
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    // The cover wraps the sheet, and the sheet wraps the form, so both can be shown from one screen.
    private Element Presenters() => new Cover("native.slice2.cover")
    {
        Destination = _cover ? CoverContent() : null,
        Dismissed = reason => { _cover = false; _lastDismiss = "cover:" + reason; Console.WriteLine($"NEXT_SLICE2 cover dismissed={reason}"); },
        Children =
        [
            new Sheet("native.slice2.sheet")
            {
                Detents = "medium,large",
                DragIndicator = "visible",
                Destination = _sheet ? SheetContent() : null,
                Dismissed = reason => { _sheet = _keepSheet; _lastDismiss = (_keepSheet ? "sheet:rejected:" : "sheet:") + reason; Console.WriteLine($"NEXT_SLICE2 sheet dismissed={reason}"); },
                Children = [Content()],
            },
        ],
    };

    private Element Content() => new Form("native.slice2.form")
    {
        Title = "Slice 2 controls",
        Children =
        [
            new Section("native.slice2.progress.section")
            {
                Title = "Progress",
                Children =
                [
                    new Progress("native.slice2.progress") { Title = $"Question {_step} of 4", Value = _step, Total = 4 },
                    new ActionButton("native.slice2.progress.next")
                    {
                        Title = "Next question",
                        Style = "bordered",
                        IsEnabled = _step < 4,
                        Action = () => _step++,
                    },
                    new ActionButton("native.slice2.progress.reset") { Title = "Reset", Style = "borderless", Action = () => _step = 0 },
                ],
            },
            new Section("native.slice2.timer.section")
            {
                Title = "Countdown",
                Children =
                [
                    new HStack("native.slice2.timer.row")
                    {
                        Children =
                        [
                            new Gauge("native.slice2.timer")
                            {
                                Title = "Time left",
                                Value = _remaining,
                                Maximum = CountdownSeconds,
                                ValueLabel = $"{_remaining}s",
                                TintLight = _remaining <= 2 ? "#C92A2A" : "",
                                TintDark = _remaining <= 2 ? "#FF8787" : "",
                            },
                            new Spacer("native.slice2.timer.spacer"),
                            new ActionButton("native.slice2.timer.start")
                            {
                                Title = _running ? "Running" : "Start",
                                Style = "borderedProminent",
                                IsEnabled = !_running,
                                Action = StartCountdown,
                            },
                        ],
                    },
                    new Caption("native.slice2.timer.state") { Value = _running ? "running" : _remaining == 0 ? "expired" : "idle" },
                ],
            },
            new Section("native.slice2.buttons.section")
            {
                Title = "Buttons",
                Children =
                [
                    new Toggle("native.slice2.enabled") { Title = "Buttons enabled", IsOn = _enabled, Changed = value => _enabled = value },
                    StyleButton("automatic", ""),
                    StyleButton("bordered", ""),
                    StyleButton("borderedProminent", ""),
                    StyleButton("borderless", ""),
                    StyleButton("plain", ""),
                    StyleButton("bordered", "destructive"),
                    new ActionButton("native.slice2.button.wide")
                    {
                        Title = "Check answer",
                        Style = "borderedProminent",
                        ControlSize = "large",
                        FullWidth = true,
                        TintLight = "#2B8A3E",
                        TintDark = "#69DB7C",
                        IsEnabled = _enabled,
                        Action = () => _lastAction = "wide",
                    },
                ],
            },
            new Section("native.slice2.image.section")
            {
                Title = "Image from bytes",
                Children =
                [
                    new ByteImage("native.slice2.image")
                    {
                        Data = _photo,
                        ContentMode = "fill",
                        Height = 140,
                        CornerRadius = 12,
                        Label = "Sample photo",
                    },
                    new ActionButton("native.slice2.image.open") { Title = "View photo", Symbol = "arrow.up.left.and.arrow.down.right", Action = () => _cover = true },
                    new ByteImage("native.slice2.image.empty") { Height = 44, Label = "No photo" },
                ],
            },
        ],
    };

    private Element StyleButton(string style, string role)
    {
        var name = role.Length > 0 ? $"{style}.{role}" : style;
        return new ActionButton($"native.slice2.button.{name}")
        {
            Title = role.Length > 0 ? "Delete" : style,
            Symbol = role.Length > 0 ? "trash" : "",
            Style = style,
            Role = role,
            IsEnabled = _enabled,
            Action = () => _lastAction = name,
        };
    }

    private Element SheetContent() => new NavigationStack("native.slice2.sheet.stack")
    {
        Children =
        [
            new Form("native.slice2.sheet.form")
            {
                Title = "Options",
                Children =
                [
                    new Text("native.slice2.sheet.text") { Value = "Sheet content" },
                    // When on, C# rejects a swipe-dismiss by keeping the sheet state, and the sheet comes back.
                    new Toggle("native.slice2.sheet.keep") { Title = "Keep open", IsOn = _keepSheet, Changed = value => _keepSheet = value },
                    new ActionButton("native.slice2.sheet.done") { Title = "Done", Style = "borderedProminent", Action = () => { _sheet = false; _keepSheet = false; _lastDismiss = "sheet:done"; } },
                ],
            },
        ],
    };

    private Element CoverContent() => new VStack("native.slice2.cover.root")
    {
        Children =
        [
            new HStack("native.slice2.cover.bar")
            {
                Children =
                [
                    new Spacer("native.slice2.cover.spacer"),
                    new ActionButton("native.slice2.cover.close") { Title = "Close", Symbol = "xmark", Style = "bordered", Action = () => { _cover = false; _lastDismiss = "cover:close"; } },
                ],
            },
            new ByteImage("native.slice2.cover.image") { Data = _photo, Zoomable = true, Label = "Sample photo, zoomable" },
        ],
    };

    private void StartCountdown()
    {
        if (_running)
            return;
        _running = true;
        _remaining = CountdownSeconds;
        var token = ++_countdownToken;
        Tick(token);
    }

    private void Tick(int token)
    {
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(1)), () =>
        {
            if (token != _countdownToken || !_running)
                return;
            SetState(() =>
            {
                _remaining = Math.Max(0, _remaining - 1);
                _running = _remaining > 0;
            });
            Console.WriteLine($"NEXT_SLICE2 countdown remaining={_remaining}");
            if (_running)
                Tick(token);
        });
    }
}
