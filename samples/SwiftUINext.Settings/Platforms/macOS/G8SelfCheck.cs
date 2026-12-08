using AppKit;
using CoreFoundation;
using CoreGraphics;
using Foundation;
using System.Runtime.InteropServices;
using ObjCRuntime;

namespace SwiftUINext.Settings;

// G8a/G8b macOS check for runs where UI automation is not authorized (see SelfCheck.cs).
// SWIFTUINEXT_G8=<folder> SWIFTUINEXT_G8_SCREEN=p41|p42. Buttons are pressed through the in-process
// SwiftUI accessibility tree (accessibilityPerformPress), so the press takes the same native event path
// as a click. Each assertion writes a NEXT_G8 line; the last line is NEXT_G8 result=PASS|FAIL.
internal static class G8SelfCheck
{
    private const string AX = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";
    [DllImport(AX)] private static extern IntPtr AXUIElementCreateApplication(int pid);
    [DllImport(AX)] private static extern int AXUIElementCopyAttributeValue(IntPtr element, IntPtr attribute, out IntPtr value);

    private static int s_failures;
    private static string s_folder = "";

    internal static bool TryRun()
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G8") is not { Length: > 0 } folder)
            return false;
        s_folder = folder;
        Directory.CreateDirectory(folder);
        var screen = Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_SCREEN");
        Console.WriteLine($"NEXT_G8 start screen={screen} os={NSProcessInfo.ProcessInfo.OperatingSystemVersionString}");
        // The same method as the G7 macOS probe (6760114): one AX API request to this process makes
        // SwiftUI build its accessibility tree. It must run off the main thread, which answers it.
        // SWIFTUINEXT_G8_EXTERNAL=1 only shows the screen: no in-process steps and no AX enable,
        // so an external driver (the Ailoha Swift agent) does every UI action.
        var external = Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_EXTERNAL") == "1";
        if (!external && Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_NOAX") != "1")
            Task.Run(async () =>
            {
                await Task.Delay(1500);
                using var attribute = new NSString("AXWindows");
                var error = AXUIElementCopyAttributeValue(AXUIElementCreateApplication(Environment.ProcessId), attribute.Handle, out _);
                Console.WriteLine($"NEXT_G8 ax-enable err={error}");
            });
        if (screen == "p41")
        {
            // NextApplication.Run(factory) makes and mounts the screen in a drained autorelease pool.
            // SWIFTUINEXT_G8_NOPOOL=1 is the negative control: the screen is made in Main's outer pool,
            // which never drains (G8a retainer diagnosis), so the NSView release check must fail.
            if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_NOPOOL") == "1")
            {
                var p41 = new MacParity41Screen();
                Steps41(p41);
                Microsoft.SwiftUI.Next.NextApplication.Run(p41.Root);
                GC.KeepAlive(p41);
            }
            else
            {
                Microsoft.SwiftUI.Next.NextApplication.Run(() =>
                {
                    var p41 = new MacParity41Screen();
                    Steps41(p41);
                    return p41;
                });
            }
        }
        else
        {
            Microsoft.SwiftUI.Next.NextApplication.Run(() =>
            {
                var p42 = new MacParity42Screen();
                if (external)
                    Console.WriteLine($"NEXT_G8 external p42 registration={p42.Registration}");
                else
                    Steps42(p42);
                return p42;
            });
        }
        return true;
    }

