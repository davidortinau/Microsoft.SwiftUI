using Foundation;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next;

/// <summary>The result of <see cref="NextExtensions.Register"/>.</summary>
public enum NextExtensionResult
{
    /// <summary>The provider registered all its kinds, or it was already registered.</summary>
    Registered = 0,
    /// <summary>No Objective-C class with that name conforms to <c>NXTExtensionProvider</c>. Check that the app links the extension framework.</summary>
    ProviderNotFound = 1,
    /// <summary>The extension was built for a different <see cref="NextExtensions.AbiVersion"/>. Nothing was registered.</summary>
    AbiMismatch = 2,
    /// <summary>The provider registered no kind, or a kind was empty or already registered. Nothing was registered.</summary>
    KindRejected = 3,
}

/// <summary>
/// Registers Swift extensions. A Swift extension is a framework that imports MicrosoftSwiftUINext,
/// declares an <c>@objc</c> class that conforms to <c>NXTExtensionProvider</c>, and registers its view
/// kinds with <c>NXTExtensionRegistry.register(kind:abiVersion:render:)</c>. Show a kind with
/// <see cref="Elements.ExtensionView"/>.
/// </summary>
public static class NextExtensions
{
    /// <summary>The extension ABI version of the core. An extension must report the same version.</summary>
    public static int AbiVersion => (int)NXTExtensionRegistry.AbiVersion;

    /// <summary>Registers the kinds of the provider class with this Objective-C name. The registration is all or nothing; a provider that is already registered is not run again. Call it on the main thread before the first render that uses the kinds.</summary>
    public static NextExtensionResult Register(string providerClassName)
    {
        ArgumentException.ThrowIfNullOrEmpty(providerClassName);
        ThrowIfNotMain();
        return (NextExtensionResult)(int)NXTExtensionRegistry.RegisterProvider(providerClassName);
    }

    /// <summary>True if an extension registered this kind.</summary>
    public static bool IsRegistered(string kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        ThrowIfNotMain();
        return NXTExtensionRegistry.IsRegistered(kind);
    }

    private static void ThrowIfNotMain()
    {
        if (!NSThread.IsMain)
            throw new InvalidOperationException("Use the extension registry on the main thread.");
    }
}
