using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.SwiftUI.Native;

namespace Microsoft.SwiftUI;

/// <summary>
/// Totals of the native work since the start (or since <see cref="SwiftUIDiagnostics.Reset"/>).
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
public readonly record struct SwiftUICounters(
    long Renders, long NodesCreated, long PropertySets, long PropertyBytes, long ModifierSets, long StructureSets,
    long NativeReads, long ModifierObjects)
{
    public static SwiftUICounters operator -(SwiftUICounters after, SwiftUICounters before) => new(
        after.Renders - before.Renders, after.NodesCreated - before.NodesCreated,
        after.PropertySets - before.PropertySets, after.PropertyBytes - before.PropertyBytes,
        after.ModifierSets - before.ModifierSets, after.StructureSets - before.StructureSets,
        after.NativeReads - before.NativeReads, after.ModifierObjects - before.ModifierObjects);
}

/// <summary>
/// G2 payload totals since the start (or since <see cref="SwiftUIDiagnostics.Reset"/>), counted where the data
/// crosses the boundary. Subtract two snapshots to get the payload of one change. The sizes are the
/// <see cref="SwiftUICounters.PropertyBytes"/> sizes: a string is 2 bytes for each UTF-16 unit, data is its
/// length, a bool is 1, a number is 8, and a native handle or callback is one pointer.
/// </summary>
/// <param name="RecordBytes">
/// The record fields sent by the native setters inside each record conversion (for example, the options of a
/// Picker). Each setter counts its field, so a second conversion is counted again.
/// </param>
/// <param name="ModifierBytes">
/// The arguments of the native modifier factory calls that were made: the values, one pointer for each
/// action, and one handle for each slot node (view content).
/// </param>
/// <param name="ModifierHandleBytes">The native modifier objects in the modifier arrays that were sent (one handle each).</param>
/// <param name="ChildBytes">The node handles of the children, destination, label, and path assignments (one handle each).</param>
/// <param name="EnvironmentReports">Environment reports received from SwiftUI (native to C#).</param>
/// <param name="EnvironmentReportBytes">The text of the received environment reports.</param>
public readonly record struct SwiftUIPayloadCounters(
    long RecordBytes, long ModifierBytes, long ModifierHandleBytes, long ChildBytes, long EnvironmentReports,
    long EnvironmentReportBytes)
{
    public static SwiftUIPayloadCounters operator -(SwiftUIPayloadCounters after, SwiftUIPayloadCounters before) => new(
        after.RecordBytes - before.RecordBytes, after.ModifierBytes - before.ModifierBytes,
        after.ModifierHandleBytes - before.ModifierHandleBytes, after.ChildBytes - before.ChildBytes,
        after.EnvironmentReports - before.EnvironmentReports,
        after.EnvironmentReportBytes - before.EnvironmentReportBytes);
}

/// <summary>
/// Opt-in counters for the update scope (which SwiftUI bodies run) and the interop cost (native calls
/// and argument bytes). Off by default; when off, each count is one flag check. Main thread only.
/// An app can remove all counting code from a trimmed or NativeAOT build with the feature switch
/// <c>&lt;RuntimeHostConfigurationOption Include="Microsoft.SwiftUI.SwiftUIDiagnostics.IsSupported" Value="false" Trim="true" /&gt;</c>.
/// </summary>
public static class SwiftUIDiagnostics
{
    private const string SupportSwitch = "Microsoft.SwiftUI.SwiftUIDiagnostics.IsSupported";
    private static bool s_enabled;
    private static SwiftUICounters s_counters;
    private static SwiftUIPayloadCounters s_payload;

    /// <summary>
    /// False when the app sets the feature switch <c>Microsoft.SwiftUI.SwiftUIDiagnostics.IsSupported</c>
    /// to false. The trimmer then removes the counting code, and <see cref="CountersEnabled"/> stays false.
    /// </summary>
    [FeatureSwitchDefinition(SupportSwitch)]
    public static bool IsSupported => !AppContext.TryGetSwitch(SupportSwitch, out var supported) || supported;

    /// <summary>Turns the C# and the native counters on or off. It stays false when <see cref="IsSupported"/> is false.</summary>
    public static bool CountersEnabled
    {
        get => s_enabled && IsSupported;
        set
        {
            if (!IsSupported)
                return;
            s_enabled = value;
            MSUIDiagnostics.CountersEnabled = value;
        }
    }

    /// <summary>The C# counters now.</summary>
    public static SwiftUICounters Snapshot() => s_counters;

    /// <summary>The G2 payload counters now.</summary>
    public static SwiftUIPayloadCounters PayloadSnapshot() => s_payload;

    /// <summary>
    /// How many times SwiftUI evaluated a body for the node with this key. Each node has three layers:
    /// <c>key</c> is the generated view, <c>"common:" + key</c> is the common modifier (accessibility,
    /// visibility, and other shared properties), and <c>"chain:" + key</c> is the modifier chain. A runtime
    /// helper view is <c>"helper.&lt;Type&gt;:" + key</c>; its key is empty when the helper has no node.
    /// </summary>
    public static int BodyEvaluations(string key) => (int)MSUIDiagnostics.BodyEvaluations(key);

