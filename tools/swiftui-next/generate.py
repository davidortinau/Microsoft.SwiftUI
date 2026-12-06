#!/usr/bin/env python3
"""Generate the first SwiftUI Next bindings from the view schema."""

import argparse
import json
import re
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
IDENTIFIER = re.compile(r"^[A-Za-z][A-Za-z0-9]*$")
OUTPUTS = {
    "swift": "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift",
    "binding": "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs",
    "facade": "src/Microsoft.SwiftUI.Next/NextUI.g.cs",
    "elements": "src/Microsoft.SwiftUI.Next/Elements.g.cs",
}
PRIMITIVES = {"string": ("String", "string"), "double": ("Double", "double"), "bool": ("Bool", "bool"), "data": ("Data", "NSData")}



def doc_comment(prop: dict) -> list[str]:
    """An optional schema "doc" becomes the C# XML summary of the element property."""
    doc = prop.get("doc")
    if not doc:
        return []
    text = " ".join(doc if isinstance(doc, list) else [doc])
    text = text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    words, rows, row = text.split(), [], ""
    for word in words:
        if row and len(row) + 1 + len(word) > 96:
            rows.append(row)
            row = word
        else:
            row = f"{row} {word}" if row else word
    rows.append(row)
    return ["    /// <summary>"] + [f"    /// {r}" for r in rows] + ["    /// </summary>"]

def source_text(value):
    if isinstance(value, str):
        return value
    if isinstance(value, list) and all(isinstance(line, str) for line in value):
        return "\n".join(value)
    raise ValueError("Swift source must be a string or an array of lines")


def load_schema(path):
    schema = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(schema, dict) or schema.get("version") != 1 or not isinstance(schema.get("views"), list):
        raise ValueError("Expected schema version 1 and a views array")
    records = schema.get("records", [])
    if not isinstance(records, list):
        raise ValueError("records must be an array")
    expand_property_groups(schema)
    record_names = {record.get("name") for record in records if isinstance(record, dict)}
    names = set()
    for view in records + schema["views"]:
        if not isinstance(view, dict):
            raise ValueError("Each view must be an object")
        name = view.get("name")
        if not isinstance(name, str) or not IDENTIFIER.fullmatch(name) or not name[0].isupper():
            raise ValueError(f"Invalid view name: {name!r}")
        if name in names:
            raise ValueError(f"Duplicate view: {name}")
        names.add(name)
        if view in schema["views"] and not source_text(view.get("body")).strip():
            raise ValueError(f"{name} requires a SwiftUI body")
        for field in ("members",):
            if field in view:
                source_text(view[field])
        imports = view.get("imports", [])
        if not isinstance(imports, list) or any(
                not isinstance(item, str) or not IDENTIFIER.fullmatch(item) for item in imports):
            raise ValueError(f"{name}.imports must contain module names")
        for flag in ("children", "action", "destination", "path", "managed"):
            if flag in view and not isinstance(view[flag], bool):
                raise ValueError(f"{name}.{flag} must be a boolean")
        properties = view.get("properties", [])
        if not isinstance(properties, list):
            raise ValueError(f"{name}.properties must be an array")
        property_names = {"key", "children", "action", "destination", "path"}
        events = view.get("events", [])
        if not isinstance(events, list):
            raise ValueError(f"{name}.events must be an array")
        for event in events:
            if (not isinstance(event, dict) or not isinstance(event.get("name"), str)
                    or not IDENTIFIER.fullmatch(event["name"]) or not event["name"][0].islower()
                    or event["name"] in property_names
                    or event.get("type") not in set(PRIMITIVES) | record_names):
                raise ValueError(f"Invalid event in {name}")
            property_names.add(event["name"])
        for prop in properties:
            if not isinstance(prop, dict):
                raise ValueError(f"{name} properties must be objects")
            prop_name = prop.get("name")
            if (not isinstance(prop_name, str) or not IDENTIFIER.fullmatch(prop_name)
                    or not prop_name[0].islower()
                    or prop_name in {"key", "children", "action", "destination", "path"}
                    or prop_name in property_names):
                raise ValueError(f"Invalid or duplicate property in {name}: {prop_name!r}")
            property_names.add(prop_name)
            kind = prop.get("type")
            default = prop.get("default")
            valid = (kind == "string" and isinstance(default, str)
                     or kind == "double" and type(default) in (float, int)
                     or kind == "bool" and isinstance(default, bool)
                     or kind == "data" and default is None and (view not in records or view.get("managed"))
                     or isinstance(kind, str) and kind.endswith("[]")
                     and kind[:-2] in record_names and default == [])
            if not valid:
                raise ValueError(f"{name}.{prop_name} has an invalid type or default")
    # Each view also makes a Swift struct NXT<name>View, so a view named <name>View would collide with it.
    view_names = {view["name"] for view in schema["views"]}
    for name in sorted(view_names):
        if name + "View" in view_names:
            raise ValueError(f"View name collision: NXT{name}View is both the {name} view struct and a view class")
    # NextDefaults joins the type and property names, so Map.pinTitle and MapPin.title would both be MapPinTitle.
    defaults = {}
    for view in records + schema["views"]:
        for prop in view.get("properties", []):
            owner = f"{view['name']}.{prop['name']}"
            default_name = view["name"] + pascal(prop["name"])
            if default_name in defaults:
                raise ValueError(f"NextDefaults name collision: {default_name} ({defaults[default_name]} and {owner})")
            defaults[default_name] = owner
    return schema


