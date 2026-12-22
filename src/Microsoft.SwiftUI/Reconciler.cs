using System.Collections.Immutable;
using System.Diagnostics;
using System.Reflection.Metadata;
using CoreFoundation;
using Foundation;
using Microsoft.SwiftUI.Native;

[assembly: MetadataUpdateHandler(typeof(Microsoft.SwiftUI.Elements.SwiftUIHotReload))]

namespace Microsoft.SwiftUI.Elements;

/// <summary>An immutable description of one native node. A new tree is built on each render.</summary>
public abstract class Element
{
    protected Element(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
    }

    public string Key { get; }

    private Modifier[] _modifiers = [];

    /// <summary>The SwiftUI modifiers of this element, in call order (see <see cref="ElementModifiers"/>).</summary>
    internal IReadOnlyList<Modifier> Modifiers => _modifiers;

    /// <summary>A copy of this element with one more modifier at the end of the chain.</summary>
    internal Element WithModifier(Modifier modifier)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        var copy = (Element)MemberwiseClone();
        copy._modifiers = [.. _modifiers, modifier];
        return copy;
    }

    internal virtual Element[] ChildElements => [];
    internal virtual Element? DestinationElement => null;
    internal virtual Element[]? PathElements => null;
    internal virtual Element[]? LabelElements => null;
    internal abstract MSUINode CreateNode();
    internal virtual void Attach(MSUINode node, Mounted mounted) { }
    internal abstract void Apply(MSUINode node, Element? previous, List<string> changed);
    internal virtual void RefreshBindings(MSUINode node) { }
    internal virtual bool SetChildren(MSUINode node, MSUINode[] children) => false;
    internal virtual void SetDestination(MSUINode node, MSUINode? destination) { }
    internal virtual IntPtr GetDestinationHandle(MSUINode node) => IntPtr.Zero;
    internal virtual bool SetPath(MSUINode node, MSUINode[] path) => false;
    internal virtual void SetLabel(MSUINode node, MSUINode[] label) { }
    internal virtual bool SetModifiers(MSUINode node, MSUIModifier[] modifiers) => false;
    internal virtual bool CanPatch(Element previous) => true;
}

/// <summary>Places another component's root node in this tree. The child component renders itself.</summary>
public sealed class ComponentHost : Element
{
    public ComponentHost(string key, Component component) : base(key)
    {
        ArgumentNullException.ThrowIfNull(component);
        Component = component;
    }

    public Component Component { get; }

    // SwiftUI applies a modifier to any View. A host with native modifiers puts the component root in a
    // one-child Group, which has no layout of its own and applies its modifiers to the child. When the
    // native modifiers start or stop, the host is mounted again (SwiftUI _ConditionalContent identity).
    internal bool Wrapped => Modifiers.Any(modifier => modifier.IsNative);

    internal override MSUINode CreateNode()
    {
        if (!Wrapped)
            return Component.Root;
        var group = MSUIFactory.Group(Key);
        SwiftUIDiagnostics.CountStructure(1);
        group.SetChildren([Component.Root]);
        return group;
    }

    internal override void Apply(MSUINode node, Element? previous, List<string> changed) { }
    internal override bool CanPatch(Element previous) =>
        previous is ComponentHost host && ReferenceEquals(host.Component, Component) && host.Wrapped == Wrapped;
    internal override bool SetModifiers(MSUINode node, MSUIModifier[] modifiers)
    {
        if (node is not MSUIGroup group)
            return false;
        group.Modifiers = modifiers;
        return true;
    }
}

/// <summary>A live native node and the element that last described it.</summary>
internal sealed class Mounted
{
    internal Mounted(Component owner, Element element, MSUINode node)
    {
        Owner = owner;
        Element = element;
        Node = node;
    }

    internal Component Owner { get; }
    internal Element Element { get; set; }
    internal MSUINode Node { get; }
    internal List<Mounted> Children { get; set; } = [];
    internal Mounted? Destination { get; set; }
    internal List<Mounted> Path { get; set; } = [];
    /// <summary>The mounted views of the label slot (SwiftUI label: view builder), by key.</summary>
    internal List<Mounted> Label { get; set; } = [];
    /// <summary>The mounted view content of each modifier that takes a view builder, by chain index.</summary>
    internal Dictionary<int, List<Mounted>> Slots { get; set; } = [];