    /// <summary>
    /// All counted body evaluations (every key and layer, and the helper views). Compare it with the sum of
    /// the keys you expect to find evaluations that no listed key explains.
    /// </summary>
    public static int TotalBodyEvaluations => (int)MSUIDiagnostics.TotalBodyEvaluations;

    /// <summary>Sets all C# and native counters to zero.</summary>
    public static void Reset()
    {
        s_counters = default;
        s_payload = default;
        MSUIDiagnostics.ResetCounters();
    }

    internal static void CountRender()
    {
        if (s_enabled && IsSupported)
            s_counters = s_counters with { Renders = s_counters.Renders + 1 };
    }

    internal static void CountNode()
    {
        if (s_enabled && IsSupported)
            s_counters = s_counters with { NodesCreated = s_counters.NodesCreated + 1 };
    }

    // Counted beside the SetModifiers send: one handle for each native modifier object in the array.
    internal static void CountModifiers(int objects)
    {
        if (!s_enabled || !IsSupported)
            return;
        s_counters = s_counters with
        {
            ModifierSets = s_counters.ModifierSets + 1,
            ModifierObjects = s_counters.ModifierObjects + objects,
        };
        s_payload = s_payload with { ModifierHandleBytes = s_payload.ModifierHandleBytes + objects * (long)IntPtr.Size };
    }

    // Counted beside one native modifier factory call: its argument bytes and its slot node handles.
    internal static void CountModifierCall(Elements.Modifier modifier, int slotNodes)
    {
        if (!s_enabled || !IsSupported)
            return;
        s_payload = s_payload with
        {
            ModifierBytes = s_payload.ModifierBytes + modifier.PayloadBytes + slotNodes * (long)IntPtr.Size,
        };
    }

    // Counted beside a children, destination, label, or path send: one handle for each node in it.
    internal static void CountStructure(int handles)
    {
        if (!s_enabled || !IsSupported)
            return;
        s_counters = s_counters with { StructureSets = s_counters.StructureSets + 1 };
        s_payload = s_payload with { ChildBytes = s_payload.ChildBytes + handles * (long)IntPtr.Size };
    }

    // Counted where SwiftUI calls C# with an environment report (native to C#).
    internal static void CountEnvironmentReport(string report)
    {
        if (!s_enabled || !IsSupported)
            return;
        s_payload = s_payload with
        {
            EnvironmentReports = s_payload.EnvironmentReports + 1,
            EnvironmentReportBytes = s_payload.EnvironmentReportBytes + Bytes(report),
        };
    }

    // Counted beside each native setter of a generated record conversion (ToNative).
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordField(string? value) => CountRecordBytes(Bytes(value));

    // A struct record field (for example a MapKit region) is sent by value: count its size.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordStruct<T>(T value) where T : unmanaged => CountRecordBytes(Unsafe.SizeOf<T>());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordField(byte[]? value) => CountRecordBytes(value?.Length ?? 0);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordField(bool value) => CountRecordBytes(1);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordField(double value) => CountRecordBytes(8);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void CountRecordField(long value) => CountRecordBytes(8);

    private static void CountRecordBytes(long bytes)
    {
        if (!s_enabled || !IsSupported)
            return;
        s_payload = s_payload with { RecordBytes = s_payload.RecordBytes + bytes };
    }

    /// <summary>The bytes of one string modifier argument (the PropertyBytes size).</summary>
    internal static long Bytes(string? text) => (text?.Length ?? 0) * 2L;

    // G5: an unknown property value gives a diagnostic line and the native side does not trap.
    // These lines are always written (they do not depend on CountersEnabled), as MSUI_MODIFIER_ERROR is.
    internal static void UnknownValue(string key, string property, string? value, string accepted, string fallback) =>
        Console.WriteLine($"MSUI_PROPERTY_ERROR key={key} property={property} value={value} error=Unknown " +
            $"fix=Use one of: {accepted}. The native view uses {fallback}.");

    internal static string UnknownEnum(string type, int value, string fallback)
    {
        if (!s_propertyQuiet)
            Console.WriteLine($"MSUI_PROPERTY_ERROR key={s_propertyKey ?? "(none)"} property={type} value={value} error=Unknown " +
                $"fix=Use a defined {type} case. The native view uses {fallback}.");
        return fallback;
    }

    // The element key for UnknownEnum lines, and quiet for a value that was already reported
    // (an unchanged modifier that is sent again because a sibling modifier changed).
    [ThreadStatic] private static string? s_propertyKey;
    [ThreadStatic] private static bool s_propertyQuiet;

    internal static PropertyScope Property(string key, bool quiet = false) => new(key, quiet);

    internal readonly ref struct PropertyScope
    {
        private readonly string? _key;
        private readonly bool _quiet;

        internal PropertyScope(string key, bool quiet)
        {
            _key = s_propertyKey;
            _quiet = s_propertyQuiet;
            s_propertyKey = key;
            s_propertyQuiet = quiet;
        }

        public void Dispose()
        {
            s_propertyKey = _key;
            s_propertyQuiet = _quiet;
        }
    }

    internal static void CountRead()
    {
        if (s_enabled && IsSupported)
            s_counters = s_counters with { NativeReads = s_counters.NativeReads + 1 };
    }

    internal static void CountSet<T>(T value)
    {
        if (!s_enabled || !IsSupported)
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
