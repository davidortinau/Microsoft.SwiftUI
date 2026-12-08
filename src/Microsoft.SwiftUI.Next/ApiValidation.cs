namespace Microsoft.SwiftUI.Next.Elements;

internal static class ApiValidation
{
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

    private static void RequireVersion26(string feature)
    {
        if (!OperatingSystem.IsIOSVersionAtLeast(26) && !OperatingSystem.IsMacOSVersionAtLeast(26))
            throw new PlatformNotSupportedException(feature + " requires iOS or macOS 26 or later.");
    }
}