def expand_property_groups(schema):
    """A view lists property groups in "groups". Each group adds its properties to the view, and its
    optional Swift "protocol" is added to the model class, so runtime helpers can read every view in
    the group the same way. The usual property checks then apply to the expanded list."""
    groups = schema.get("propertyGroups", {})
    if not isinstance(groups, dict):
        raise ValueError("propertyGroups must be an object")
    for group_name, group in groups.items():
        if (not isinstance(group, dict) or not isinstance(group.get("properties"), list)
                or not isinstance(group.get("events", []), list)
                or not isinstance(group.get("protocol", ""), str)
                or group.get("protocol") and not IDENTIFIER.fullmatch(group["protocol"])
                or not isinstance(group.get("allViews", False), bool)
                or not isinstance(group.get("modifier", ""), str)
                or group.get("modifier") and not (IDENTIFIER.fullmatch(group["modifier"]) and group.get("protocol"))):
            raise ValueError(f"Invalid property group: {group_name!r}")
    # An "allViews" group applies to every view. Its "modifier" wraps each view in nextRender, so the
    # group behavior (for example accessibility or swipe actions) does not repeat in each view body.
    common = [name for name, group in groups.items() if group.get("allViews")]
    for view in schema["views"]:
        if not isinstance(view, dict):
            continue
        names = view.get("groups", [])
        if not isinstance(names, list) or len(set(map(str, names))) != len(names):
            raise ValueError(f"{view.get('name')}.groups must be a list of distinct group names")
        if any(name in common for name in names):
            raise ValueError(f"{view.get('name')} lists an allViews group")
        protocols, modifiers = [], []
        for group_name in common + names:
            if group_name not in groups:
                raise ValueError(f"{view.get('name')} uses an unknown property group: {group_name!r}")
            group = groups[group_name]
            view["properties"] = view.get("properties", []) + [dict(prop) for prop in group["properties"]]
            if group.get("events"):
                view["events"] = view.get("events", []) + [dict(event) for event in group["events"]]
            if group.get("protocol"):
                protocols.append(group["protocol"])
            if group.get("modifier"):
                modifiers.append(group["modifier"])
        view["protocols"] = protocols
        view["modifiers"] = modifiers


def type_name(kind, language):
    if kind in PRIMITIVES:
        return PRIMITIVES[kind][0 if language == "swift" else 1]
    if kind.endswith("[]"):
        element = "NXT" + kind[:-2]
        return f"[{element}]" if language == "swift" else element + "[]"
    return "NXT" + kind


def swift_string(value):
    escapes = {"\\": "\\\\", '"': '\\"', "\n": "\\n", "\r": "\\r", "\t": "\\t"}
    return '"' + "".join(
        escapes.get(char, f"\\u{{{ord(char):x}}}" if ord(char) < 32 or ord(char) == 127 else char)
        for char in value
    ) + '"'