    internal void RefreshBindings()
    {
        Element.RefreshBindings(Node);
        foreach (var child in Children) child.RefreshBindings();
        foreach (var child in Label) child.RefreshBindings();
        foreach (var child in Path) child.RefreshBindings();
        foreach (var slot in Slots.Values)
            foreach (var child in slot) child.RefreshBindings();
        Destination?.RefreshBindings();
    }

    // Native callbacks are attached once per node and always run the current element's handler.
    // They hold the node weakly: a strong reference would make a loop (native block -> delegate ->
    // Mounted -> native node) that keeps removed nodes and their components alive.
    internal static void Invoke(WeakReference<Mounted> target, Action<Mounted> handler)
    {
        if (!target.TryGetTarget(out var mounted))
            return;
        handler(mounted);
        mounted.Owner.Render("event");
    }
}

/// <summary>A screen whose state lives in C# fields and whose UI comes from <see cref="Body"/>.</summary>
public abstract class Component
{
    private static readonly List<WeakReference<Component>> s_live = [];
    private Mounted? _root;
    private int _renders;
    // Environment adapter: the values that the parents set at the ComponentHost, the last native report
    // of the built-in values, and the values that the last Body read.
    private ImmutableDictionary<EnvironmentKey, object?> _inherited = EnvironmentChain.Empty;
    private Dictionary<string, string>? _nativeEnvironment;
    private readonly Dictionary<EnvironmentKey, object?> _reads = [];

    /// <summary>
    /// Builds the UI. The root element must have the same type and key on every render. If the root
    /// changes, the render is skipped and a MSUI_RENDER_ERROR line is written. Put variable content
    /// inside a stable root (for example a VStack or Scroll) instead.
    /// </summary>
    protected abstract Element Body();

    public MSUINode Root
    {
        get
        {
            if (_root is null)
                Render("mount");
            return _root!.Node;
        }
    }

    /// <summary>
    /// Reads an environment value at the place of this component (SwiftUI <c>@Environment(\.key)</c>).
    /// Call it in <see cref="Body"/>. When the value changes (a parent sets a different value, or the
    /// system changes a built-in value such as the color scheme), the component renders again, as a
    /// SwiftUI view that reads <c>@Environment</c> is redrawn. A value that this Body sets on its own
    /// root is not seen; set it on a child view or a parent instead, as in SwiftUI.
    /// </summary>
    /// <remarks>
    /// A built-in key (<see cref="EnvironmentValues"/>) reads the native SwiftUI value. On the first
    /// render it uses the nearest C# parent value or the system setting; the native value follows when the
    /// view appears, and a different value renders again. The root element of a component that reads a
    /// built-in key must be a view, not a <see cref="ComponentHost"/>.
    /// </remarks>
    protected T EnvironmentValue<T>(EnvironmentKey<T> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var value = Resolve(key);
        _reads[key] = value;
        return (T)value!;
    }

    /// <summary>
    /// The value of SwiftUI <c>@ScaledMetric(relativeTo:)</c>: <paramref name="value"/> scaled for the
    /// Dynamic Type size of this component, as the text style's font scales. Call it in <c>Body</c>, as
    /// Swift reads the property in <c>body</c>; the component renders again when the size changes.
    /// </summary>
    /// <example><c>var icon = ScaledMetric(24, TextStyle.Body);</c> is Swift <c>@ScaledMetric(relativeTo: .body) var icon = 24.0</c>.</example>
    protected double ScaledMetric(double value, TextStyle relativeTo = TextStyle.Body) =>
        NativeDefaults.Scale(value, relativeTo, EnvironmentValue(EnvironmentValues.DynamicTypeSize));

    // A built-in key reads the native report when there is one: SwiftUI can change the value between the C#
    // parent and this component (for example a view that sets the locale). The C# parent value is only the
    // first guess; a parent change reaches the native view and comes back in the next report.
    private object? Resolve(EnvironmentKey key) =>
        key.BuiltIn && _nativeEnvironment is not null && _nativeEnvironment.TryGetValue(key.Name, out var text)
            ? key.ParseNative(text)
            : _inherited.TryGetValue(key, out var value) ? value
            : key.DefaultObject;

    private bool ReadValuesChanged() => _reads.Any(read => !Equals(Resolve(read.Key), read.Value));

