using AppKit;
using CoreGraphics;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;

namespace SwiftUINext.Settings;

// G8a on macOS: the same views as Parity41Screen (iOS), made with NSView. SWIFTUINEXT_G8_SCREEN=p41.
internal sealed class MacParity41Screen : Component
{
    internal sealed class ProbeBox : NSView
    {
        private CGSize _size;
        public ProbeBox(string id, CGSize size, NSColor color, bool hug = false)
        {
            _size = size;
            WantsLayer = true;
            Layer!.BackgroundColor = color.CGColor;
            AccessibilityIdentifier = id;
            if (hug)
            {
                SetContentHuggingPriorityForOrientation((float)NSLayoutPriority.Required, NSLayoutConstraintOrientation.Horizontal);
                SetContentHuggingPriorityForOrientation((float)NSLayoutPriority.Required, NSLayoutConstraintOrientation.Vertical);
            }
        }
        public CGSize Size { get => _size; set { _size = value; InvalidateIntrinsicContentSize(); } }
        public override CGSize IntrinsicContentSize => _size;
    }

    private ProbeBox? _fixed = new("n.fixed", new CGSize(120, 40), NSColor.SystemOrange);
    private readonly ProbeBox _framed = new("n.framed", new CGSize(120, 40), NSColor.SystemBlue);
    private readonly NSView _none = NewNone();
    private readonly ProbeBox _hug = new("n.hug", new CGSize(120, 40), NSColor.SystemRed, hug: true);
    private readonly WeakReference<NSView> _first;
    private WeakReference<NSView>? _second;
    private bool _shown = true;
    private string _status = "alive=?";

    public MacParity41Screen() => _first = new WeakReference<NSView>(_fixed!);

    private static NSView NewNone()
    {
        var view = new NSView { WantsLayer = true, AccessibilityIdentifier = "n.none" };
        view.Layer!.BackgroundColor = NSColor.SystemGreen.CGColor;
        return view;
    }

    // The self-check reads these views directly; it never keeps a strong reference to _fixed.
    internal NSView? FixedForMeasure => _fixed;
    internal NSView Framed => _framed;
    internal NSView None => _none;
    internal NSView Hug => _hug;
    internal string Status => _status;

    // Diagnostic only: why the first view is still alive (native retain count and where it is).
    internal string DescribeFirst() =>
        _first.TryGetTarget(out var v)
            ? $"handle=0x{v.Handle.Handle:x} retain={v.RetainCount} superview={v.Superview?.Class.Name ?? "null"} inWindow={v.Window is not null}"
            : "released";

    internal void Grow() { _fixed!.Size = new CGSize(160, 50); _hug.Size = new CGSize(160, 50); }
    internal void Swap() { _fixed = new ProbeBox("n.fixed", new CGSize(80, 30), NSColor.SystemPurple); _second = new WeakReference<NSView>(_fixed); }
    internal void Remove() { _shown = false; _fixed = null; }

    protected override Element Body() => new VStack("p41.stack")
    {
        Spacing = 8,
        Children =
        [
            new HStack("p41.buttons")
            {
                Children =
                [
                    new Button("n.grow") { Title = "Grow", Action = Grow },
                    new Button("n.swap") { Title = "Swap", Action = Swap },
                    new Button("n.remove") { Title = "Remove", Action = Remove },
                    new Button("n.check") { Title = "Check", Action = Check },
                ],
            },
            new Text("n.status") { Value = _status },
            .. (_shown
                ? new Element[]
                {
                    new NativeView("p41.fixed") { View = _fixed },
                    new NativeView("p41.framed") { View = _framed }.Frame(width: 200, height: 60),
                    new NativeView("p41.none") { View = _none },
                    new NativeView("p41.hug") { View = _hug },
                }
                : []),
        ],
    };

    internal void Check()
    {
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        static string Alive(WeakReference<NSView>? r) => r is null ? "none" : r.TryGetTarget(out _) ? "true" : "false";
        _status = $"first={Alive(_first)} second={Alive(_second)}";
    }
}
