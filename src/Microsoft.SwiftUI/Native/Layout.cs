// Hand-written binding for the Layout adapter (Runtime.swift: MSUILayoutDelegate, MSUILayoutSubviews).
using CoreGraphics;
using Foundation;
using ObjCRuntime;

namespace Microsoft.SwiftUI.Native;

[Protocol, Model]
[BaseType(typeof(NSObject))]
interface MSUILayoutDelegate
{
    [Abstract]
    [Export("sizeThatFitsWidth:height:subviews:")]
    CGSize SizeThatFits(double width, double height, MSUILayoutSubviews subviews);

    [Abstract]
    [Export("placeSubviewsInBounds:width:height:subviews:")]
    void PlaceSubviews(CGRect bounds, double width, double height, MSUILayoutSubviews subviews);
}

interface IMSUILayoutDelegate { }

[BaseType(typeof(NSObject))]
[DisableDefaultCtor]
interface MSUILayoutSubviews
{
    [Export("count")]
    nint Count { get; }

    [Export("sizeThatFitsAt:width:height:")]
    CGSize SizeThatFits(nint index, double width, double height);

    [Export("placeAt:x:y:anchorX:anchorY:width:height:")]
    void Place(nint index, double x, double y, double anchorX, double anchorY, double width, double height);
}
