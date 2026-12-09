using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACTOGGLE=<folder> shows four toggles with the styles automatic, switch, checkbox and button
// (the same views as the plain-SwiftUI toggle probe). After SWIFTUINEXT_MACTOGGLE_HOLD seconds
// (default 3) it captures the window to <folder> and exits. Read the AX roles from outside while it runs.
internal sealed class MacToggleProbe : Component
{
    private bool _a = true, _b = true, _c = true, _d = true;

    protected override Element Body() => new VStack("native.mactoggle")
    {
        Alignment = HorizontalAlignment.Leading,
        Children =
        [
            new Toggle("native.mactoggle.automatic") { Title = "Automatic", IsOn = _a, Changed = v => _a = v },
            new Toggle("native.mactoggle.switch") { Title = "Switch", IsOn = _b, Changed = v => _b = v }.ToggleStyle(ToggleStyle.Switch),
            new Toggle("native.mactoggle.checkbox") { Title = "Checkbox", IsOn = _c, Changed = v => _c = v }.ToggleStyle(ToggleStyle.Checkbox),
            new Toggle("native.mactoggle.button") { Title = "Button", IsOn = _d, Changed = v => _d = v }.ToggleStyle(ToggleStyle.Button),
        ],
    }.Padding();

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACTOGGLE") is not { Length: > 0 } folder)
            return false;
        var hold = double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_MACTOGGLE_HOLD"),
            System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 3;
        ActivateAtLaunch();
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

    // The plain probe captures a key window (active traffic lights and accent colors). macOS lets an
    // app activate itself only while it launches. A request made only after did-finish-launching was
    // refused (measured), so the probe also sets the policy and activates before the run loop starts.
    internal static void ActivateAtLaunch()
    {
        NSApplication.SharedApplication.ActivationPolicy = NSApplicationActivationPolicy.Regular;
        NSApplication.SharedApplication.ActivateIgnoringOtherApps(true);
        Foundation.NSObject? observer = null;
        observer = NSApplication.Notifications.ObserveDidFinishLaunching((_, _) =>
        {
            observer?.Dispose();
            TryActivate(10);
        });
    }

    // macOS cooperative activation can refuse the first request when the launching process is not
    // frontmost, so the probe asks again until the window is key or the retries end.
    static void TryActivate(int retries)
    {
        var app = NSApplication.SharedApplication;
        app.ActivateIgnoringOtherApps(true);
        NSRunningApplication.CurrentApplication.Activate(NSApplicationActivationOptions.ActivateAllWindows);
        var windows = app.DangerousWindows;
        if (windows.Count > 0)
            windows[0].MakeKeyAndOrderFront(null);
        if ((windows.Count > 0 && windows[0].IsKeyWindow && app.Active) || retries <= 0)
            return;
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromMilliseconds(300)),
            () => TryActivate(retries - 1));
    }

    internal static void Capture(NSView view, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (view.BitmapImageRepForCachingDisplayInRect(view.Bounds) is not { } rep)
            return;
        view.CacheDisplay(view.Bounds, rep);
        if (rep.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new Foundation.NSDictionary()) is not { } png)
            return;
        png.Save(Foundation.NSUrl.FromFilename(path), atomically: true);
        Console.WriteLine($"NEXT_MACPROBE capture={path}");
    }
}