    internal void SetInherited(ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        if (ReferenceEquals(environment, _inherited))
            return;
        _inherited = environment;
        if (_root is not null && ReadValuesChanged())
            Render("environment");
    }

    private void OnEnvironmentReport(string report)
    {
        SwiftUIDiagnostics.CountEnvironmentReport(report);
        _nativeEnvironment = EnvironmentChain.ParseReport(report);
        if (ReadValuesChanged())
            Render("environment");
    }

    /// <summary>Changes state outside a native event (for example, after an async load) and renders.</summary>
    protected void SetState(Action change)
    {
        change();
        Render("state");
    }

    public void Render(string reason)
    {
        if (!NSThread.IsMain)
            throw new InvalidOperationException("Render must run on the main thread.");
        // The first render usually runs in Main, before the app run loop starts. Its autoreleased native
        // objects (new nodes, child arrays) would stay in the outer pool, which never drains, so removed
        // nodes would never be released. A pool per render releases them when the render ends.
        using var pool = new NSAutoreleasePool();
        var watch = Stopwatch.StartNew();
        var log = new RenderLog();
        _reads.Clear();
        var element = Body();
        // Every view root has the reader from the first render, so a read that starts in a later render
        // does not change the chain (and the SwiftUI identity below it), as a SwiftUI @Environment read
        // does not. A root of the same type every render (checked below) keeps this stable. The reader
        // draws nothing; with no reads, a report does not render.
        if (element is not ComponentHost)
            element = element.WithModifier(new EnvironmentReaderModifier(OnEnvironmentReport));
        if (_root is null)
        {
            _root = Mount(element, log, _inherited);
            lock (s_live)
                s_live.Add(new WeakReference<Component>(this));
        }
        else if (_root.Element.GetType() != element.GetType() || _root.Element.Key != element.Key)
        {
            // The host holds the root node, so it cannot be replaced. Keep the current tree and report
            // the error instead of throwing: a throw from a native event callback ends the app.
            Console.WriteLine(
                $"MSUI_RENDER_ERROR component={GetType().Name} reason={reason} error=RootChanged " +
                $"expected={_root.Element.GetType().Name}:{_root.Element.Key} actual={element.GetType().Name}:{element.Key} " +
                "fix=Return the same root element type and key from every Body(); change the children instead.");
            return;
        }
        else
        {
            Patch(_root, element, log, _inherited);
        }
        // A no-change event is not a SwiftUI body update. Preserve a picker's pending native
        // selection in that case; reread its binding when the app actually changes its view.
        if (log.Created.Count != 0 || log.Updated.Count != 0 || log.Restructured.Count != 0)
            _root.RefreshBindings();
        SwiftUIDiagnostics.CountRender();
        Console.WriteLine(
            $"MSUI_RENDER component={GetType().Name} reason={reason} n={++_renders} ms={watch.Elapsed.TotalMilliseconds:F2} " +
            $"created=[{string.Join(",", log.Created)}] updated=[{string.Join(",", log.Updated)}] children=[{string.Join(",", log.Restructured)}]");
        foreach (var line in log.Keyed)
            Console.WriteLine(line);
    }

    internal static void RenderAll(string reason)
    {
        Component[] live;
        lock (s_live)
        {
            s_live.RemoveAll(reference => !reference.TryGetTarget(out _));
            live = s_live.Select(reference => reference.TryGetTarget(out var component) ? component : null)
                .OfType<Component>().ToArray();
        }
        foreach (var component in live)
        {
            // A bad edit during Hot Reload must not end the app or stop the other components.
            try
            {
                component.Render(reason);
            }
            catch (Exception error)
            {
                Console.WriteLine($"MSUI_RENDER_ERROR component={component.GetType().Name} reason={reason} error={error}");
            }
        }
    }