def swift_source(views, records):
    lines = [
        "// Generated by tools/swiftui-next/generate.py. Do not edit.",
        "import Foundation",
        "import Observation",
        "import SwiftUI",
        "",
    ]
    lines += [f"import {module}" for module in sorted({
        module for view in views for module in view.get("imports", [])
    })]
    lines.append("")
    for view in records + views:
        name = view["name"]
        base = "NSObject" if view in records else "NXTNode"
        conformances = "".join(", " + protocol for protocol in view.get("protocols", []))
        lines += [f"@objc(NXT{name})", "@Observable", f"public final class NXT{name}: {base}{conformances} {{"]
        for prop in view.get("properties", []):
            default = (swift_string(prop["default"]) if prop["type"] == "string"
                       else "Data()" if prop["type"] == "data" else json.dumps(prop["default"]))
            lines.append(f'    @objc public var {prop["name"]}: {type_name(prop["type"], "swift")} = {default}')
        for event in view.get("events", []):
            event_name = event["name"]
            setter = event_name[0].upper() + event_name[1:]
            kind = type_name(event["type"], "swift")
            lines += [
                f"    @ObservationIgnored var {event_name}: (({kind}) -> Void)?",
                f"    @objc(set{setter}:)",
                f"    public func set{setter}(_ handler: @escaping ({kind}) -> Void) {{",
                f"        self.{event_name} = handler",
                "    }",
            ]
        if view.get("children"):
            lines += [
                "    public private(set) var children: [NXTNode] = []",
                "",
                "    @objc(addChild:)",
                "    public func addChild(_ child: NXTNode) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("SwiftUI Next: addChild must run on the main thread")',
                "            return false",
                "        }",
                "        guard child !== self, !children.contains(where: { $0.key == child.key }) else {",
                '            NSLog("SwiftUI Next: invalid or duplicate child key %@", child.key)',
                "            return false",
                "        }",
                "        children.append(child)",
                "        return true",
                "    }",
                "",
                "    @objc(setChildren:)",
                "    public func setChildren(_ newChildren: [NXTNode]) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("SwiftUI Next: setChildren must run on the main thread")',
                "            return false",
                "        }",
                "        guard !newChildren.contains(where: { $0 === self }),",
                "              Set(newChildren.map(\\.key)).count == newChildren.count else {",
                '            NSLog("SwiftUI Next: invalid or duplicate child keys in %@", key)',
                "            return false",
                "        }",
                "        children = newChildren",
                "        return true",
                "    }",
                "",
                "    @objc(clearChildren)",
                "    public func clearChildren() -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("SwiftUI Next: clearChildren must run on the main thread")',
                "            return false",
                "        }",
                "        children.removeAll()",
                "        return true",
                "    }",
            ]
        if view.get("action"):
            lines += [
                "    @ObservationIgnored var action: (() -> Void)?",
                "",
                "    @objc(setAction:)",
                "    public func setAction(_ action: @escaping () -> Void) {",
                "        self.action = action",
                "    }",
            ]
        if view.get("destination"):
            lines.append("    @objc public var destination: NXTNode?")
        if view.get("path"):
            lines += [
                "    public private(set) var path: [NXTNode] = []",
                "",
                "    // C# sets the path after each render. The same nodes are not assigned again, so",
                "    // SwiftUI sees a change only when a page is pushed, popped, or put back.",
                "    @objc(setPath:)",
                "    public func setPath(_ nodes: [NXTNode]) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("SwiftUI Next: setPath must run on the main thread")',
                "            return false",
                "        }",
                "        guard !nodes.contains(where: { $0 === self }),",
                "              Set(nodes.map(\\.key)).count == nodes.count else {",
                '            NSLog("SwiftUI Next: invalid or duplicate path keys in %@", key)',
                "            return false",
                "        }",
                "        if nodes.count != path.count || zip(nodes, path).contains(where: { $0 !== $1 }) {",
                "            path = nodes",
                "        }",
                "        return true",
                "    }",
                "",
                "    func popPath(to count: Int) {",
                "        if count < path.count {",
                "            path = Array(path.prefix(max(0, count)))",
                "        }",
                "    }",
            ]
        if view in records:
            lines += ["}", ""]
            continue
        lines += [
            "}",
            "",
            f"private struct NXT{name}View: View {{",
            f"    let model: NXT{name}",
        ]
        lines.extend("    " + line for line in source_text(view.get("members", "")).splitlines())
        lines.append("    var body: some View {")
        lines.extend("        " + line for line in source_text(view["body"]).splitlines())
        lines += ["    }", "}", ""]
    lines += ["@objc(NXTFactory)", "public final class NXTFactory: NSObject {"]
    for record in records:
        name = record["name"]
        method = name[0].lower() + name[1:]
        lines += [
            f"    @objc({method})",
            f"    public static func {method}() -> NXT{name} {{ NXT{name}() }}",
        ]
    for view in views:
        name = view["name"]
        method = name[0].lower() + name[1:]
        lines += [
            f"    @objc({method}WithKey:)",
            f"    public static func {method}(key: String) -> NXT{name} {{",
            f"        NXT{name}(key: key)",
            "    }",
        ]
    lines += ["}", "", "@MainActor", "func nextRender(_ node: NXTNode) -> AnyView {", "    switch node {"]
    for view in views:
        name = view["name"]
        wrap = "".join(f".{modifier}(model)" for modifier in view.get("modifiers", []))
        lines.append(f"    case let model as NXT{name}: return AnyView(NXT{name}View(model: model){wrap})")
    lines += [
        "    default:",
        '        NSLog("SwiftUI Next: unsupported node type %@", String(describing: type(of: node)))',
        '        return AnyView(Text("Unsupported SwiftUI Next node").foregroundStyle(.red))',
        "    }",
        "}",
        "",
    ]
    return "\n".join(lines)


