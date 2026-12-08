using Microsoft.SwiftUI.Next.Native;

namespace Microsoft.SwiftUI.Next;

/// <summary>
/// Totals of the native work since the start (or since <see cref="NextDiagnostics.Reset"/>).
/// Subtract two snapshots to get the work of one change.
/// </summary>
/// <param name="Renders">Component renders.</param>
/// <param name="NodesCreated">Native nodes created (a component host reuses its component root; not counted again).</param>
/// <param name="PropertySets">Native property assignments (one interop call each).</param>
/// <param name="PropertyBytes">
/// A shallow estimate of the top-level arguments of the property assignments, not a measure of all
/// bridge traffic: a string is 2 bytes for each UTF-16 unit, data is its length, a bool is 1, other
/// values are 8. A record array is one pointer for each item; the fields of its records (made by
/// <c>ToNative</c>) are not counted. Modifier, child, and destination arguments are not counted.
/// </param>
/// <param name="ModifierSets">Modifier chains sent (one interop call each).</param>
/// <param name="ModifierObjects">
/// Native modifier objects made for the chains that were sent. A changed chain is sent again in full, so
/// one changed modifier makes a new object for each native modifier of that node. The native setters
/// inside each <c>ToNative</c> are not counted.
/// </param>
/// <param name="StructureSets">Children, destination, and path assignments (one interop call each).</param>
/// <param name="NativeReads">
/// Native property reads during a patch (one interop call each): each controlled value (for example, a
/// TextField value) on each patch, and the destination handle of each element that has a destination.
/// </param>
public readonly record struct NextCounters(
    long Renders, long NodesCreated, long PropertySets, long PropertyBytes, long ModifierSets, long StructureSets,
    long NativeReads, long ModifierObjects)
{
    public static NextCounters operator -(NextCounters after, NextCounters before) => new(
        after.Renders - before.Renders, after.NodesCreated - before.NodesCreated,
        after.PropertySets - before.PropertySets, after.PropertyBytes - before.PropertyBytes,
        after.ModifierSets - before.ModifierSets, after.StructureSets - before.StructureSets,
        after.NativeReads - before.NativeReads, after.ModifierObjects - before.ModifierObjects);
}

/// <summary>
/// Opt-in counters for the update scope (which SwiftUI bodies run) and the interop cost (native calls
/// and argument bytes). Off by default; when off, each count is one flag check. Main thread only.
/// </summary>
public static class NextDiagnostics
{
    private static bool s_enabled;
    private static NextCounters s_counters;

    /// <summary>Turns the C# and the native counters on or off.</summary>
    public static bool CountersEnabled
    {
        get => s_enabled;
        set
        {
            s_enabled = value;
            NXTDiagnostics.CountersEnabled = value;
        }
    }

    /// <summary>The C# counters now.</summary>
    public static NextCounters Snapshot() => s_counters;

    /// <summary>
    /// How many times SwiftUI evaluated a body for the node with this key. Each node has three layers:
    /// <c>key</c> is the generated view, <c>"common:" + key</c> is the common modifier (accessibility,
    /// visibility, and other shared properties), and <c>"chain:" + key</c> is the modifier chain. A runtime
    /// helper view is <c>"helper.&lt;Type&gt;:" + key</c>; its key is empty when the helper has no node.
    /// </summary>
    public static int BodyEvaluations(string key) => (int)NXTDiagnostics.BodyEvaluations(key);

    /// <summary>
    /// All counted body evaluations (every key and layer, and the helper views). Compare it with the sum of
    /// the keys you expect to find evaluations that no listed key explains.
    /// </summary>
    public static int TotalBodyEvaluations => (int)NXTDiagnostics.TotalBodyEvaluations;

    /// <summary>Sets all C# and native counters to zero.</summary>
    public static void Reset()
    {
        s_counters = default;
        NXTDiagnostics.ResetCounters();
    }

    internal static void CountRender()
    {
        if (s_enabled)
            s_counters = s_counters with { Renders = s_counters.Renders + 1 };
    }

    internal static void CountNode()
    {
        if (s_enabled)
            s_counters = s_counters with { NodesCreated = s_counters.NodesCreated + 1 };
    }

    internal static void CountModifiers(int objects)
    {
        if (s_enabled)
            s_counters = s_counters with
            {
                ModifierSets = s_counters.ModifierSets + 1,
                ModifierObjects = s_counters.ModifierObjects + objects,
            };
    }

    internal static void CountStructure()
    {
        if (s_enabled)
            s_counters = s_counters with { StructureSets = s_counters.StructureSets + 1 };
    }

    internal static void CountRead()
    {
        if (s_enabled)
            s_counters = s_counters with { NativeReads = s_counters.NativeReads + 1 };
    }

    internal static void CountSet<T>(T value)
    {
        if (!s_enabled)
            return;
        long bytes = value switch
        {
            null => 0,
            string text => text.Length * 2L,
            byte[] data => data.Length,
            bool => 1,
            System.Array items => items.Length * (long)IntPtr.Size,
            _ => 8,
        };
        s_counters = s_counters with
        {
            PropertySets = s_counters.PropertySets + 1,
            PropertyBytes = s_counters.PropertyBytes + bytes,
        };
    }
}
