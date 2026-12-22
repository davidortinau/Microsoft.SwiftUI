using Foundation;
using Microsoft.SwiftUI.Elements;
using Microsoft.SwiftUI.Native;

namespace Microsoft.SwiftUI;

public enum SwiftUIScenePhase
{
    Active,
    Inactive,
    Background,
}

public static class SwiftUIApplication
{
    /// <summary>
    /// Starts the SwiftUI app with <paramref name="root"/>. <paramref name="scenePhaseChanged"/>
    /// gets the scene phase on the main thread: once at start, then on each change.
    /// </summary>
    /// <remarks>
    /// For a <see cref="Component"/> root, use <see cref="Run{TComponent}(Func{TComponent}, Action{SwiftUIScenePhase}?)"/>
    /// instead. Native views that are made before this call (for example by <c>component.Root</c> in
    /// <c>Main</c>) are in Main's outer autorelease pool, which never drains, so they stay alive after
    /// SwiftUI releases them. Use this overload for a node that is made in a drained pool.
    /// </remarks>
    public static void Run(MSUINode root, Action<SwiftUIScenePhase>? scenePhaseChanged = null)
        => Run(root, scenePhaseChanged, null, null);

    private static void Run(MSUINode root, Action<SwiftUIScenePhase>? scenePhaseChanged, double? width, double? height)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!NSThread.IsMain)
            throw new InvalidOperationException("SwiftUI must start on the main thread.");

        Action<string>? callback = scenePhaseChanged is null
            ? null
            : name => scenePhaseChanged(ParseScenePhase(name));
        if (width is { } w && height is { } h)
            MSUIApplication.Run(root, callback!, w, h);
        else
            MSUIApplication.Run(root, callback!);
        GC.KeepAlive(root);
        GC.KeepAlive(callback);
    }

    /// <summary>
    /// Makes the root component with <paramref name="create"/>, mounts it, and starts the SwiftUI app.
    /// Use this overload in <c>Main</c>. It makes and mounts the component inside an autorelease pool
    /// that drains before the app run loop starts. <c>Main</c> runs before the run loop, so its outer
    /// pool never drains: native views (for example an NSView with <c>WantsLayer</c>) that are made
    /// there stay retained after SwiftUI releases them.
    /// </summary>
    /// <remarks>
    /// AppKit makes and drains an autorelease pool for each event-loop iteration (Apple, "Using
    /// Autorelease Pool Blocks", Advanced Memory Management Programming Guide). Code in <c>Main</c> before
    /// <c>NSApplication.Run</c> is not in an iteration, so no AppKit pool drains it. This overload drains
    /// the first mount in its own pool before the run loop starts. <c>Run(MSUINode)</c>
    /// cannot drain references that were autoreleased before it was called.
    /// </remarks>
    public static void Run<TComponent>(Func<TComponent> create, Action<SwiftUIScenePhase>? scenePhaseChanged = null)
        where TComponent : Component
        => Run(create, scenePhaseChanged, null, null);

    /// <summary>Starts a SwiftUI WindowGroup with its component content and scene modifiers.</summary>
    public static void Run<TComponent>(WindowGroup<TComponent> scene, Action<SwiftUIScenePhase>? scenePhaseChanged = null)
        where TComponent : Component
    {
        ArgumentNullException.ThrowIfNull(scene);
        Run(scene.Create, scenePhaseChanged, scene.DefaultWidth, scene.DefaultHeight);
    }

    private static void Run<TComponent>(Func<TComponent> create, Action<SwiftUIScenePhase>? scenePhaseChanged,
        double? width, double? height) where TComponent : Component
    {
        ArgumentNullException.ThrowIfNull(create);
        if (!NSThread.IsMain)
            throw new InvalidOperationException("SwiftUI must start on the main thread.");

        TComponent component;
        MSUINode root;
        using (new NSAutoreleasePool())
        {
            component = create();
            root = component.Root;
        }
        Run(root, scenePhaseChanged, width, height);
        GC.KeepAlive(component);
    }

    internal static SwiftUIScenePhase ParseScenePhase(string name) => name switch
    {
        "active" => SwiftUIScenePhase.Active,
        "background" => SwiftUIScenePhase.Background,
        _ => SwiftUIScenePhase.Inactive,
    };
}
