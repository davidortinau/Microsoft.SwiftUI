using Foundation;
using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next;

public static class NextApplication
{
    public static void Run(NXTNode root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (!NSThread.IsMain)
            throw new InvalidOperationException("SwiftUI must start on the main thread.");

        NXTApplication.Run(root);
        GC.KeepAlive(root);
    }
}