    private Mounted Mount(Element element, RenderLog log, ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        var inner = EnvironmentChain.Below(environment, element.Modifiers);
        if (element is ComponentHost host)
            host.Component.SetInherited(inner);
        var node = element.CreateNode();
        // A ComponentHost returns the root that the component's own mount created (and counted),
        // or a new Group around it when the host has native modifiers.
        if (element is not ComponentHost host2 || host2.Wrapped)
            SwiftUIDiagnostics.CountNode();
        var mounted = new Mounted(this, element, node);
        element.Attach(node, mounted);
        element.Apply(node, null, []);
        ApplyModifiers(element, mounted, null, null, log, environment);
        log.Created.Add(element.Key);
        mounted.Children = element.ChildElements.Select(child => Mount(child, log, inner)).ToList();
        if (mounted.Children.Count > 0)
        {
            SwiftUIDiagnostics.CountStructure(mounted.Children.Count);
            if (!element.SetChildren(node, mounted.Children.Select(child => child.Node).ToArray()))
                throw new InvalidOperationException($"Could not set the children of {element.Key}.");
        }
        if (element.DestinationElement is { } destination)
        {
            mounted.Destination = Mount(destination, log, inner);
            SwiftUIDiagnostics.CountStructure(1);
            element.SetDestination(node, mounted.Destination.Node);
        }
        if (element.LabelElements is { Length: > 0 } label)
        {
            // ReuseKeyed rejects duplicate keys before SwiftUI ForEach gets them, as on a patch.
            mounted.Label = ReuseKeyed(element, [], label, log, inner);
            SwiftUIDiagnostics.CountStructure(mounted.Label.Count);
            element.SetLabel(node, mounted.Label.Select(view => view.Node).ToArray());
        }
        if (element.PathElements is { } path)
        {
            mounted.Path = path.Select(page => Mount(page, log, inner)).ToList();
            SwiftUIDiagnostics.CountStructure(mounted.Path.Count);
            if (!element.SetPath(node, mounted.Path.Select(page => page.Node).ToArray()))
                throw new InvalidOperationException($"Could not set the path of {element.Key}.");
        }
        return mounted;
    }

    /// <summary>
    /// Sends the modifier chain when it differs from the previous element. Modifiers are value records,
    /// so equal arguments in the same order send nothing.
    /// </summary>
    private void ApplyModifiers(Element element, Mounted mounted, Element? previous, List<string>? changed, RenderLog log,
        ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        var modifiers = element.Modifiers;
        var slotsChanged = PatchSlots(element, mounted, previous, log, environment);
        // C#-only modifiers (app environment values) are not sent; the chain index stays the C# index.
        // The native callbacks find their modifier by that index, so a changed index sends the chain again.
        static IEnumerable<(Modifier, int)> Native(IReadOnlyList<Modifier> chain) =>
            chain.Select((modifier, index) => (modifier, index)).Where(pair => pair.modifier.IsNative);
        if (!slotsChanged && (previous is null ? !modifiers.Any(modifier => modifier.IsNative)
                : Native(modifiers).SequenceEqual(Native(previous.Modifiers))))
            return;
        var native = modifiers.Select((modifier, index) => (modifier, index)).Where(pair => pair.modifier.IsNative)
            .Select(pair =>
            {
                MSUINode[] slot = mounted.Slots.TryGetValue(pair.index, out var nodes) ? nodes.Select(child => child.Node).ToArray() : [];
                // An unchanged modifier at the same index already gave its diagnostic lines.
                var unchanged = previous is not null && pair.index < previous.Modifiers.Count
                    && Equals(previous.Modifiers[pair.index], pair.modifier);
                MSUIModifier made;
                using (SwiftUIDiagnostics.Property(element.Key, unchanged))
                    made = pair.modifier.ToNative(new ModifierTarget(mounted, pair.index, slot));
                using (SwiftUIDiagnostics.Property(element.Key, quiet: true))
                    SwiftUIDiagnostics.CountModifierCall(pair.modifier, slot.Length);
                return made;
            }).ToArray();
        SwiftUIDiagnostics.CountModifiers(native.Length);
        if (!element.SetModifiers(mounted.Node, native))
        {
            Console.WriteLine($"MSUI_MODIFIER_ERROR key={element.Key} error=Unsupported " +
                $"fix={element.GetType().Name} does not take modifiers.");
            return;
        }
        changed?.Add("modifiers");
    }

