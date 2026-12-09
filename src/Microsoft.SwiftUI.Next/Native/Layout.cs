// Hand-written binding for the Layout adapter (Runtime.swift: NXTLayoutDelegate, NXTLayoutSubviews).
using CoreGraphics;
using Foundation;
using ObjCRuntime;

namespace Microsoft.SwiftUI.Next.Native;

[Protocol, Model]
[BaseType(typeof(NSObject))]
interface NXTLayoutDelegate
{
    [Abstract]
    [Export("sizeThatFitsWidth:height:subviews:")]
    CGSize SizeThatFits(double width, double height, NXTLayoutSubviews subviews);

    [Abstract]
    [Export("placeSubviewsInBounds:width:height:subviews:")]
    void PlaceSubviews(CGRect bounds, double width, double height, NXTLayoutSubviews subviews);
}

interface INXTLayoutDelegate { }

[BaseType(typeof(NSObject))]
[DisableDefaultCtor]
interface NXTLayoutSubviews
{
    [Export("count")]
    nint Count { get; }

    [Export("sizeThatFitsAt:width:height:")]
    CGSize SizeThatFits(nint index, double width, double height);

    [Export("placeAt:x:y:anchorX:anchorY:width:height:")]
    void Place(nint index, double x, double y, double anchorX, double anchorY, double width, double height);
}
