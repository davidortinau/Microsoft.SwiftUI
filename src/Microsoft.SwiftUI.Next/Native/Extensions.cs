// Hand-written binding for the Swift extension registry (Runtime.swift: NXTExtensionRegistry).
using Foundation;
using ObjCRuntime;

namespace Microsoft.SwiftUI.Next.Native;

[BaseType(typeof(NSObject))]
[DisableDefaultCtor]
interface NXTExtensionRegistry
{
    [Static, Export("abiVersion")]
    nint AbiVersion { get; }

    [Static, Export("registerProviderNamed:")]
    nint RegisterProvider(string name);

    [Static, Export("isRegisteredKind:")]
    bool IsRegistered(string kind);
}
