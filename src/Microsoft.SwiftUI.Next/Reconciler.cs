using System.Diagnostics;
using System.Reflection.Metadata;
using CoreFoundation;
using Foundation;
using Microsoft.SwiftUI.Next.Native;

[assembly: MetadataUpdateHandler(typeof(Microsoft.SwiftUI.Next.Elements.NextHotReload))]

namespace Microsoft.SwiftUI.Next.Elements;

/// <summary>An immutable description of one native node. A new tree is built on each render.</summary>
public abstract class Element
{
    protected Element(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        Key = key;
    }

    public string Key { get; }

    internal virtual Element[] ChildElements => [];
    internal virtual Element? DestinationElement => null;
    internal abstract NXTNode CreateNode();
    internal virtual void Attach(NXTNode node, Mounted mounted) { }
    internal abstract void Apply(NXTNode node, Element? previous, List<string> changed);
    internal virtual bool SetChildren(NXTNode node, NXTNode[] children) => false;
    internal virtual void SetDestination(NXTNode node, NXTNode? destination) { }
}

/// <summary>A live native node and the element that last described it.</summary>
internal sealed class Mounted
{
    internal Mounted(Component owner, Element element, NXTNode node)
    {
        Owner = owner;
        Element = element;
        Node = node;
    }

    internal Component Owner { get; }
    internal Element Element { get; set; }
    internal NXTNode Node { get; }
    internal List<Mounted> Children { get; set; } = [];
    internal Mounted? Destination { get; set; }

    // Native callbacks are attached once per node and always run the current element's handler.
    internal void Invoke(Action handler)
    {
        handler();
        Owner.Render("event");
    }
}

/// <summary>A screen whose state lives in C# fields and whose UI comes from <see cref="Body"/>.</summary>
public abstract class Component
{
    private static readonly List<WeakReference<Component>> s_live = [];
    private Mounted? _root;
    private int _renders;

    protected abstract Element Body();

    public NXTNode Root
    {
        get
        {
            if (_root is null)
                Render("mount");
            return _root!.Node;
        }
    }

    public void Render(string reason)
    {
        if (!NSThread.IsMain)
            throw new InvalidOperationException("Render must run on the main thread.");
        var watch = Stopwatch.StartNew();
        var log = new RenderLog();
        var element = Body();
        if (_root is null)
        {
            _root = Mount(element, log);
            lock (s_live)
                s_live.Add(new WeakReference<Component>(this));
        }
        else if (_root.Element.GetType() != element.GetType() || _root.Element.Key != element.Key)
        {
            throw new InvalidOperationException($"The root of {GetType().Name} must keep key {_root.Element.Key}.");
        }
        else
        {
            Patch(_root, element, log);
        }
        Console.WriteLine(
            $"NEXT_RENDER component={GetType().Name} reason={reason} n={++_renders} ms={watch.Elapsed.TotalMilliseconds:F2} " +
            $"created=[{string.Join(",", log.Created)}] updated=[{string.Join(",", log.Updated)}] children=[{string.Join(",", log.Restructured)}]");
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
            component.Render(reason);
    }

    private Mounted Mount(Element element, RenderLog log)
    {
        var node = element.CreateNode();
        var mounted = new Mounted(this, element, node);
        element.Attach(node, mounted);
        element.Apply(node, null, []);
        log.Created.Add(element.Key);
        mounted.Children = element.ChildElements.Select(child => Mount(child, log)).ToList();
        if (mounted.Children.Count > 0 && !element.SetChildren(node, mounted.Children.Select(child => child.Node).ToArray()))
            throw new InvalidOperationException($"Could not set the children of {element.Key}.");
        if (element.DestinationElement is { } destination)
        {
            mounted.Destination = Mount(destination, log);
            element.SetDestination(node, mounted.Destination.Node);
        }
        return mounted;
    }

    private void Patch(Mounted mounted, Element element, RenderLog log)
    {
        var changed = new List<string>();
        element.Apply(mounted.Node, mounted.Element, changed);
        log.Updated.AddRange(changed.Select(name => $"{element.Key}.{name}"));
        mounted.Element = element;

        var previous = mounted.Children.ToDictionary(child => child.Element.Key);
        var next = new List<Mounted>();
        var keys = new HashSet<string>();
        foreach (var child in element.ChildElements)
        {
            if (!keys.Add(child.Key))
                throw new InvalidOperationException($"Duplicate key {child.Key} in {element.Key}.");
            next.Add(Reuse(previous.GetValueOrDefault(child.Key), child, log));
        }
        if (!next.Select(child => child.Node).SequenceEqual(mounted.Children.Select(child => child.Node)))
        {
            if (!element.SetChildren(mounted.Node, next.Select(child => child.Node).ToArray()))
                throw new InvalidOperationException($"Could not set the children of {element.Key}.");
            log.Restructured.Add(element.Key);
        }
        mounted.Children = next;

        var destination = element.DestinationElement is { } target ? Reuse(mounted.Destination, target, log) : null;
        if (!ReferenceEquals(destination?.Node, mounted.Destination?.Node))
        {
            element.SetDestination(mounted.Node, destination?.Node);
            log.Restructured.Add(element.Key + ".destination");
        }
        mounted.Destination = destination;
    }

    // Identity is key plus element type. A different type with the same key is a new native node.
    private Mounted Reuse(Mounted? existing, Element element, RenderLog log)
    {
        if (existing is null || existing.Element.GetType() != element.GetType())
            return Mount(element, log);
        Patch(existing, element, log);
        return existing;
    }

    private sealed class RenderLog
    {
        public List<string> Created { get; } = [];
        public List<string> Updated { get; } = [];
        public List<string> Restructured { get; } = [];
    }
}

/// <summary>Re-renders live components after a Hot Reload delta. Component fields keep their values.</summary>
internal static class NextHotReload
{
    public static void ClearCache(Type[]? types) { }

    public static void UpdateApplication(Type[]? types)
    {
        Console.WriteLine($"NEXT_HOTRELOAD at={DateTime.Now:HH:mm:ss.fff} types=[{string.Join(",", types?.Select(type => type.Name) ?? [])}]");
        DispatchQueue.MainQueue.DispatchAsync(() => Component.RenderAll("hotreload"));
    }
}