    private static void Steps41(MacParity41Screen s)
    {
        After(3, () =>
        {
            Capture("g8a-01-start");
            var width = ContentWidth();
            var f = Size(s.FixedForMeasure);
            var fr = Size(s.Framed);
            var n = Size(s.None);
            var h = Size(s.Hug);
            Console.WriteLine($"NEXT_G8 p41 start contentWidth={width} fixed={f} framed={fr} none={n} hug={h}");
            Check("fixed.width==contentWidth", Near(f.Width, width));
            Check("none.width==contentWidth", Near(n.Width, width));
            Check("fixed.height>100", f.Height > 100);
            Check("fixed.height==none.height", Near(f.Height, n.Height));
            Check("framed==200x60", Near(fr.Width, 200) && Near(fr.Height, 60));
            Check("hug==120x40", Near(h.Width, 120) && Near(h.Height, 40));
            Press(s, "n.grow", s.Grow);
        });
        After(5, () =>
        {
            var h = Size(s.Hug);
            Console.WriteLine($"NEXT_G8 p41 grow hug={h} fixed={Size(s.FixedForMeasure)}");
            Check("grow hug==160x50", Near(h.Width, 160) && Near(h.Height, 50));
            Press(s, "n.swap", s.Swap);
        });
        After(7, () =>
        {
            var replacement = s.FixedForMeasure;
            var inWindow = replacement?.Window is not null;
            var f = Size(replacement);
            Console.WriteLine($"NEXT_G8 p41 swap replacementInWindow={inWindow} fixed={f} contentWidth={ContentWidth()}");
            Check("swap replacement shown", inWindow);
            Check("swap replacement.width==contentWidth", Near(f.Width, ContentWidth()));
            replacement = null;
            Press(s, "n.check", s.Check);
        });
        After(8, () =>
        {
            Capture("g8a-02-swap");
            Console.WriteLine($"NEXT_G8 p41 afterSwap status={s.Status} first={s.DescribeFirst()}");
            Check("afterSwap status==first=false second=true", s.Status == "first=false second=true");
            Press(s, "n.remove", s.Remove);
        });
        After(10, () => Press(s, "n.check", s.Check));
        After(12, () => Press(s, "n.check", s.Check));
        After(13, () =>
        {
            Capture("g8a-03-removed");
            var present = FindView("n.fixed");
            Console.WriteLine($"NEXT_G8 p41 afterRemove status={s.Status} fixedInTree={present} first={s.DescribeFirst()}");
            Check("afterRemove n.fixed not in tree", !present);
            Check("afterRemove status==first=false second=false", s.Status == "first=false second=false");
            Finish();
        });
    }

    private static void Steps42(MacParity42Screen s)
    {
        const string expected = "abi=1 rating=Registered future=AbiMismatch missing=ProviderNotFound again=Registered colliding=KindRejected known=True futureKnown=False extraKnown=False";
        After(3, () =>
        {
            Capture("g8b-01-start");
            Console.WriteLine($"NEXT_G8 p42 registration={s.Registration}");
            Check("registration", s.Registration == expected);
            Console.WriteLine($"NEXT_G8 p42 start stars={Stars()} caption={Text("x.caption")} unknown={Text("x.unknown")}");
            Check("stars==2 filled", Stars() == "filled,filled,empty,empty,empty");
            Check("caption==Caption 2", Text("x.caption") == "Caption 2");
            Check("unknown label", Text("x.unknown") == "Unregistered extension kind: sample.unknown");
            Check("star4 pressed through accessibility", PressAx("x.rating.star4"));
        });
        After(5, () =>
        {
            Capture("g8b-02-rated");
            Console.WriteLine($"NEXT_G8 p42 rate {s.MessageText} stars={Stars()} caption={Text("x.caption")}");
            Check("message==rate:4 value=4", s.MessageText == "message=rate:4 value=4");
            Check("stars==4 filled", Stars() == "filled,filled,filled,filled,empty");
            Check("caption==Caption 4", Text("x.caption") == "Caption 4");
            Check("reset pressed through accessibility", PressAx("x.reset"));
        });
        After(7, () =>
        {
            Capture("g8b-03-reset");
            Console.WriteLine($"NEXT_G8 p42 reset stars={Stars()} caption={Text("x.caption")}");
            Check("caption==Caption 0", Text("x.caption") == "Caption 0");
            Check("stars==0 filled", Stars() == "empty,empty,empty,empty,empty");
            Finish();
        });
    }

    private static void Check(string name, bool ok)
    {
        if (!ok)
            s_failures++;
        Console.WriteLine($"NEXT_G8 {(ok ? "PASS" : "FAIL")} {name}");
    }

    private static void Finish()
    {
        Console.WriteLine($"NEXT_G8 result={(s_failures == 0 ? "PASS" : "FAIL")} failures={s_failures}");
        // SWIFTUINEXT_G8_HOLD=1 keeps the app alive for leaks/lldb inspection (G8a retainer diagnosis).
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_HOLD") == "1") { Console.WriteLine("NEXT_G8 hold"); return; }
        NSApplication.SharedApplication.Terminate(null);
    }

    private static bool Near(nfloat a, nfloat b) => Math.Abs((double)(a - b)) <= 1;

    private static CGSize Size(NSView? view) => view is null || view.Window is null ? CGSize.Empty : view.Frame.Size;