    /// <summary>
    /// Mounts or patches the view content of each modifier that takes a view builder (for example
    /// SwipeActions). Content at the same chain index, with the same modifier type, keeps its nodes by
    /// key, as children do. Returns true when a slot has different native nodes, so the chain is sent again.
    /// </summary>
    private bool PatchSlots(Element element, Mounted mounted, Element? previous, RenderLog log,
        ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        var modifiers = element.Modifiers;
        var changed = false;
        var slots = new Dictionary<int, List<Mounted>>();
        for (var index = 0; index < modifiers.Count; index++)
        {
            if (modifiers[index].SlotElements is not { } content)
                continue;
            var current = previous is not null && index < previous.Modifiers.Count
                && previous.Modifiers[index].GetType() == modifiers[index].GetType()
                && mounted.Slots.TryGetValue(index, out var kept) ? kept : [];
            // The content is inside the modifiers after it in the chain, so only their values apply.
            var next = ReuseKeyed(element, current, content, log, EnvironmentChain.Below(environment, modifiers, index));
            changed |= !next.Select(child => child.Node).SequenceEqual(current.Select(child => child.Node));
            slots[index] = next;
        }
        changed |= slots.Count != mounted.Slots.Count;
        mounted.Slots = slots;
        return changed;
    }

    private void Patch(Mounted mounted, Element element, RenderLog log, ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        var inner = EnvironmentChain.Below(environment, element.Modifiers);
        if (element is ComponentHost host)
            host.Component.SetInherited(inner);
        var changed = new List<string>();
        element.Apply(mounted.Node, mounted.Element, changed);
        ApplyModifiers(element, mounted, mounted.Element, changed, log, environment);
        log.Updated.AddRange(changed.Select(name => $"{element.Key}.{name}"));
        mounted.Element = element;

        var next = ReuseKeyed(element, mounted.Children, element.ChildElements, log, inner);
        if (!next.Select(child => child.Node).SequenceEqual(mounted.Children.Select(child => child.Node)))
        {
            // One native assignment applies all inserts, deletes, and moves. Kept children are the same
            // native objects, and SwiftUI's ForEach(id: \.key) keeps their view identity.
            SwiftUIDiagnostics.CountStructure(next.Count);
            if (!element.SetChildren(mounted.Node, next.Select(child => child.Node).ToArray()))
                throw new InvalidOperationException($"Could not set the children of {element.Key}.");
            log.Restructured.Add(element.Key);
            log.Keyed.Add(KeyedDiff.Describe(element.Key, mounted.Children, next));
        }
        mounted.Children = next;

        var destination = element.DestinationElement is { } target ? Reuse(mounted.Destination, target, log, inner) : null;
        // A swipe-dismiss clears the native destination before C# decides. If C# still presents the
        // same node (no handler, or a rejected dismiss), put it back, as SetPath does for Back.
        if (!ReferenceEquals(destination?.Node, mounted.Destination?.Node)
            || element.GetDestinationHandle(mounted.Node) != (destination?.Node.Handle ?? IntPtr.Zero))
        {
            SwiftUIDiagnostics.CountStructure(1);
            element.SetDestination(mounted.Node, destination?.Node);
            log.Restructured.Add(element.Key + ".destination");
        }
        mounted.Destination = destination;

        if (element.LabelElements is { } label)
        {
            var views = ReuseKeyed(element, mounted.Label, label, log, inner);
            if (!views.Select(view => view.Node).SequenceEqual(mounted.Label.Select(view => view.Node)))
            {
                SwiftUIDiagnostics.CountStructure(views.Count);
                element.SetLabel(mounted.Node, views.Select(view => view.Node).ToArray());
                log.Restructured.Add(element.Key + ".label");
            }
            mounted.Label = views;
        }

        if (element.PathElements is { } path)
        {
            var pages = ReuseKeyed(element, mounted.Path, path, log, inner);
            // Sent on every render: the native stack pops before C# decides, so a rejected Back
            // (the same path) must put the page back. The native side skips an unchanged path.
            SwiftUIDiagnostics.CountStructure(pages.Count);
            if (!element.SetPath(mounted.Node, pages.Select(page => page.Node).ToArray()))
                throw new InvalidOperationException($"Could not set the path of {element.Key}.");
            if (!pages.Select(page => page.Node).SequenceEqual(mounted.Path.Select(page => page.Node)))
            {
                log.Restructured.Add(element.Key + ".path");
                log.Keyed.Add(KeyedDiff.Describe(element.Key + ".path", mounted.Path, pages));
            }
            mounted.Path = pages;
        }
    }

