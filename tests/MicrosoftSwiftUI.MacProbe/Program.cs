using AppKit;
using CoreGraphics;
using CoreFoundation;
using Foundation;
using ObjCRuntime;
using Microsoft.SwiftUI;
using Microsoft.SwiftUI.Elements;

var mode = Environment.GetEnvironmentVariable("GAP_MODE") ?? "scroll";
foreach (Action invalidScale in new Action[] {
    () => new Text("invalid").ScaleEffect(x: double.NaN),
    () => new Text("invalid").ScaleEffect(y: double.PositiveInfinity),
    () => new Text("invalid").ScaleEffect(anchor: new UnitPoint(double.NegativeInfinity, 0))
})
{
    try { invalidScale(); throw new InvalidOperationException("Accepted a non-finite scale or anchor."); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine("GUARD rejected non-finite scale/anchor"); }
}
foreach (Action invalidFont in new Action[] {
    () => Font.CTFont("Neucha:Bold", 28),
    () => Font.CTFont("Neucha", 28, "AppleSDGothicNeo-Bold,Other"),
    () => Font.CTFont("Neucha", double.NaN),
    () => Font.CTFont("Neucha", 28, " ")
})
{
    try { invalidFont(); throw new InvalidOperationException("Accepted an invalid CTFont name or size."); }
    catch (ArgumentException) { Console.WriteLine("GUARD rejected invalid CTFont name/size"); }
}
static string AnimationSpec(Animation animation) =>
    typeof(Animation).GetProperty("Spec", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
        ?.GetValue(animation) as string
    ?? throw new InvalidOperationException("Animation.Spec (internal string property) is missing; update the Spring guard.");
foreach (var (animation, expected) in new[] {
    (Animation.Spring(), "spring"),
    (Animation.Spring(0.4), "spring:0.4:0.825:0"),
    (Animation.Spring(0.5, 0.825, 0), "spring:0.5:0.825:0")
})
{
    if (AnimationSpec(animation) != expected)
        throw new InvalidOperationException($"Animation spec {AnimationSpec(animation)} != {expected}.");
    Console.WriteLine($"GUARD animation spec {expected}");
}
#if TOOLBAR_PLATFORM_WARNINGS
_ = ToolbarPlacement.TabBar;
_ = ToolbarPlacement.NavigationBar;
_ = ToolbarPlacement.BottomBar;
#endif
if (mode == "uniform-scale")
{
    try
    {
        _ = new Text("invalid").ScaleEffect(double.NegativeInfinity);
        throw new InvalidOperationException("Accepted a non-finite uniform scale.");
    }
    catch (ArgumentOutOfRangeException error) when (error.ParamName == "s")
    {
        Console.WriteLine("GUARD rejected non-finite uniform scale");
    }
}
if (mode.StartsWith("modal", StringComparison.Ordinal))
{
    try
    {
        _ = new Text("invalid").AccessibilityAddTraits((AccessibilityTraits)999);
        throw new InvalidOperationException("Accepted unknown accessibility traits.");
    }
    catch (ArgumentOutOfRangeException) { Console.WriteLine("GUARD rejected unknown accessibility traits"); }
}
if (mode.StartsWith("toolbar", StringComparison.Ordinal))
{
    foreach (var name in new[] { "NavigationBar", "TabBar", "BottomBar" })
    {
        var placement = Enum.Parse<ToolbarPlacement>(name);
        try
        {
            _ = new Text("invalid").ToolbarVisibility(Visibility.Hidden, placement);
            throw new InvalidOperationException("Accepted unavailable macOS toolbar placement " + placement);
        }
        catch (PlatformNotSupportedException)
        {
            Console.WriteLine("GUARD rejected " + placement);
        }
    }
}
if (Environment.GetEnvironmentVariable("FONT_PATH") is { } fontPath
    && CoreText.CTFontManager.RegisterFontsForUrl(NSUrl.FromFilename(fontPath), CoreText.CTFontManagerScope.Process) is { } fontError)
    throw new InvalidOperationException("Cannot register " + fontPath + ": " + fontError);
var output = Environment.GetEnvironmentVariable("PROBE_OUTPUT")
    ?? throw new ArgumentException("PROBE_OUTPUT must name the evidence directory.");
Directory.CreateDirectory(output);
static void DumpAccessibility(NSObject value, HashSet<nint> seen)
{
    if (!seen.Add(value.Handle))
        return;
    string[] attributes = ["accessibilityIdentifier", "accessibilityLabel", "accessibilityHelp", "accessibilityValue"];
    foreach (var attribute in attributes)
    {
        var selector = new Selector(attribute);
        if (value.RespondsToSelector(selector) && value.PerformSelector(selector) is { } result)
            Console.WriteLine($"AX {attribute}={result}");
    }
    var children = new Selector("accessibilityChildren");
    if (value.RespondsToSelector(children) && value.PerformSelector(children) is NSArray items)
        for (nuint index = 0; index < items.Count; index++)
            DumpAccessibility(items.GetItem<NSObject>(index), seen);
}
var delay = Environment.GetEnvironmentVariable("AILOHA_AGENT_PORT") is null ? 10 : 60;
if (Environment.GetEnvironmentVariable("PROBE_RESIZE") is { } resize)
{
    var dimensions = resize.Split(',');
    var size = new CGSize(double.Parse(dimensions[0], System.Globalization.CultureInfo.InvariantCulture),
        double.Parse(dimensions[1], System.Globalization.CultureInfo.InvariantCulture));
    DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(4)), () =>
    {
        var window = NSApplication.SharedApplication.DangerousWindows[0]
            ?? throw new InvalidOperationException("No owned window to resize.");
        window.SetFrame(new CGRect(window.Frame.Location, size), display: true);
        Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "RESIZED {0:F1} {1:F1}", (double)window.Frame.Width, (double)window.Frame.Height));
    });
}
if (Environment.GetEnvironmentVariable("PROBE_SCROLL_BOTTOM") is not null)
{
    // An outside `screencapture -l` takes on-screen images before and after this scroll.
    DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(3)), () =>
    {
        foreach (var window in NSApplication.SharedApplication.DangerousWindows)
            Console.WriteLine($"WINDOW {window.WindowNumber}");
    });
    DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(6)), () =>
    {
        static void Scroll(NSView view)
        {
            if (view is NSScrollView scrollView && scrollView.DocumentView is { } document)
            {
                var clip = scrollView.ContentView.Bounds.Height;
                var from = scrollView.ContentView.Bounds.Y;
                var bottom = document.IsFlipped ? Math.Max(0, document.Frame.Height - clip) : 0;
                scrollView.ContentView.ScrollToPoint(new CGPoint(0, bottom));
                scrollView.ReflectScrolledClipView(scrollView.ContentView);
                // The clip's edges in window points from the top, for the pixel checks.
                var frame = scrollView.ContentView.ConvertRectToView(scrollView.ContentView.Bounds, null);
                var height = scrollView.Window?.ContentView?.Bounds.Height ?? 0;
                Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "SCROLLED document={0:F1} clip={1:F1} from={6:F1} y={2:F1} clipTop={3:F1} clipBottom={4:F1} windowHeight={5:F1}",
                    (double)document.Frame.Height, (double)clip, (double)bottom, (double)(height - frame.GetMaxY()), (double)(height - frame.Y), (double)height, (double)from));
            }
            foreach (var child in view.Subviews)
                Scroll(child);
        }
        foreach (var window in NSApplication.SharedApplication.DangerousWindows)
            if (window.ContentView is { } content)
                Scroll(content);
    });
}
DispatchQueue.MainQueue.DispatchAfter(new DispatchTime(DispatchTime.Now, TimeSpan.FromSeconds(delay)), () =>
{
    var windows = NSApplication.SharedApplication.DangerousWindows;
    var captured = 0;
    for (nint i = 0; i < (nint)windows.Count; i++)
    {
        if (windows[i] is not { ContentView: { } view } window)
            continue;
        DumpAccessibility(view, []);
        using var bitmap = view.BitmapImageRepForCachingDisplayInRect(view.Bounds)
            ?? throw new InvalidOperationException("Cannot allocate the window capture.");
        view.CacheDisplay(view.Bounds, bitmap);
        using var png = bitmap.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new NSDictionary())
            ?? throw new InvalidOperationException("Cannot encode the window capture.");
        var path = Path.Combine(output, $"dotnet-{mode}-{captured++}.png");
        if (!png.Save(NSUrl.FromFilename(path), atomically: true))
            throw new IOException("Cannot save " + path);
        Console.WriteLine($"CAPTURE {path} bounds={view.Bounds} key={window.IsKeyWindow} occlusion={window.OcclusionState} toolbar={window.Toolbar?.Visible} topInset={window.Frame.Height - window.ContentLayoutRect.Height}");
        if (view.Superview is { } frame)
        {
            using var frameBitmap = frame.BitmapImageRepForCachingDisplayInRect(frame.Bounds)
                ?? throw new InvalidOperationException("Cannot allocate the frame capture.");
            frame.CacheDisplay(frame.Bounds, frameBitmap);
            using var framePng = frameBitmap.RepresentationUsingTypeProperties(NSBitmapImageFileType.Png, new NSDictionary())
                ?? throw new InvalidOperationException("Cannot encode the frame capture.");
            if (!framePng.Save(NSUrl.FromFilename(Path.Combine(output, $"dotnet-{mode}-frame-{captured - 1}.png")), atomically: true))
                throw new IOException("Cannot save the frame capture.");
        }
    }
    if (captured == 0)
        throw new InvalidOperationException("No window to capture.");
    NSApplication.SharedApplication.Terminate(null);
});
if (mode.StartsWith("sidebar", StringComparison.Ordinal))
    SwiftUIApplication.Run(new WindowGroup<MacShellProbe>(() => new MacShellProbe(mode))
        .DefaultSize(mode == "sidebar-scroll" ? 900 : 1280, mode == "sidebar-scroll" ? 700 : mode == "sidebar-short" ? 420 : 900));
