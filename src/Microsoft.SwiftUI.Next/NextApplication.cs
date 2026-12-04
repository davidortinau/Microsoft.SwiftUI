using Foundation;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next;

public enum NextScenePhase
{
    Active,
    Inactive,
    Background,
}

public static class NextApplication
{
    /// <summary>
    /// Starts the SwiftUI app with <paramref name="root"/>. <paramref name="scenePhaseChanged"/>
    /// gets the scene phase on the main thread: once at start, then on each change.
    /// </summary>
    public static void Run(NXTNode root, Action<NextScenePhase>? scenePhaseChanged = null)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!NSThread.IsMain)
            throw new InvalidOperationException("SwiftUI must start on the main thread.");

        Action<string>? callback = scenePhaseChanged is null
            ? null
            : name => scenePhaseChanged(ParseScenePhase(name));
        NXTApplication.Run(root, callback!);
        GC.KeepAlive(root);
        GC.KeepAlive(callback);
    }

    internal static NextScenePhase ParseScenePhase(string name) => name switch
    {
        "active" => NextScenePhase.Active,
        "background" => NextScenePhase.Background,
        _ => NextScenePhase.Inactive,
    };
}
