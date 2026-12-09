using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACLAYOUT=<folder> shows the rows of the plain-SwiftUI layout probe (files/r5r6/plain-layout-probe.swift):
// R5 multi-line Text with .multilineTextAlignment leading/center/trailing in a 240 pt frame, and R6 fixed-size HStacks
// with Spacer() and Spacer(minLength: 0/30). It prints each row size ("NEXT_MACLAYOUT <row>=<w>x<h>").
// After SWIFTUINEXT_MACLAYOUT_HOLD seconds (default 3) it captures the window to <folder> and exits.
internal sealed class MacLayoutProbe : Component
{
    private const string Welcome = "Welcome to Sentence Studio. Pick a skill to start your first practice session.";

    private static Element Row(string name, Element row) =>
        row.OnGeometryChange(size => Console.WriteLine($"NEXT_MACLAYOUT {name}={size.Width}x{size.Height}"));

    private static Element Aligned(string name, TextAlignment alignment) =>
        Row(name, new Text($"maclayout.{name}") { Value = Welcome }
            .MultilineTextAlignment(alignment)
            .Frame(width: 240)
            .Border(Color.Gray));

    private static Element Spaced(string name, double? minLength) =>
        Row(name, new HStack($"maclayout.{name}")
        {
            Children =
            [
                new Text($"maclayout.{name}.a") { Value = "A" },
                new Spacer($"maclayout.{name}.spacer") { MinLength = minLength },
                new Text($"maclayout.{name}.b") { Value = "B" },
            ],
        }.FixedSize().Border(Color.Gray));

    protected override Element Body() => new VStack("maclayout")
    {
        Alignment = HorizontalAlignment.Leading,
        Children =
        [
            Aligned("leading", TextAlignment.Leading),
            Aligned("center", TextAlignment.Center),
            Aligned("trailing", TextAlignment.Trailing),
            Spaced("spacer-default", null),
            Spaced("spacer-0", 0),
            Spaced("spacer-30", 30),
        ],
    }.Padding().Frame(width: 600);

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACLAYOUT") is not { Length: > 0 } folder)
            return false;
        var hold = double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_MACLAYOUT_HOLD"),
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 3;
        MacToggleProbe.ActivateAtLaunch();
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(hold)), () =>
        {
            var windows = NSApplication.SharedApplication.DangerousWindows;
            if (windows.Count > 0 && windows[0] is { ContentView: { } content })
            {
                Console.WriteLine($"NEXT_MACLAYOUT active={NSApplication.SharedApplication.Active} key={windows[0].IsKeyWindow} frame={windows[0].Frame.Size}");
                MacToggleProbe.Capture(content.Superview ?? content, Path.Combine(folder, "maclayout-next.png"));
            }
            NSApplication.SharedApplication.Terminate(null);
        });
        NextApplication.Run(() => new MacLayoutProbe());
        return true;
    }
}
