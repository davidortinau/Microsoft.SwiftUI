using AppKit;
using CoreFoundation;
using Foundation;

namespace SwiftUINext.Settings;

// Opt-in macOS check for runs where UI automation is not authorized.
// SWIFTUINEXT_SELFCHECK=<folder> opens the form, edits through the same handlers the controls call,
// saves, writes in-process window captures to <folder>, and exits.
internal sealed partial class SettingsScreen
{
    internal void StartSelfCheck()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_SELFCHECK") is not { Length: > 0 } folder)
            return;
        Directory.CreateDirectory(folder);
        Console.WriteLine($"QUIZ_SELFCHECK start summary={Summary(_store.Read())}");
        After(2, () =>
        {
            Capture(folder, "mac-01-root");
            Open();
        });
        After(7, () =>
        {
            Console.WriteLine($"QUIZ_SELFCHECK voices={_voices.Length} loading={_voiceLoading}");
            Capture(folder, "mac-02-form");
            Edit(draft => draft with { ShowMnemonics = !draft.ShowMnemonics });
            Save();
        });
        After(9, () =>
        {
            Capture(folder, "mac-03-saved");
            Console.WriteLine($"QUIZ_SELFCHECK feedback={_feedback} stored={Summary(_store.Read())}");
            NSApplication.SharedApplication.Terminate(null);
        });
    }

    private static void After(double seconds, Action action) =>
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(seconds)), action);

    private static void Capture(string folder, string name)
    {
        NSView? view = null;
        var windows = NSApplication.SharedApplication.DangerousWindows;
        for (nint i = 0; i < (nint)windows.Count && view is null; i++)
            if (windows[i].IsVisible || windows[i].ContentView is not null)
                view = windows[i].ContentView?.Superview ?? windows[i].ContentView;
        if (view is null)
        {
            Console.WriteLine($"QUIZ_SELFCHECK capture={name} no-window");
            return;
        }
        var rep = view.BitmapImageRepForCachingDisplayInRect(view.Bounds);
        if (rep is null)
            return;
        view.CacheDisplay(view.Bounds, rep);
        var png = rep.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new NSDictionary());
        var path = Path.Combine(folder, name + ".png");
        png.Save(path, atomically: true);
        Console.WriteLine($"QUIZ_SELFCHECK capture={path} size={rep.PixelsWide}x{rep.PixelsHigh}");
    }
}