    private static NSWindow? Window()
    {
        var windows = NSApplication.SharedApplication.DangerousWindows;
        for (nint i = 0; i < (nint)windows.Count; i++)
            if (windows[i] is { ContentView: not null } window)
                return window;
        return null;
    }

    private static nfloat ContentWidth() => Window()?.ContentView?.Bounds.Width ?? 0;

    // A button press: through accessibility first. The direct call plus Render is only a logged fallback.
    private static void Press(Microsoft.SwiftUI.Next.Elements.Component screen, string id, Action fallback)
    {
        if (PressAx(id))
            return;
        Console.WriteLine($"NEXT_G8 press={id} path=fallback-direct-call");
        fallback();
        screen.Render("state");
    }

    private static bool PressAx(string id)
    {
        if (Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_NOAX") == "1")
        {
            Console.WriteLine($"NEXT_G8 press={id} path=noax");
            return false;
        }
        var element = FindAx(id);
        Console.WriteLine($"NEXT_G8 press={id} path={(element is null ? "not-found" : "accessibility")}");
        if (element is null)
            return false;
        element.PerformSelector(new Selector("accessibilityPerformPress"), null, 0);
        return true;
    }

    private static string Stars() =>
        string.Join(",", Enumerable.Range(1, 5).Select(i => FindAx($"x.rating.star{i}") is { } e ? Str(e, "accessibilityValue") ?? "?" : "missing"));

    private static string? Text(string id) =>
        FindAx(id) is { } e ? Str(e, "accessibilityValue") is { Length: > 0 } v ? v : Str(e, "accessibilityLabel") : null;

    private static string? Str(NSObject o, string key)
    {
        try { return o.ValueForKey(new NSString(key))?.ToString(); }
        catch (Exception) { return null; }
    }

    private static NSObject? FindAx(string id)
    {
        NSObject? root = Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_AXROOT") == "window" ? Window() : Window()?.ContentView;
        if (root is null)
            return null;
        var dump = Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_AXDUMP") == "1";
        var stack = new Stack<(NSObject, int)>();
        stack.Push((root, 0));
        while (stack.Count > 0)
        {
            var (node, depth) = stack.Pop();
            if (dump)
                Console.WriteLine($"NEXT_G8 ax {new string(' ', depth)}{node.Class.Name} role={Str(node, "accessibilityRole")} id={Str(node, "accessibilityIdentifier")} label={Str(node, "accessibilityLabel")}");
            if (Str(node, "accessibilityIdentifier") == id)
                return node;
            if (depth > 60)
                continue;
            NSObject? children;
            try { children = node.ValueForKey(new NSString("accessibilityChildren")); }
            catch (Exception) { continue; }
            if (children is NSArray array)
                for (nuint i = 0; i < array.Count; i++)
                    if (array.GetItem<NSObject>(i) is { } child)
                        stack.Push((child, depth + 1));
        }
        return null;
    }

    private static bool FindView(string id)
    {
        var root = Window()?.ContentView;
        var stack = new Stack<NSView>();
        if (root is not null)
            stack.Push(root);
        while (stack.Count > 0)
        {
            var view = stack.Pop();
            if (view.AccessibilityIdentifier == id)
                return true;
            foreach (var child in view.Subviews)
                stack.Push(child);
        }
        return false;
    }

    // SWIFTUINEXT_G8_TIMESCALE stretches the step timers for slow runs (for example under an lldb retain trace).
    private static readonly double TimeScale =
        double.TryParse(Environment.GetEnvironmentVariable("SWIFTUINEXT_G8_TIMESCALE"), System.Globalization.CultureInfo.InvariantCulture, out var k) && k > 0 ? k : 1;

    private static void After(double seconds, Action action) =>
        DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(seconds * TimeScale)), action);

    private static void Capture(string name)
    {
        var window = Window();
        var view = window?.ContentView?.Superview ?? window?.ContentView;
        if (view is null)
        {
            Console.WriteLine($"NEXT_G8 capture={name} no-window");
            return;
        }
        var rep = view.BitmapImageRepForCachingDisplayInRect(view.Bounds);
        if (rep is null)
            return;
        view.CacheDisplay(view.Bounds, rep);
        var png = rep.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new NSDictionary());
        var path = Path.Combine(s_folder, name + ".png");
        png?.Save(NSUrl.FromFilename(path), atomically: true);
        Console.WriteLine($"NEXT_G8 capture={path} size={rep.PixelsWide}x{rep.PixelsHigh}");
    }
}
