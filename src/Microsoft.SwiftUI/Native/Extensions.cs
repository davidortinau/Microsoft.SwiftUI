// Hand-written binding for the Swift extension registry (Runtime.swift: MSUIExtensionRegistry).
using Foundation;
using ObjCRuntime;

namespace Microsoft.SwiftUI.Native;

[BaseType(typeof(NSObject))]
[DisableDefaultCtor]
interface MSUIExtensionRegistry
{
    [Static, Export("abiVersion")]
    nint AbiVersion { get; }

    [Static, Export("registerProviderNamed:")]
    nint RegisterProvider(string name);

    [Static, Export("isRegisteredKind:")]
    bool IsRegistered(string kind);
}
