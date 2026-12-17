using Foundation;
using Microsoft.SwiftUI.Native;

namespace Microsoft.SwiftUI;

/// <summary>The result of <see cref="SwiftUIExtensions.Register"/>.</summary>
public enum SwiftUIExtensionResult
{
    /// <summary>The provider registered all its kinds, or it was already registered.</summary>
    Registered = 0,
    /// <summary>No Objective-C class with that name conforms to <c>MSUIExtensionProvider</c>. Check that the app links the extension framework.</summary>
    ProviderNotFound = 1,
    /// <summary>The extension was built for a different <see cref="SwiftUIExtensions.AbiVersion"/>. Nothing was registered.</summary>
    AbiMismatch = 2,
    /// <summary>The provider registered no kind, or a kind was empty or already registered. Nothing was registered.</summary>
    KindRejected = 3,
}

/// <summary>
/// Registers Swift extensions. A Swift extension is a framework that imports MicrosoftSwiftUI,
/// declares an <c>@objc</c> class that conforms to <c>MSUIExtensionProvider</c>, and registers its view
/// kinds with <c>MSUIExtensionRegistry.register(kind:abiVersion:render:)</c>. Show a kind with
/// <see cref="Elements.ExtensionView"/>.
/// </summary>
public static class SwiftUIExtensions
{
    /// <summary>The extension ABI version of the core. An extension must report the same version.</summary>
    public static int AbiVersion => (int)MSUIExtensionRegistry.AbiVersion;

    /// <summary>Registers the kinds of the provider class with this Objective-C name. The registration is all or nothing; a provider that is already registered is not run again. Call it on the main thread before the first render that uses the kinds.</summary>
    public static SwiftUIExtensionResult Register(string providerClassName)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerClassName);
        ThrowIfNotMain();
        return (SwiftUIExtensionResult)(int)MSUIExtensionRegistry.RegisterProvider(providerClassName);
    }

    /// <summary>True if an extension registered this kind.</summary>
    public static bool IsRegistered(string kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ThrowIfNotMain();
        return MSUIExtensionRegistry.IsRegistered(kind);
    }

    private static void ThrowIfNotMain()
    {
        if (!NSThread.IsMain)
            throw new InvalidOperationException("Use the extension registry on the main thread.");
    }
}