    private List<Mounted> ReuseKeyed(Element parent, List<Mounted> current, Element[] elements, RenderLog log,
        ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        var previous = current.ToDictionary(child => child.Element.Key);
        var next = new List<Mounted>();
        var keys = new HashSet<string>();
        foreach (var child in elements)
        {
            if (!keys.Add(child.Key))
                throw new InvalidOperationException($"Duplicate key {child.Key} in {parent.Key}.");
            next.Add(Reuse(previous.GetValueOrDefault(child.Key), child, log, environment));
        }
        return next;
    }

    // Identity is key plus element type. A different type or key is a new native node.
    private Mounted Reuse(Mounted? existing, Element element, RenderLog log, ImmutableDictionary<EnvironmentKey, object?> environment)
    {
        if (existing is null || existing.Element.GetType() != element.GetType()
            || existing.Element.Key != element.Key || !element.CanPatch(existing.Element))
            return Mount(element, log, environment);
        Patch(existing, element, log, environment);
        return existing;
    }

    private sealed class RenderLog
    {
        public List<string> Created { get; } = [];
        public List<string> Updated { get; } = [];
        public List<string> Restructured { get; } = [];
        public List<string> Keyed { get; } = [];
    }
}

/// <summary>Re-renders live components after a Hot Reload delta. Component fields keep their values.</summary>
internal static class SwiftUIHotReload
{
    public static void ClearCache(Type[]? types) { }

    public static void UpdateApplication(Type[]? types)
    {
        Console.WriteLine($"MSUI_HOTRELOAD at={DateTime.Now:HH:mm:ss.fff} types=[{string.Join(",", types?.Select(type => type.Name) ?? [])}]");
        DispatchQueue.MainQueue.DispatchAsync(() => Component.RenderAll("hotreload"));
    }
}

/// <summary>Describes a keyed child change as inserts, removals, and moves, with native handles.</summary>
internal static class KeyedDiff
{
    internal static string Describe(string parent, IReadOnlyList<Mounted> before, IReadOnlyList<Mounted> after)
    {
        var (inserted, removed, moved, kept) = Compute(
            before.Select(child => child.Element.Key).ToList(), after.Select(child => child.Element.Key).ToList());
        var nodes = before.Concat(after).GroupBy(child => child.Element.Key)
            .ToDictionary(group => group.Key, group => group.Last().Node);
        string Format(IEnumerable<string> keys) =>
            string.Join(",", keys.Select(key => $"{key}@{nodes[key].Handle.Handle:x}"));
        var sameNative = kept.All(key =>
            ReferenceEquals(before.First(child => child.Element.Key == key).Node, after.First(child => child.Element.Key == key).Node));
        return $"MSUI_KEYED parent={parent} inserted=[{Format(inserted)}] removed=[{Format(removed)}] " +
            $"moved=[{Format(moved)}] kept={kept.Count} keptSameNative={sameNative} kept=[{Format(kept)}]";
    }

    // Moves are the kept keys outside the longest run that is already in order (longest increasing subsequence).
    internal static (List<string> Inserted, List<string> Removed, List<string> Moved, List<string> Kept) Compute(
        IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        var oldIndex = before.Select((key, index) => (key, index)).ToDictionary(pair => pair.key, pair => pair.index);
        var afterSet = after.ToHashSet();
        var inserted = after.Where(key => !oldIndex.ContainsKey(key)).ToList();
        var removed = before.Where(key => !afterSet.Contains(key)).ToList();
        var kept = after.Where(oldIndex.ContainsKey).ToList();
        var sequence = kept.Select(key => oldIndex[key]).ToArray();
        var stable = new HashSet<int>();
        var tails = new List<int>();
        var previous = new int[sequence.Length];
        for (var i = 0; i < sequence.Length; i++)
        {
            int low = 0, high = tails.Count;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (sequence[tails[middle]] < sequence[i])
                    low = middle + 1;
                else
                    high = middle;
            }
            previous[i] = low > 0 ? tails[low - 1] : -1;
            if (low == tails.Count)
                tails.Add(i);
            else
                tails[low] = i;
        }
        for (var i = tails.Count > 0 ? tails[^1] : -1; i >= 0; i = previous[i])
            stable.Add(i);
        var moved = kept.Where((_, index) => !stable.Contains(index)).ToList();
        return (inserted, removed, moved, kept);
    }
}