def binding_source(views, records):
    lines = [
        "// Generated by tools/swiftui-next/generate.py. Do not edit.",
        "using System;",
        "using Foundation;",
        "using ObjCRuntime;",
        "",
        "namespace Microsoft.SwiftUI.Next.Native;",
        "",
        "[BaseType(typeof(NSObject))]",
        "[DisableDefaultCtor]",
        "interface NXTNode",
        "{",
        '    [Export("key")]',
        "    string Key { get; }",
        "}",
        "",
    ]
    for view in records + views:
        name = view["name"]
        base = "NSObject" if view in records else "NXTNode"
        lines += [f"[BaseType(typeof({base}))]", "[DisableDefaultCtor]", f"interface NXT{name}", "{"]
        for prop in view.get("properties", []):
            prop_name = prop["name"]
            lines += [f'    [Export("{prop_name}")]', f'    {type_name(prop["type"], "csharp")} {prop_name[0].upper() + prop_name[1:]} {{ get; set; }}', ""]
        for event in view.get("events", []):
            setter = event["name"][0].upper() + event["name"][1:]
            lines += [
                f'    [Export("set{setter}:")]',
                f'    void Set{setter}(Action<{type_name(event["type"], "csharp")}> handler);',
                "",
            ]
        if view.get("children"):
            lines += [
                '    [Export("addChild:")]',
                "    bool AddChild(NXTNode child);",
                "",
                '    [Export("setChildren:")]',
                "    bool SetChildren(NXTNode[] children);",
                "",
                '    [Export("clearChildren")]',
                "    bool ClearChildren();",
                "",
            ]
        if view.get("action"):
            lines += ['    [Export("setAction:")]', "    void SetAction(Action action);", ""]
        if view.get("destination"):
            lines += ['    [NullAllowed, Export("destination", ArgumentSemantic.Strong)]', "    NXTNode Destination { get; set; }", ""]
        if view.get("path"):
            lines += ['    [Export("setPath:")]', "    bool SetPath(NXTNode[] path);", ""]
        lines += ["}", ""]
    lines += ["[BaseType(typeof(NSObject))]", "interface NXTFactory", "{"]
    for record in records:
        name = record["name"]
        method = name[0].lower() + name[1:]
        lines += [f'    [Static, Export("{method}")]', f"    NXT{name} {name}();", ""]
    for view in views:
        name = view["name"]
        method = name[0].lower() + name[1:]
        lines += [f'    [Static, Export("{method}WithKey:")]', f"    NXT{name} {name}(string key);", ""]
    lines += [
        "}",
        "",
        "[BaseType(typeof(NSObject))]",
        "interface NXTApplication",
        "{",
        '    [Static, Export("runWithRoot:scenePhaseChanged:")]',
        "    void Run(NXTNode root, [NullAllowed] Action<string> scenePhaseChanged);",
        "}",
        "",
    ]
    return "\n".join(lines)