else if (mode.StartsWith("window", StringComparison.Ordinal))
    SwiftUIApplication.Run(new WindowGroup<MacShellProbe>(() => new MacShellProbe(mode))
        .DefaultSize(mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : 1120,
            mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : 680));
else
    SwiftUIApplication.Run(() => new MacShellProbe(mode));

sealed class MacShellProbe(string mode) : Component
{
    protected override Element Body()
    {
        if (mode == "font")
        {
            Text FontRow(string key, Font font) => new Text(key) { Value = "한국어 Hello" }.Font(font);
            return new VStack("fonts")
            {
                Alignment = HorizontalAlignment.Leading,
                Spacing = 8,
                Children = [
                    FontRow("fixed", Font.CustomFixedSize("Neucha", 28)),
                    FontRow("cascade-regular", Font.CTFont("Neucha", 28, "AppleSDGothicNeo-Regular")),
                    FontRow("cascade-bold", Font.CTFont("Neucha", 28, "AppleSDGothicNeo-Bold"))
                ]
            }.Padding(12).Background(Color.White).ForegroundStyle(Color.Black);
        }
        if (mode == "hscroll")
        {
            Color[] colors = [Color.Red, Color.Green, Color.Blue, Color.Orange];
            return new HScroll("hscroll")
            {
                ShowsIndicators = true,
                Children = [.. Enumerable.Range(0, 12).Select(i => (Element)new Text($"tile-{i}") { Value = "" }
                    .Frame(width: 60, height: 40).Background(colors[i % 4]))]
            }.Frame(width: 300, height: 80);
        }
        if (mode == "uniform-scale")
        {
            Text Square(string key, Color color) => new Text(key) { Value = "" }
                .Frame(width: 40, height: 40).Background(color);
            return new HStack("scales")
            {
                Spacing = 80,
                Children = [
                    Square("uniform", Color.Red).ScaleEffect(1.5),
                    Square("anchored", Color.Blue).ScaleEffect(1.5, anchor: UnitPoint.TopLeading),
                    Square("x-only", Color.Green).ScaleEffect(x: 1.5),
                    Square("y-only", Color.Yellow).ScaleEffect(y: 1.5)
                ]
            };
        }
        if (mode.StartsWith("modal", StringComparison.Ordinal))
        {
            var children = new List<Element>
            {
                new Button("background") { Title = "Background action" }
                    .WithAccessibilityHidden(mode is "modal-open" or "modal-hidden-only")
            };
            if (mode != "modal-closed")
                children.Add(new VStack("card")
                {
                    Children = [
                        new Text("card-title") { Value = "Modal card" },
                        new Button("modal-action") { Title = "Modal action" }
                    ]
                }.Frame(width: 240, height: 120)
                    .AccessibilityElement(AccessibilityChildBehavior.Contain)
                    .AccessibilityAddTraits(mode is "modal-no-traits" or "modal-hidden-only" ? AccessibilityTraits.None : AccessibilityTraits.IsModal)
                    .AccessibilityIdentifier("modal-card"));
            return new VStack("modal-root") { Spacing = 20, Children = [.. children] };
        }
        if (mode.StartsWith("labels", StringComparison.Ordinal))
        {
            var form = new Form("form")
            {
                Children = [
                    new TextField("account") { Placeholder = "Account prompt", Value = "sample value" },
                    new SecureField("secret") { Placeholder = "Secret prompt", Value = "sample" }
                ]
            };
            return mode == "labels-hidden" ? form.LabelsHidden() : form;
        }
        if (mode.StartsWith("toolbar", StringComparison.Ordinal))
            return new VStack("toolbar-content")
            {
                Children = [new Text("toolbar-status") { Value = "Window toolbar probe" }]
            }.Frame(minWidth: 600, minHeight: 200)
                .Toolbar(new ToolbarItem("tools")
                {
                    Placement = "primaryAction",
                    Children = [new Button("tool-button") { Title = "Tools" }]
                })
                .ToolbarVisibility(mode == "toolbar-hidden" ? Visibility.Hidden : Visibility.Visible, ToolbarPlacement.WindowToolbar);
        if (mode.StartsWith("window", StringComparison.Ordinal))
            return new VStack("features")
            {
                Spacing = 20,
                Children = [
                    new Text("size") { Value = "WindowGroup defaultSize 1120 x 680" },
                    new Button("help") { Title = "Help target" }.Help("API: local | version 1"),
                    new HStack("symbols")
                    {
                        Children = [
                            new Symbol("original") { Name = "arrow.left.square", Size = 48 },
                            new Symbol("mirrored") { Name = "arrow.left.square", Size = 48 }.ScaleEffect(x: -1),
                            new Symbol("anchor") { Name = "arrow.left.square", Size = 48 }
                                .ScaleEffect(x: -0.75, y: 1.25, anchor: UnitPoint.TopLeading)
                        ]
                    }
                ]
            };
        if (mode.StartsWith("l3", StringComparison.Ordinal))
        {
            // KD-SH-L3: a detail page with and without a primaryAction item, optionally with the
            // window toolbar forced visible. The red bar marks the top of the detail content.
            Element page = new VStack("l3-page")
            {
                Spacing = 0,
                Children = [
                    new Text("l3-bar") { Value = "" }
                        .Frame(maxWidth: double.PositiveInfinity, minHeight: 40, maxHeight: 40).Background(Color.Red),
                    new Spacer("l3-space")
                ]
            };
            page = new Toolbar("l3-toolbar")
            {
                Children = mode.StartsWith("l3-items", StringComparison.Ordinal)
                    ? [page, new ToolbarItem("l3-refresh") { Placement = "primaryAction", Children = [new Button("l3-refresh-button") { Title = "Refresh" }] }]
                    : [page]
            };
            if (mode.EndsWith("-visible", StringComparison.Ordinal))
                page = page.ToolbarVisibility(Visibility.Visible, ToolbarPlacement.WindowToolbar);
            return new SplitView("l3-split")
            {
                ColumnVisibility = "all", SidebarToggleHidden = !mode.Contains("-toggle", StringComparison.Ordinal), Style = "balanced",
                SidebarMinWidth = 260, SidebarIdealWidth = 260, SidebarMaxWidth = 260,
                Children = [
                    new VStack("sidebar") { Children = [new Text("sidebar-text") { Value = "Sidebar" }, new Spacer("sidebar-space")] },
                    new NavigationStack("detail") { Children = [page] }
                ]
            }.Frame(minWidth: 600, minHeight: 200).ButtonStyle(PrimitiveButtonStyle.Plain);
        }
        var sourceSidebar = mode.StartsWith("sidebar", StringComparison.Ordinal);
        Element Row(int i)
        {
            Element label = new HStack($"label-{i}")
            {
                Spacing = 8,
                Children = [
                    sourceSidebar
                        ? new Symbol($"symbol-{i}") { Name = "circle", Size = 18 }.Frame(width: 22, height: 22)
                        : new Symbol($"symbol-{i}") { Name = "circle", Size = 18 },
                    new Text($"title-{i}") { Value = $"Row {i:00}" }, new Spacer($"space-{i}")
                ]
            };
            if (sourceSidebar)
                label = label.Padding(new EdgeInsets(10, 16, 10, 8))
                    .Frame(maxWidth: double.PositiveInfinity, alignment: Alignment.Leading)
                    .Background(i == 0 ? Color.Gray.Opacity(0.15) : Color.Clear)
                    .ClipShape(Shape.RoundedRectangle(8));
            var button = new Button($"row-{i}") { Children = [label] };
            return sourceSidebar ? button : button.Frame(width: 180, height: 28);
        }
        Element[] rows = [.. Enumerable.Range(0, sourceSidebar ? 12 : 30).Select(Row)];
        if (sourceSidebar)
            rows = [.. rows.Take(8), new Divider("row-rule").Padding(new EdgeInsets(8, 0, 8, 0)), .. rows.Skip(8)];
        Element sidebar = mode == "list"
            ? new List("list") { Children = rows }.ListStyle(ListStyle.Sidebar)
            : new Scroll("scroll")
            {
                Padding = 0, Spacing = 0,
                Children = [sourceSidebar
                    ? new VStack("rows") { Spacing = 4, Children = rows }.Padding(8)
                    : new VStack("rows") { Spacing = 0, Children = rows }]
            };
        return new SplitView("split")
        {
            ColumnVisibility = "all", SidebarToggleHidden = true, Style = sourceSidebar ? "balanced" : "automatic",
            SidebarMinWidth = 260, SidebarIdealWidth = 260, SidebarMaxWidth = 260,
            Children = [
                new VStack("sidebar")
                {
                    Spacing = 0,
                    Children = [sidebar, new Divider("divider"), new Button("footer") { Title = "Footer" }]
                },
                new NavigationStack("detail") { Children = [new Text("detail-text") { Value = "Detail" }] }
            ]
        }.Frame(minWidth: 600, minHeight: 200).ButtonStyle(PrimitiveButtonStyle.Plain);
    }
}
