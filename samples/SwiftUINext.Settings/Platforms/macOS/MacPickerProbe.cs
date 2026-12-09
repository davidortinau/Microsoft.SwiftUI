using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACPICKER=<folder> shows a segmented Picker and an inline Picker, each with "normal"
// selected (the same views as the plain-SwiftUI picker probe). After SWIFTUINEXT_MACPICKER_HOLD
// seconds (default 3) it captures the window to <folder> and exits. Read the AX tree from outside.
internal sealed class MacPickerProbe : Component
{
    private string _a = "normal", _b = "normal";

    private static PickerOption[] Options =>
    [
        new PickerOption { Value = "slow", Title = "Slow" },
        new PickerOption { Value = "normal", Title = "Normal" },
        new PickerOption { Value = "fast", Title = "Fast" },
    ];

    protected override Element Body() => new VStack("native.macpicker")
    {
        Alignment = HorizontalAlignment.Leading,
        Children =
        [
            new Picker("native.macpicker.segmented") { Title = "Seg", Style = "segmented", Selection = _a, Options = Options, Changed = v => _a = v },
            new Picker("native.macpicker.inline") { Title = "Inline", Style = "inline", Selection = _b, Options = Options, Changed = v => _b = v },
        ],
    }.Padding();

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACPICKER") is not { Length: > 0 } folder)
            return false;
        var hold = double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_MACPICKER_HOLD"),
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 3;
        MacToggleProbe.ActivateAtLaunch();
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(hold)), () =>
        {
            var windows = NSApplication.SharedApplication.DangerousWindows;
            if (windows.Count > 0 && windows[0] is { ContentView: { } content })
                MacToggleProbe.Capture(content.Superview ?? content, Path.Combine(folder, "macpicker-next.png"));
            NSApplication.SharedApplication.Terminate(null);
        });
        NextApplication.Run(() => new MacPickerProbe());
        return true;
    }
}
