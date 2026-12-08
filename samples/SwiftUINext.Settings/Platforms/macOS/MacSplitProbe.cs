using AppKit;
using CoreFoundation;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// SWIFTUINEXT_MACSPLIT=<root>[:<folder>] shows a SplitView with the sidebar widths 280/320/400 and
// <root> (list, scroll or stackscroll) as the sidebar root. After 3 s it prints the NSSplitView
// column widths, captures the window to <folder> (when given) and exits. Plain SwiftUI on macOS
// ignores .navigationSplitViewColumnWidth for a ScrollView-based sidebar root (62661a98 probe).
internal sealed class MacSplitProbe : Component
{
    private readonly string _root;

    public MacSplitProbe(string root) => _root = root;

    protected override Element Body() => new SplitView("native.macsplit")
    {
        ColumnVisibility = "all",
        SidebarMinWidth = 280,
        SidebarIdealWidth = 320,
        SidebarMaxWidth = 400,
        Children = [Sidebar(), new Text("native.macsplit.detail") { Value = "Detail" }],
    };

    private Element Sidebar()
    {
        Element[] rows = [.. Enumerable.Range(0, 5).Select(i => (Element)new Text($"native.macsplit.row{i}") { Value = $"Row {i}" })];
        return _root switch
        {
            "scroll" => new Scroll("native.macsplit.scroll") { Children = [new VStack("native.macsplit.rows") { Children = rows }] },
            "stackscroll" => new NavigationStack("native.macsplit.stack")
            {
                Children = [new Scroll("native.macsplit.scroll") { Children = [new VStack("native.macsplit.rows") { Children = rows }] }.NavigationTitle("Sidebar")],
            },
            _ => new List("native.macsplit.list") { Children = rows },
        };
    }

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_MACSPLIT") is not { Length: > 0 } value)
            return false;
        var parts = value.Split(':', 2);
        var probe = new MacSplitProbe(parts[0]);
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(3)), () =>
        {
            var windows = NSApplication.SharedApplication.DangerousWindows;
            for (nint i = 0; i < (nint)windows.Count; i++)
            {
                if (windows[i] is not { } window || window.ContentView is not { } content || Find(content) is not { } split)
                    continue;
                var widths = split.ArrangedSubviews.Select(v => v.Frame.Width.ToString("0"));
                Console.WriteLine($"NEXT_MACSPLIT root={parts[0]} window={window.Frame.Width:0} columns=[{string.Join(",", widths)}]");
                if (parts.Length > 1)
                    Capture(content.Superview ?? content, Path.Combine(parts[1], $"macsplit-{parts[0]}.png"));
            }
            NSApplication.SharedApplication.Terminate(null);
        });
        NextApplication.Run(probe.Root);
        GC.KeepAlive(probe);
        return true;
    }

    private static NSSplitView? Find(NSView view)
    {
        if (view is NSSplitView split)
            return split;
        foreach (var child in view.Subviews)
            if (Find(child) is { } found)
                return found;
        return null;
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
        Console.WriteLine($"NEXT_MACSPLIT capture={path}");
    }
}
