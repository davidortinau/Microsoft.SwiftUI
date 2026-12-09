namespace Microsoft.SwiftUI.Next.Elements;

internal static class ApiValidation
{
    internal static void AccessibilityAddTraits(AccessibilityTraits traits)
    {
        if (!Enum.IsDefined(traits))
            throw new ArgumentOutOfRangeException(nameof(traits), traits, "Unknown accessibility traits.");
    }

    internal static void ScaleEffect(double x, double y, UnitPoint? anchor)
    {
        if (!double.IsFinite(x))
            throw new ArgumentOutOfRangeException(nameof(x), "Scale must be finite.");
        if (!double.IsFinite(y))
            throw new ArgumentOutOfRangeException(nameof(y), "Scale must be finite.");
        if (anchor is { } point && (!double.IsFinite(point.X) || !double.IsFinite(point.Y)))
            throw new ArgumentOutOfRangeException(nameof(anchor), "Anchor coordinates must be finite.");
    }

    internal static void UniformScaleEffect(double s, UnitPoint? anchor)
    {
        if (!double.IsFinite(s))
            throw new ArgumentOutOfRangeException(nameof(s), "Scale must be finite.");
        ScaleEffect(s, s, anchor);
    }

    internal static string ButtonRole(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not ("" or "destructive" or "cancel" or "close" or "confirm"))
            throw new ArgumentException("Button role must be empty, destructive, cancel, close, or confirm.", nameof(value));
        if (value is "close" or "confirm")
            RequireVersion26("ButtonRole." + value);
        return value;
    }

    internal static void Toolbar(Element[] content)
    {
        foreach (var item in content)
        {
            if (item is not (ToolbarItem or ToolbarItemGroup or ToolbarSpacer))
                throw new ArgumentException("Toolbar content must be ToolbarItem, ToolbarItemGroup, or ToolbarSpacer.", nameof(content));
            if (item is ToolbarSpacer)
                RequireVersion26(nameof(ToolbarSpacer));
        }
    }

    // The backstop must inspect values that are unavailable on the current platform.
#pragma warning disable CA1416
    internal static void ValidateToolbarVisibility(Visibility visibility, ToolbarPlacement bars)
    {
        if (!Enum.IsDefined(bars))
            throw new ArgumentOutOfRangeException(nameof(bars), bars, "Unknown toolbar placement.");
        if (OperatingSystem.IsMacOS() && bars is ToolbarPlacement.NavigationBar or ToolbarPlacement.TabBar or ToolbarPlacement.BottomBar)
            throw new PlatformNotSupportedException(bars + " requires iOS. Use WindowToolbar for the macOS window toolbar.");
        if (OperatingSystem.IsIOS() && bars == ToolbarPlacement.WindowToolbar)
            throw new PlatformNotSupportedException("WindowToolbar requires macOS.");
    }
#pragma warning restore CA1416

    private static void RequireVersion26(string feature)
    {
        if (!OperatingSystem.IsIOSVersionAtLeast(26) && !OperatingSystem.IsMacOSVersionAtLeast(26))
            throw new PlatformNotSupportedException(feature + " requires iOS or macOS 26 or later.");
    }
}