def facade_source(views, records):
    lines = [
        "// Generated by tools/swiftui-next/generate.py. Do not edit.",
        "using Microsoft.SwiftUI.Next.Native;",
        "",
        "namespace Microsoft.SwiftUI.Next;",
        "",
        "public static class NextUI",
        "{",
    ]
    for view in records + views:
        name = view["name"]
        props = view.get("properties", [])
        parameters = ([] if view in records else ["string key"]) + [
            f'{type_name(prop["type"], "csharp")} {prop["name"]}' for prop in props]
        if view.get("children"):
            parameters.append("params NXTNode[] children")
        lines += [
            f'    public static NXT{name} {name}({", ".join(parameters)})',
            "    {",
        ]
        if view not in records:
            lines.append("        ArgumentException.ThrowIfNullOrWhiteSpace(key);")
        for prop in props:
            if prop["type"] not in ("double", "bool"):
                lines.append(f'        ArgumentNullException.ThrowIfNull({prop["name"]});')
        lines.append(f'        var node = NXTFactory.{name}({"" if view in records else "key"});')
        for prop in props:
            prop_name = prop["name"]
            lines.append(f"        node.{prop_name[0].upper() + prop_name[1:]} = {prop_name};")
        if view.get("children"):
            lines += [
                "        ArgumentNullException.ThrowIfNull(children);",
                "        foreach (var child in children)",
                "        {",
                "            ArgumentNullException.ThrowIfNull(child);",
                "            if (!node.AddChild(child))",
                '                throw new InvalidOperationException($"Could not add child {child.Key} to {key}.");',
                "        }",
            ]
        lines += ["        return node;", "    }", ""]
    lines += ["}", ""]
    return "\n".join(lines)


def pascal(name):
    return name[0].upper() + name[1:]


def csharp_default(prop):
    if prop["type"] == "string":
        return json.dumps(prop["default"])
    if prop["type"] == "double":
        return repr(float(prop["default"]))
    if prop["type"] == "bool":
        return "true" if prop["default"] else "false"
    if prop["type"] == "data":
        return "System.Array.Empty<byte>()"
    return f'System.Array.Empty<{prop["type"][:-2]}>()'


def element_type(kind):
    if kind == "data":
        return "byte[]"
    if kind in PRIMITIVES:
        return PRIMITIVES[kind][1]
    return kind[:-2] + "[]"


