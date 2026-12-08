#if __IOS__
using CoreGraphics;
using Microsoft.SwiftUI.Next;
using Microsoft.SwiftUI.Next.Elements;
using UIKit;

namespace SwiftUINext.Settings;

// -NextScreen p41: G8a NativeView. The same views as PlainProbeTests.test35NativeView: a box with
// default hugging (flexible), the same with .frame(200, 60), a UIView with no intrinsic size, and a box
// with required hugging (intrinsic size). Grow changes the intrinsic size from C# directly, Swap gives
// a new instance, Remove takes the views out of the tree, Check reports if the first and the replacement box are still alive.
internal sealed class Parity41Screen : Component
{
    private sealed class ProbeBox : UIView
    {
        private CGSize _size;
        public ProbeBox(string id, CGSize size, UIColor color, bool hug = false)
        {
            _size = size;
            BackgroundColor = color;
            IsAccessibilityElement = true;
            AccessibilityIdentifier = id;
            if (hug)
            {
                SetContentHuggingPriority((float)UILayoutPriority.Required, UILayoutConstraintAxis.Horizontal);
                SetContentHuggingPriority((float)UILayoutPriority.Required, UILayoutConstraintAxis.Vertical);
            }
        }
        public CGSize Size { get => _size; set { _size = value; InvalidateIntrinsicContentSize(); } }
        public override CGSize IntrinsicContentSize => _size;
    }

    private ProbeBox? _fixed = new("n.fixed", new CGSize(120, 40), UIColor.SystemOrange);
    private readonly ProbeBox _framed = new("n.framed", new CGSize(120, 40), UIColor.SystemBlue);
    private readonly UIView _none = new() { BackgroundColor = UIColor.SystemGreen, IsAccessibilityElement = true, AccessibilityIdentifier = "n.none" };
    private readonly ProbeBox _hug = new("n.hug", new CGSize(120, 40), UIColor.SystemRed, hug: true);
    private readonly WeakReference<UIView> _first;
    private WeakReference<UIView>? _second;
    private bool _shown = true;
    private string _status = "alive=?";

    public Parity41Screen() => _first = new WeakReference<UIView>(_fixed!);

    protected override Element Body() => new VStack("p41.stack")
    {
        Spacing = 8,
        Children =
        [
            new HStack("p41.buttons")
            {
                Children =
                [
                    new Button("n.grow") { Title = "Grow", Action = () => { _fixed!.Size = new CGSize(160, 50); _hug.Size = new CGSize(160, 50); } },
                    new Button("n.swap") { Title = "Swap", Action = () => { _fixed = new ProbeBox("n.fixed", new CGSize(80, 30), UIColor.SystemPurple); _second = new WeakReference<UIView>(_fixed); } },
                    // The screen also drops its own reference, so only the runtime can keep the view alive.
                    new Button("n.remove") { Title = "Remove", Action = () => { _shown = false; _fixed = null; } },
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

    private void Check()
    {
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        static string Alive(WeakReference<UIView>? r) => r is null ? "none" : r.TryGetTarget(out _) ? "true" : "false";
        _status = $"first={Alive(_first)} second={Alive(_second)}";
    }
}
#endif
