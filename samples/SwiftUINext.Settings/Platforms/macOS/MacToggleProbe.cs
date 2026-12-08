using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACTOGGLE=<folder> shows three toggles with the styles automatic, switch and checkbox
// (the same views as the plain-SwiftUI toggle probe). After SWIFTUINEXT_MACTOGGLE_HOLD seconds
// (default 3) it captures the window to <folder> and exits. Read the AX roles from outside while it runs.
internal sealed class MacToggleProbe : Component
{
    private bool _a = true, _b = true, _c = true;

    protected override Element Body() => new VStack("native.mactoggle")
    {
        Children =
        [
            new Toggle("native.mactoggle.automatic") { Title = "Automatic", IsOn = _a, Changed = v => _a = v },
            new Toggle("native.mactoggle.switch") { Title = "Switch", IsOn = _b, Changed = v => _b = v }.ToggleStyle(ToggleStyle.Switch),
            new Toggle("native.mactoggle.checkbox") { Title = "Checkbox", IsOn = _c, Changed = v => _c = v }.ToggleStyle(ToggleStyle.Checkbox),
        ],
    }.Padding();

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACTOGGLE") is not { Length: > 0 } folder)
            return false;
        var hold = double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_MACTOGGLE_HOLD"),
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 3;
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(hold)), () =>
        {
            var windows = NSApplication.SharedApplication.DangerousWindows;
            if (windows.Count > 0 && windows[0] is { ContentView: { } content })
                Capture(content.Superview ?? content, Path.Combine(folder, "mactoggle-next.png"));
            NSApplication.SharedApplication.Terminate(null);
        });
        NextApplication.Run(() => new MacToggleProbe());
        return true;
    }

    private static void Capture(NSView view, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (view.BitmapImageRepForCachingDisplayInRect(view.Bounds) is not { } rep)
            return;
        view.CacheDisplay(view.Bounds, rep);
        if (rep.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new Foundation.NSDictionary()) is not { } png)
            return;
        png.Save(Foundation.NSUrl.FromFilename(path), atomically: true);
        Console.WriteLine($"NEXT_MACTOGGLE capture={path}");
    }
}