def elements_source(views, records):
    """Managed elements for the reconciler. Defaults are static getters, so a changed default is a method-body edit."""
    lines = [
        "// Generated by tools/swiftui-next/generate.py. Do not edit.",
        "#nullable enable",
        "using System.Collections.Generic;",
        "using System.Linq;",
        "using Foundation;",
        "using Microsoft.SwiftUI.Next.Native;",
        "",
        "namespace Microsoft.SwiftUI.Next.Elements;",
        "",
        "public static class NextDefaults",
        "{",
    ]
    for view in records + views:
        for prop in view.get("properties", []):
            lines.append(f'    public static {element_type(prop["type"])} {view["name"]}{pascal(prop["name"])} => {csharp_default(prop)};')
    lines += ["}", ""]
    managed = {record["name"] for record in records if record.get("managed")}
    for record in records:
        name = record["name"]
        lines += [f"public sealed record {name}", "{"]
        for prop in record.get("properties", []):
            lines += doc_comment(prop)
            lines.append(f'    public {element_type(prop["type"])} {pascal(prop["name"])} {{ get; init; }} = NextDefaults.{name}{pascal(prop["name"])};')
        lines += ["", f"    internal NXT{name} ToNative()", "    {", f"        var native = NXTFactory.{name}();"]
        lines += [f'        native.{pascal(prop["name"])} = NSData.FromArray({pascal(prop["name"])});' if prop["type"] == "data"
                  else f'        native.{pascal(prop["name"])} = {pascal(prop["name"])};' for prop in record.get("properties", [])]
        lines += ["        return native;", "    }"]
        if record.get("managed"):
            # A managed record reaches event handlers as this C# record, not as the native object.
            lines += ["", f"    internal static {name} FromNative(NXT{name} native) => new()", "    {"]
            lines += [f'        {pascal(prop["name"])} = native.{pascal(prop["name"])}.ToArray(),' if prop["type"] == "data"
                      else f'        {pascal(prop["name"])} = native.{pascal(prop["name"])},' for prop in record.get("properties", [])]
            lines += ["    };"]
        lines += ["}", ""]
    for view in views:
        name = view["name"]
        props = view.get("properties", [])
        lines += [f"public sealed class {name} : Element", "{", f"    public {name}(string key) : base(key) {{ }}", ""]
        for prop in props:
            lines += doc_comment(prop)
            lines.append(f'    public {element_type(prop["type"])} {pascal(prop["name"])} {{ get; init; }} = NextDefaults.{name}{pascal(prop["name"])};')
        for event in view.get("events", []):
            kind = event["type"] if event["type"] in managed else type_name(event["type"], "csharp")
            lines.append(f'    public System.Action<{kind}>? {pascal(event["name"])} {{ get; init; }}')
        if view.get("action"):
            lines.append("    public System.Action? Action { get; init; }")
        if view.get("children"):
            lines += ["    public Element[] Children { get; init; } = [];",
                      "    internal override Element[] ChildElements => Children;"]
        if view.get("destination"):
            lines += ["    public Element? Destination { get; init; }",
                      "    internal override Element? DestinationElement => Destination;"]
        if view.get("path"):
            lines += ["    public Element[] Path { get; init; } = [];",
                      "    internal override Element[]? PathElements => Path;"]
        lines += ["", f"    internal override NXTNode CreateNode() => NXTFactory.{name}(Key);", ""]
        handlers = view.get("events", []) + ([{"name": "action"}] if view.get("action") else [])
        if handlers:
            lines += ["    internal override void Attach(NXTNode node, Mounted mounted)", "    {", f"        var native = (NXT{name})node;",
                      "        var target = new WeakReference<Mounted>(mounted);"]
            for event in view.get("events", []):
                handler = pascal(event["name"])
                # Qualified: an event can have the same name as its record type (WebView.ScriptResult).
                value = f'global::Microsoft.SwiftUI.Next.Elements.{event["type"]}.FromNative(value)' if event["type"] in managed else "value"
                lines.append(f"        native.Set{handler}(value => Mounted.Invoke(target, current => (({name})current.Element).{handler}?.Invoke({value})));")
            if view.get("action"):
                lines.append(f"        native.SetAction(() => Mounted.Invoke(target, current => (({name})current.Element).Action?.Invoke()));")
            lines += ["    }", ""]
        lines += ["    internal override void Apply(NXTNode node, Element? previous, List<string> changed)", "    {"]
        if props:
            lines += [f"        var native = (NXT{name})node;", f"        var old = previous as {name};"]
        for prop in props:
            member = pascal(prop["name"])
            if prop["type"] == "data":
                # Bytes are compared by reference, not by content: keep the same array in state to avoid a copy.
                lines += [f"        if (old is null || !ReferenceEquals(old.{member}, {member}))", "        {",
                          f"            native.{member} = NSData.FromArray({member});"]
            elif prop["type"].endswith("[]"):
                lines += [f"        if (old is null || !old.{member}.SequenceEqual({member}))", "        {",
                          f"            native.{member} = System.Array.ConvertAll({member}, item => item.ToNative());"]
            elif prop.get("controlled"):
                # The native binding sets its own value before the event; C# can reject or change it,
                # so the C# value is compared with the native value every time, not only when the
                # element changes. An equal value is not written again: a write during text input
                # would reset the field and end IME composition.
                lines += [f"        if (native.{member} != {member})",
                          f"            native.{member} = {member};",
                          f"        if (old is null || old.{member} != {member})", "        {"]
            else:
                lines += [f"        if (old is null || old.{member} != {member})", "        {",
                          f"            native.{member} = {member};"]
            lines += [f'            changed.Add("{prop["name"]}");', "        }"]
        lines += ["    }", ""]
        if view.get("children"):
            lines += ["    internal override bool SetChildren(NXTNode node, NXTNode[] children) =>",
                      f"        ((NXT{name})node).SetChildren(children);", ""]
        if view.get("destination"):
            lines += ["    internal override void SetDestination(NXTNode node, NXTNode? destination) =>",
                      f"        ((NXT{name})node).Destination = destination!;", "",
                      "    internal override IntPtr GetDestinationHandle(NXTNode node) =>",
                      f"        ((NXT{name})node).Destination?.Handle ?? IntPtr.Zero;", ""]
        if view.get("path"):
            lines += ["    internal override bool SetPath(NXTNode node, NXTNode[] path) =>",
                      f"        ((NXT{name})node).SetPath(path);", ""]
        lines += ["}", ""]
    return "\n".join(lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--schema", type=Path, default=ROOT / "schemas/next-views.json")
    parser.add_argument("--output-root", type=Path, default=ROOT)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    schema = load_schema(args.schema)
    views, records = schema["views"], schema.get("records", [])
    outputs = {"swift": swift_source(views, records), "binding": binding_source(views, records),
               "facade": facade_source(views, records), "elements": elements_source(views, records)}
    stale = []
    for kind, relative in OUTPUTS.items():
        path = args.output_root / relative
        current = path.is_file() and path.read_text(encoding="utf-8") == outputs[kind]
        if args.check:
            if not current:
                stale.append(str(path))
        elif not current:
            # Unchanged files are not rewritten: a touched binding file forces a Hot Reload restart.
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(outputs[kind], encoding="utf-8")
            print(path)
    if stale:
        print("Generated files are missing or stale:\n" + "\n".join(stale), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
