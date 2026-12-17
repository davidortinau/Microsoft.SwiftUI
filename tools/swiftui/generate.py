#!/usr/bin/env python3
"""Generate the first Microsoft.SwiftUI bindings from the view schema."""

import argparse
import json
import re
import sys
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
IDENTIFIER = re.compile(r"^[A-Za-z][A-Za-z0-9]*$")
OUTPUTS = {
    "swift": "native/MicrosoftSwiftUI/Sources/MicrosoftSwiftUI/Views.g.swift",
    "binding": "src/Microsoft.SwiftUI/Native/ApiDefinition.g.cs",
    "facade": "src/Microsoft.SwiftUI/SwiftUIBinding.g.cs",
    "elements": "src/Microsoft.SwiftUI/Elements.g.cs",
    "modifiers": "src/Microsoft.SwiftUI/Modifiers.g.cs",
}
PRIMITIVES = {"string": ("String", "string"), "double": ("Double", "double"), "bool": ("Bool", "bool"), "data": ("Data", "NSData")}
# Apple value types that a record property can have (the same type as the SwiftUI API). Each is an Objective-C
# struct, so it crosses the binding as a value: (Swift type, C# type). The default is the zero value.
STRUCTS = {
    "CLLocationCoordinate2D": ("CLLocationCoordinate2D", "global::CoreLocation.CLLocationCoordinate2D"),
    "MKCoordinateRegion": ("MKCoordinateRegion", "global::MapKit.MKCoordinateRegion"),
    "MKMapRect": ("MKMapRect", "global::MapKit.MKMapRect"),
}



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


def validate_managed_validator(source, owner):
    validator = source.get("managedValidator")
    if validator is not None and (not isinstance(validator, str)
                                 or not re.fullmatch(r"[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*", validator)):
        raise ValueError(f"{owner}.managedValidator must be a qualified method name")


MODULE_FIELDS = ("core", "factory", "defaults", "nativeNamespace")
MODULE_OUTPUTS = ("swift", "binding", "elements")
# A module view is a leaf: children, navigation, layout, and platform views need core runtime internals.
MODULE_FLAGS = ("children", "destination", "path", "layout", "nativeView", "label")


def load_schema(path):
    schema = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(schema, dict) or schema.get("version") != 1 or not isinstance(schema.get("views"), list):
        raise ValueError("Expected schema version 1 and a views array")
    module = schema.get("module")
    if module is not None:
        # A module schema (a separate package, for example Map) has its own views and records. It uses the
        # property groups and enums of its core schema, and it cannot add modifiers or groups.
        if (not isinstance(module, dict) or any(not isinstance(module.get(field), str) for field in MODULE_FIELDS)
                or not isinstance(module.get("outputs"), dict)
                or set(module["outputs"]) != set(MODULE_OUTPUTS)
                or any(not isinstance(value, str) for value in module["outputs"].values())):
            raise ValueError("module needs core, factory, defaults, nativeNamespace, and swift/binding/elements outputs")
        if any(key in schema for key in ("propertyGroups", "modifiers")):
            raise ValueError("A module schema cannot declare propertyGroups or modifiers")
        module_enums = schema.get("enums", [])
        if not isinstance(module_enums, list):
            raise ValueError("enums must be an array")
        core = load_schema(path.parent / module["core"])
        if "module" in core:
            raise ValueError("A module core must be a core schema")
        taken = {view["name"] for view in core["views"] + core.get("records", [])}
        for view in schema["views"] + schema.get("records", []):
            if isinstance(view, dict) and view.get("name") in taken:
                raise ValueError(f"Module view {view['name']} is also in the core schema")
        for view in schema["views"]:
            if isinstance(view, dict) and any(view.get(flag) for flag in MODULE_FLAGS):
                raise ValueError(f"Module view {view.get('name')} cannot use {', '.join(MODULE_FLAGS)}")
        # Group expansion copies the group properties, so the core groups are unchanged here.
        schema["propertyGroups"] = core.get("propertyGroups", {})
        # A module can add enums for its own views (for example MapCameraUpdateFrequency). They are checked
        # with the core enums, so a name cannot repeat, and only the module enums are written to the module.
        schema["enums"] = core.get("enums", []) + module_enums
        schema["moduleEnums"] = [enum.get("name") for enum in module_enums if isinstance(enum, dict)]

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
        if "doc" in view and not isinstance(view["doc"], str):
            raise ValueError(f"{name}.doc must be a string")
        imports = view.get("imports", [])
        if not isinstance(imports, list) or any(
                not isinstance(item, str) or not IDENTIFIER.fullmatch(item) for item in imports):
            raise ValueError(f"{name}.imports must contain module names")
        for flag in ("children", "action", "destination", "path", "managed", "layout", "nativeView", "label"):
            if flag in view and not isinstance(view[flag], bool):
                raise ValueError(f"{name}.{flag} must be a boolean")
        properties = view.get("properties", [])
        if not isinstance(properties, list):
            raise ValueError(f"{name}.properties must be an array")
        property_names = {"key", "children", "action", "destination", "path", "layout", "platformView", "view"}
        # "label" is a common property name (ByteImage.Label), so it is reserved only for a view with a label slot.
        if view.get("label"):
            property_names.add("label")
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
                    or prop_name in {"key", "children", "action", "destination", "path", "layout", "platformView", "view"}
                    or prop_name in property_names):
                raise ValueError(f"Invalid or duplicate property in {name}: {prop_name!r}")
            property_names.add(prop_name)
            validate_managed_validator(prop, f"{name}.{prop_name}")
            kind = prop.get("type")
            default = prop.get("default")
            # "enum" (a string case name, checked in load_modifiers) and "nullable" (double, null = SwiftUI nil)
            # are for views only: records copy their values to native without a conversion.
            if ("enum" in prop or "nullable" in prop) and view in records:
                raise ValueError(f"{name}.{prop_name}: enum and nullable properties are for views only")
            if "nullable" in prop and not (prop["nullable"] is True and kind == "double" and default is None):
                raise ValueError(f"{name}.{prop_name}: a nullable property is a double with the default null")
            valid = (kind == "string" and isinstance(default, str)
                     or kind == "double" and (type(default) in (float, int) or prop.get("nullable"))
                     or kind == "bool" and isinstance(default, bool)
                     or kind == "data" and default is None and (view not in records or view.get("managed"))
                     or isinstance(kind, str) and kind.endswith("[]")
                     and kind[:-2] in record_names and default == []
                     # A record can hold another record (for example MapCameraUpdateContext.camera) or an Apple
                     # value type. The default is a new record or the zero value.
                     or view in records and default is None
                     and (kind in STRUCTS or kind in record_names))
            if not valid:
                raise ValueError(f"{name}.{prop_name} has an invalid type or default")
    # A nested record default is a new instance, so a record cycle (A holds B, B holds A) never ends.
    nested = {record["name"]: [prop["type"] for prop in record.get("properties", []) if prop["type"] in record_names]
              for record in records}
    done, path = set(), []

    def visit(record_name):
        if record_name in path:
            cycle = path[path.index(record_name):] + [record_name]
            raise ValueError("Record cycle: " + " -> ".join(cycle))
        if record_name in done:
            return
        path.append(record_name)
        for child in nested[record_name]:
            visit(child)
        path.pop()
        done.add(record_name)

    for record_name in sorted(nested):
        visit(record_name)
    # Each view also makes a Swift struct MSUI<name>View, so a view named <name>View would collide with it.
    view_names = {view["name"] for view in schema["views"]}
    for name in sorted(view_names):
        if name + "View" in view_names:
            raise ValueError(f"View name collision: MSUI{name}View is both the {name} view struct and a view class")
    # SwiftUIDefaults joins the type and property names, so Map.pinTitle and MapPin.title would both be MapPinTitle.
    defaults = {}
    for view in records + schema["views"]:
        for prop in view.get("properties", []):
            owner = f"{view['name']}.{prop['name']}"
            default_name = view["name"] + pascal(prop["name"])
            if default_name in defaults:
                raise ValueError(f"SwiftUIDefaults name collision: {default_name} ({defaults[default_name]} and {owner})")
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
    # An "allViews" group applies to every view. Its "modifier" wraps each view in msuiRender, so the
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
        view["groupModifiers"] = modifiers


def type_name(kind, language):
    if kind in PRIMITIVES:
        return PRIMITIVES[kind][0 if language == "swift" else 1]
    if kind in STRUCTS:
        return STRUCTS[kind][0 if language == "swift" else 1]
    if kind.endswith("[]"):
        element = "MSUI" + kind[:-2]
        return f"[{element}]" if language == "swift" else element + "[]"
    return "MSUI" + kind


def swift_string(value):
    escapes = {"\\": "\\\\", '"': '\\"', "\n": "\\n", "\r": "\\r", "\t": "\\t"}
    return '"' + "".join(
        escapes.get(char, f"\\u{{{ord(char):x}}}" if ord(char) < 32 or ord(char) == 127 else char)
        for char in value
    ) + '"'


def swift_source(views, records, enum_map=None, modifiers=None, module=None):
    lines = [
        "// Generated by tools/swiftui/generate.py. Do not edit.",
        "import Foundation",
        "import Observation",
        "import SwiftUI",
        "",
    ]
    if module:
        # A module (a separate package, for example Map) uses the core runtime helpers through an SPI.
        lines.append("@_spi(SwiftUIGenerated) import MicrosoftSwiftUI")
    factory = module["factory"] if module else "MSUIFactory"
    # Public: a group protocol (SwiftUICommonModel) is SPI public, so its event closures must be public.
    access = "public "
    lines += [f"import {module}" for module in sorted({
        module for view in views for module in view.get("imports", [])
    })]
    lines.append("")
    for view in records + views:
        name = view["name"]
        base = "NSObject" if view in records else "MSUINode"
        conformances = "".join(", " + protocol for protocol in view.get("protocols", []))
        if view not in records:
            conformances += ", MSUIModifiable" + (", MSUIRenderableNode" if module else "")
        lines += [f"@objc(MSUI{name})", "@Observable", f"public final class MSUI{name}: {base}{conformances} {{"]
        if view not in records:
            # The ordered SwiftUI modifiers from C#. SwiftUIModifierChain applies them in msuiRender.
            lines.append("    @objc public var modifiers: [MSUIModifier] = []")
        for prop in view.get("properties", []):
            default = (swift_string(prop["default"]) if prop["type"] == "string"
                       else "Data()" if prop["type"] == "data" else ".nan" if prop.get("nullable")
                       else f'{type_name(prop["type"], "swift")}()' if prop.get("default", 0) is None
                       else json.dumps(prop["default"]))
            lines.append(f'    @objc public var {prop["name"]}: {type_name(prop["type"], "swift")} = {default}')
        for event in view.get("events", []):
            event_name = event["name"]
            setter = event_name[0].upper() + event_name[1:]
            kind = type_name(event["type"], "swift")
            lines += [
                f"    @ObservationIgnored {access}var {event_name}: (({kind}) -> Void)?",
                f"    @objc(set{setter}:)",
                f"    public func set{setter}(_ handler: @escaping ({kind}) -> Void) {{",
                f"        self.{event_name} = handler",
                "    }",
            ]
        if view.get("children"):
            lines += [
                "    public private(set) var children: [MSUINode] = []",
                "",
                "    @objc(addChild:)",
                "    public func addChild(_ child: MSUINode) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("Microsoft.SwiftUI: addChild must run on the main thread")',
                "            return false",
                "        }",
                "        guard child !== self, !children.contains(where: { $0.key == child.key }) else {",
                '            NSLog("Microsoft.SwiftUI: invalid or duplicate child key %@", child.key)',
                "            return false",
                "        }",
                "        children.append(child)",
                "        return true",
                "    }",
                "",
                "    @objc(setChildren:)",
                "    public func setChildren(_ newChildren: [MSUINode]) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("Microsoft.SwiftUI: setChildren must run on the main thread")',
                "            return false",
                "        }",
                "        guard !newChildren.contains(where: { $0 === self }),",
                "              Set(newChildren.map(\\.key)).count == newChildren.count else {",
                '            NSLog("Microsoft.SwiftUI: invalid or duplicate child keys in %@", key)',
                "            return false",
                "        }",
                "        children = newChildren",
                "        return true",
                "    }",
                "",
                "    @objc(clearChildren)",
                "    public func clearChildren() -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("Microsoft.SwiftUI: clearChildren must run on the main thread")',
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
            lines.append("    @objc public var destination: MSUINode?")
        if view.get("label"):
            # The view-builder label of a SwiftUI view that takes one (Menu { } label: { }).
            lines.append("    @objc public var label: [MSUINode] = []")
        if view.get("layout"):
            # The C# Layout (a generic adapter for the SwiftUI Layout protocol). SwiftUILayoutHost calls it.
            lines.append("    @objc public var layout: MSUILayoutDelegate?")
        if view.get("nativeView"):
            # A UIView (iOS) or NSView (macOS) that C# made. NSObject keeps one binding for both platforms.
            lines.append("    @objc public var platformView: NSObject?")
        if view.get("path"):
            lines += [
                "    public private(set) var path: [MSUINode] = []",
                "",
                "    // C# sets the path after each render. The same nodes are not assigned again, so",
                "    // SwiftUI sees a change only when a page is pushed, popped, or put back.",
                "    @objc(setPath:)",
                "    public func setPath(_ nodes: [MSUINode]) -> Bool {",
                "        guard Thread.isMainThread else {",
                '            NSLog("Microsoft.SwiftUI: setPath must run on the main thread")',
                "            return false",
                "        }",
                "        guard !nodes.contains(where: { $0 === self }),",
                "              Set(nodes.map(\\.key)).count == nodes.count else {",
                '            NSLog("Microsoft.SwiftUI: invalid or duplicate path keys in %@", key)',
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
        if module:
            # The core msuiRender draws a module view through this method (MSUIRenderableNode).
            wrap = "".join(f".{modifier}(self)" for modifier in view.get("groupModifiers", []))
            lines += ["", "    @MainActor public func msuiBody() -> AnyView {",
                      f"        AnyView(SwiftUIModifierChain(model: self, content: AnyView(MSUI{name}View(model: self){wrap})))",
                      "    }"]
        lines += [
            "}",
            "",
            f"private struct MSUI{name}View: View {{",
            f"    let model: MSUI{name}",
        ]
        lines.extend("    " + line for line in source_text(view.get("members", "")).splitlines())
        lines.append("    var body: some View {")
        # Opt-in body-evaluation counter (MSUIDiagnostics). A flag check only when it is off.
        lines.append("        let _ = msuiCountBody(model.key)")
        lines.extend("        " + line for line in source_text(view["body"]).splitlines())
        lines += ["    }", "}", ""]
    lines += [f"@objc({factory})", f"public final class {factory}: NSObject {{"]
    for record in records:
        name = record["name"]
        method = name[0].lower() + name[1:]
        lines += [
            f"    @objc({method})",
            f"    public static func {method}() -> MSUI{name} {{ MSUI{name}() }}",
        ]
    for view in views:
        name = view["name"]
        method = name[0].lower() + name[1:]
        lines += [
            f"    @objc({method}WithKey:)",
            f"    public static func {method}(key: String) -> MSUI{name} {{",
            f"        MSUI{name}(key: key)",
            "    }",
        ]
    if module:
        lines += ["}", ""]
        if enum_map:
            lines += swift_modifier_source(enum_map, [])
        return "\n".join(lines)
    lines += swift_modifier_factories(modifiers or [])
    lines += ["}", "", "@MainActor", "func msuiRender(_ node: MSUINode) -> AnyView {", "    switch node {"]
    for view in views:
        name = view["name"]
        wrap = "".join(f".{modifier}(model)" for modifier in view.get("groupModifiers", []))
        lines.append(f"    case let model as MSUI{name}: return AnyView(SwiftUIModifierChain(model: model, "
                     f"content: AnyView(MSUI{name}View(model: model){wrap})))")
    lines += [
        "    case let model as MSUIRenderableNode: return model.msuiBody()",
        "    default:",
        '        NSLog("Microsoft.SwiftUI: unsupported node type %@", String(describing: type(of: node)))',
        '        return AnyView(Text("Unsupported Microsoft.SwiftUI node").foregroundStyle(.red))',
        "    }",
        "}",
        "",
    ]
    lines += swift_modifier_source(enum_map or {}, modifiers or [])
    return "\n".join(lines)


def binding_source(views, records, modifiers=None, module=None):
    lines = [
        "// Generated by tools/swiftui/generate.py. Do not edit.",
        "using System;",
        "using Foundation;",
        "using ObjCRuntime;",
    ]
    if module:
        lines += ["using Microsoft.SwiftUI.Native;", "", f"namespace {module['nativeNamespace']};", ""]
    else:
        lines += [
            "",
            "namespace Microsoft.SwiftUI.Native;",
            "",
            "[BaseType(typeof(NSObject))]",
            "[DisableDefaultCtor]",
            "interface MSUINode",
            "{",
            '    [Export("key")]',
            "    string Key { get; }",
            "}",
            "",
        ]
    factory = module["factory"] if module else "MSUIFactory"
    record_names = {record["name"] for record in records}
    for view in records + views:
        name = view["name"]
        base = "NSObject" if view in records else "MSUINode"
        # A Swift class whose superclass is in another resilient module (the core MSUINode) has an
        # Objective-C class stub, not a static class. NativeAOT must reference it as a stub.
        stub = ", IsStubClass = true" if module and base == "MSUINode" else ""
        lines += [f"[BaseType(typeof({base}){stub})]", "[DisableDefaultCtor]", f"interface MSUI{name}", "{"]
        if view not in records:
            lines += ['    [Export("modifiers", ArgumentSemantic.Copy)]', "    MSUIModifier[] Modifiers { get; set; }", ""]
        for prop in view.get("properties", []):
            prop_name = prop["name"]
            semantic = ", ArgumentSemantic.Strong" if prop["type"] in record_names else ""
            lines += [f'    [Export("{prop_name}"{semantic})]', f'    {type_name(prop["type"], "csharp")} {prop_name[0].upper() + prop_name[1:]} {{ get; set; }}', ""]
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
                "    bool AddChild(MSUINode child);",
                "",
                '    [Export("setChildren:")]',
                "    bool SetChildren(MSUINode[] children);",
                "",
                '    [Export("clearChildren")]',
                "    bool ClearChildren();",
                "",
            ]
        if view.get("action"):
            lines += ['    [Export("setAction:")]', "    void SetAction(Action action);", ""]
        if view.get("destination"):
            lines += ['    [NullAllowed, Export("destination", ArgumentSemantic.Strong)]', "    MSUINode Destination { get; set; }", ""]
        if view.get("label"):
            lines += ['    [Export("label", ArgumentSemantic.Copy)]', "    MSUINode[] Label { get; set; }", ""]
        if view.get("layout"):
            lines += ['    [NullAllowed, Export("layout", ArgumentSemantic.Strong)]', "    IMSUILayoutDelegate Layout { get; set; }", ""]
        if view.get("nativeView"):
            lines += ['    [NullAllowed, Export("platformView", ArgumentSemantic.Strong)]', "    NSObject PlatformView { get; set; }", ""]
        if view.get("path"):
            lines += ['    [Export("setPath:")]', "    bool SetPath(MSUINode[] path);", ""]
        lines += ["}", ""]
    if not module:
        lines += ["[BaseType(typeof(NSObject))]", "[DisableDefaultCtor]", "interface MSUIModifier", "{", "}", ""]
    lines += ["[BaseType(typeof(NSObject))]", f"interface {factory}", "{"]
    for record in records:
        name = record["name"]
        method = name[0].lower() + name[1:]
        lines += [f'    [Static, Export("{method}")]', f"    MSUI{name} {name}();", ""]
    for view in views:
        name = view["name"]
        method = name[0].lower() + name[1:]
        lines += [f'    [Static, Export("{method}WithKey:")]', f"    MSUI{name} {name}(string key);", ""]
    if module:
        return "\n".join(lines + ["}", ""])
    lines += binding_modifier_factories(modifiers or [])
    lines += [
        "}",
        "",
        "[BaseType(typeof(NSObject))]",
        "interface MSUIDiagnostics",
        "{",
        '    [Static, Export("countersEnabled")]',
        "    bool CountersEnabled { get; set; }",
        "",
        '    [Static, Export("bodyEvaluationsForKey:")]',
        "    nint BodyEvaluations(string key);",
        "",
        '    [Static, Export("totalBodyEvaluations")]',
        "    nint TotalBodyEvaluations { get; }",
        "",
        '    [Static, Export("resetCounters")]',
        "    void ResetCounters();",
        "}",
        "",
        "[BaseType(typeof(NSObject))]",
        "interface MSUIApplication",
        "{",
        '    [Static, Export("runWithRoot:scenePhaseChanged:")]',
        "    void Run(MSUINode root, [NullAllowed] Action<string> scenePhaseChanged);",
        "",
        '    [Static, Export("runWithRoot:scenePhaseChanged:defaultWidth:defaultHeight:")]',
        "    void Run(MSUINode root, [NullAllowed] Action<string> scenePhaseChanged, double defaultWidth, double defaultHeight);",
        "}",
        "",
    ]
    return "\n".join(lines)


def facade_source(views, records):
    lines = [
        "// Generated by tools/swiftui/generate.py. Do not edit.",
        "using Microsoft.SwiftUI.Native;",
        "",
        "namespace Microsoft.SwiftUI;",
        "",
        "public static class SwiftUIBinding",
        "{",
    ]
    for view in records + views:
        name = view["name"]
        props = view.get("properties", [])
        parameters = ([] if view in records else ["string key"]) + [
            f'{type_name(prop["type"], "csharp")} {prop["name"]}' for prop in props]
        if view.get("children"):
            parameters.append("params MSUINode[] children")
        lines += [
            f'    public static MSUI{name} {name}({", ".join(parameters)})',
            "    {",
        ]
        if view not in records:
            lines.append("        ArgumentException.ThrowIfNullOrWhiteSpace(key);")
        for prop in props:
            if prop["type"] not in ("double", "bool"):
                lines.append(f'        ArgumentNullException.ThrowIfNull({prop["name"]});')
        lines.append(f'        var node = MSUIFactory.{name}({"" if view in records else "key"});')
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
    if prop["type"] in STRUCTS:
        return "default"
    if prop.get("default", 0) is None and prop["type"] not in PRIMITIVES:
        return "new()"
    if "enum" in prop:
        return f'{prop["enum"]}.{pascal(prop["default"])}'
    if prop.get("nullable"):
        return "null"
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
    if isinstance(kind, dict):
        prop = kind
        if "enum" in prop:
            return prop["enum"]
        return "double?" if prop.get("nullable") else element_type(prop["type"])
    if kind == "data":
        return "byte[]"
    if kind in PRIMITIVES:
        return PRIMITIVES[kind][1]
    if kind in STRUCTS:
        return STRUCTS[kind][1]
    return kind[:-2] + "[]" if kind.endswith("[]") else kind


def module_enum_specs(module):
    prefix = module["defaults"].removesuffix("Defaults")
    return prefix + "EnumSpecs"


def managed_property(prop, defaults, owner):
    kind, member = element_type(prop), pascal(prop["name"])
    default = f"{defaults}.{owner}{member}"
    if prop.get("managedValidator"):
        field = "_" + prop["name"]
        return [f"    public {kind} {member}",
                "    {", f"        get => {field};",
                f"        init => {field} = {prop['managedValidator']}(value);", "    }",
                f"    private {kind} {field} = {default};"]
    return [f"    public {kind} {member} {{ get; init; }} = {default};"]


def elements_source(views, records, module=None, enum_map=None):
    """Managed elements for the reconciler. Defaults are static getters, so a changed default is a method-body edit."""
    lines = [
        "// Generated by tools/swiftui/generate.py. Do not edit.",
        "#nullable enable",
        "using System.Collections.Generic;",
        "using System.Linq;",
        "using Foundation;",
        "using Microsoft.SwiftUI.Native;",
    ]
    if module:
        lines.append(f"using {module['nativeNamespace']};")
    factory = module["factory"] if module else "MSUIFactory"
    defaults = module["defaults"] if module else "SwiftUIDefaults"
    lines += [
        "",
        "namespace Microsoft.SwiftUI.Elements;",
        "",
        f"public static class {defaults}",
        "{",
    ]
    for view in records + views:
        for prop in view.get("properties", []):
            lines.append(f'    public static {element_type(prop)} {view["name"]}{pascal(prop["name"])} => {csharp_default(prop)};')
    lines += ["}", ""]
    if enum_map:
        # One name per module (SwiftUIMapDefaults -> SwiftUIMapEnumSpecs), so two modules cannot collide.
        lines += enum_source(enum_map, module_enum_specs(module))
    # A record that is an event type reaches the handler as this C# record, never as the native object.
    event_types = {event["type"] for view in views for event in view.get("events", [])}
    managed = {record["name"] for record in records if record.get("managed") or record["name"] in event_types}
    # A record inside a managed record is managed too: FromNative converts the whole value.
    record_by_name = {record["name"]: record for record in records}
    pending = list(managed)
    while pending:
        for prop in record_by_name[pending.pop()].get("properties", []):
            if prop["type"] in record_by_name and prop["type"] not in managed:
                managed.add(prop["type"])
                pending.append(prop["type"])
    def to_native(prop):
        member = pascal(prop["name"])
        if prop["type"] == "data":
            return f"NSData.FromArray({member})"
        return f"{member}.ToNative()" if prop["type"] in record_by_name else member
    def from_native(prop):
        member = pascal(prop["name"])
        if prop["type"] == "data":
            return f"native.{member}.ToArray()"
        return f"{prop['type']}.FromNative(native.{member})" if prop["type"] in record_by_name else f"native.{member}"
    for record in records:
        name = record["name"]
        if record.get("doc"):
            lines += ["/// <summary>"] + wrap_doc(record["doc"], "") + ["/// </summary>"]
        lines += [f"public sealed record {name}", "{"]
        for prop in record.get("properties", []):
            lines += doc_comment(prop)
            lines += managed_property(prop, defaults, name)
        lines += ["", f"    internal MSUI{name} ToNative()", "    {", f"        var native = {factory}.{name}();"]
        for prop in record.get("properties", []):
            field = pascal(prop["name"])
            # G2: each record field is counted beside its native setter, so a second conversion or a
            # new setter is counted too (SwiftUIPayloadCounters.RecordBytes). A nested record field is
            # counted by its own ToNative (called by to_native), so it is not counted again here; a
            # struct field (STRUCTS) is counted by its unmanaged size.
            lines.append(f'        native.{field} = {to_native(prop)};')
            if prop["type"] in STRUCTS:
                lines.append(f'        SwiftUIDiagnostics.CountRecordStruct({field});')
            elif prop["type"] not in record_by_name:
                lines.append(f'        SwiftUIDiagnostics.CountRecordField({field});')
        lines += ["        return native;", "    }"]
        if name in managed:
            # A managed record reaches event handlers as this C# record, not as the native object.
            lines += ["", f"    internal static {name} FromNative(MSUI{name} native) => new()", "    {"]
            lines += [f'        {pascal(prop["name"])} = {from_native(prop)},' for prop in record.get("properties", [])]
            lines += ["    };"]
        lines += ["}", ""]
    for view in views:
        name = view["name"]
        props = view.get("properties", [])
        if view.get("doc"):
            lines += ["/// <summary>"] + wrap_doc(view["doc"], "") + ["/// </summary>"]
        lines += [f"public sealed class {name} : Element", "{", f"    public {name}(string key) : base(key) {{ }}", ""]
        for prop in props:
            lines += doc_comment(prop)
            if prop.get("finite"):
                member, field = pascal(prop["name"]), "_" + prop["name"]
                check = "value is { } number && !double.IsFinite(number)" if prop.get("nullable") else "!double.IsFinite(value)"
                lines += [f'    private {element_type(prop)} {field} = {defaults}.{name}{member};',
                          f'    public {element_type(prop)} {member}', "    {",
                          f"        get => {field};", "        init", "        {",
                          f'            if ({check}) throw new ArgumentOutOfRangeException(nameof(value), "The value must be finite.");']
                for bound, operator in (("upperBound", ">"), ("lowerBound", "<")):
                    if prop.get(bound):
                        lines += [f'            if (value {operator} {pascal(prop[bound])}) throw new ArgumentException("The lower bound must not exceed the upper bound.", nameof(value));']
                lines += [f"            {field} = value;", "        }", "    }"]
                continue
            lines += managed_property(prop, defaults, name)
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
        if view.get("label"):
            lines += ["    /// <summary>The views of the label, as the SwiftUI label: view builder. Empty uses the default label.</summary>",
                      "    public Element[] Label { get; init; } = [];",
                      "    internal override Element[]? LabelElements => Label;"]
        if view.get("layout"):
            lines += ["    /// <summary>The layout that sizes and places the children, as a SwiftUI Layout value does.</summary>",
                      "    public Layout? Layout { get; init; }"]
        if view.get("nativeView"):
            lines += ["    /// <summary>The UIKit or AppKit view to show, as the view that a SwiftUI UIViewRepresentable or",
                      "    /// NSViewRepresentable makes. The app owns it and can change it directly. A different instance replaces",
                      "    /// the shown view. The runtime releases its reference when the element leaves the tree.</summary>",
                      "#if __MACOS__", "    public AppKit.NSView? View { get; init; }",
                      "#else", "    public UIKit.UIView? View { get; init; }", "#endif"]
        if view.get("path"):
            lines += ["    public Element[] Path { get; init; } = [];",
                      "    internal override Element[]? PathElements => Path;"]
        lines += ["", f"    internal override MSUINode CreateNode() => {factory}.{name}(Key);", ""]
        handlers = view.get("events", []) + ([{"name": "action"}] if view.get("action") else [])
        if handlers:
            lines += ["    internal override void Attach(MSUINode node, Mounted mounted)", "    {", f"        var native = (MSUI{name})node;",
                      "        var target = new WeakReference<Mounted>(mounted);"]
            for event in view.get("events", []):
                handler = pascal(event["name"])
                # Qualified: an event can have the same name as its record type (WebView.ScriptResult).
                value = f'global::Microsoft.SwiftUI.Elements.{event["type"]}.FromNative(value)' if event["type"] in managed else "value"
                lines.append(f"        native.Set{handler}(value => Mounted.Invoke(target, current => (({name})current.Element).{handler}?.Invoke({value})));")
            if view.get("action"):
                lines.append(f"        native.SetAction(() => Mounted.Invoke(target, current => (({name})current.Element).Action?.Invoke()));")
            lines += ["    }", ""]
        lines += ["    internal override void Apply(MSUINode node, Element? previous, List<string> changed)", "    {"]
        if props:
            lines += [f"        var native = (MSUI{name})node;", f"        var old = previous as {name};"]
        if any("enum" in prop for prop in props):
            # An undefined enum value gives a diagnostic line; the scope gives that line the element key.
            lines.append("        using var diagnosticScope = SwiftUIDiagnostics.Property(Key);")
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
                lines += ["        SwiftUIDiagnostics.CountRead();",
                          f"        if (native.{member} != {member})", "        {",
                          f"            native.{member} = {member};",
                          f"            SwiftUIDiagnostics.CountSet({member});", "        }",
                          f"        if (old is null || old.{member} != {member})", "        {"]
            elif prop.get("controlledBy"):
                # A binding when its change handler is set (SwiftUI @FocusState): the C# value is
                # compared with the native value, so a stale previous element cannot hide a write.
                # Without a handler, only a change from the previous element is sent.
                handler = pascal(prop["controlledBy"])
                lines += [f"        var bound{member} = {handler} is not null;",
                          f"        if (bound{member}) SwiftUIDiagnostics.CountRead();",
                          f"        if (old is null || old.{member} != {member} || (bound{member} && native.{member} != {member}))", "        {",
                          f"            native.{member} = {member};",
                          f"            SwiftUIDiagnostics.CountSet({member});"]
            else:
                value = (f"{member}.Spec()" if "enum" in prop else f"{member} ?? double.NaN" if prop.get("nullable")
                         else member)
                # The counter gets the value that is sent (an enum spec string, NaN for null).
                lines += [f"        if (old is null || old.{member} != {member})", "        {",
                          f"            var sent{member} = {value};",
                          f"            native.{member} = sent{member};",
                          f"            SwiftUIDiagnostics.CountSet(sent{member});"]
                if "values" in prop:
                    # The native body uses its default branch for another value; C# names the value.
                    accepted = " or ".join(json.dumps(value) for value in prop["values"])
                    lines.append(f"            if (sent{member} is not ({accepted})) "
                                 f"SwiftUIDiagnostics.UnknownValue(Key, {json.dumps(name + '.' + member)}, sent{member}, "
                                 f"{json.dumps(', '.join(prop['values']))}, {json.dumps(prop['default'])});")
            if prop["type"] == "data" or prop["type"].endswith("[]"):
                lines.append(f"            SwiftUIDiagnostics.CountSet({member});")
            lines += [f'            changed.Add("{prop["name"]}");', "        }"]
        if view.get("layout"):
            # A layout that is not equal (record equality, or a different object) invalidates the layout.
            lines += ["        if (previous is not " + name + " before || !Equals(before.Layout, Layout))", "        {",
                      f"            (({'MSUI' + name})node).Layout = Layout is null ? null : new LayoutBridge(Layout);",
                      "            SwiftUIDiagnostics.CountSet(Layout);",
                      '            changed.Add("layout");', "        }"]
        if view.get("nativeView"):
            # Compared by reference: the same instance is not sent again.
            lines += ["        if (previous is not " + name + " last || !ReferenceEquals(last.View, View))", "        {",
                      f"            (({'MSUI' + name})node).PlatformView = View;",
                      "            SwiftUIDiagnostics.CountSet(View);",
                      '            changed.Add("view");', "        }"]
        lines += ["    }", ""]
        deferred = [prop for prop in props if prop.get("deferredControlled")]
        if deferred:
            lines += ["    internal override void RefreshBindings(MSUINode node)", "    {",
                      f"        var native = (MSUI{name})node;"]
            for prop in deferred:
                member = pascal(prop["name"])
                lines += ["        SwiftUIDiagnostics.CountRead();",
                          f"        if (native.{member} != {member})", "        {",
                          f"            native.{member} = {member};",
                          f"            SwiftUIDiagnostics.CountSet({member});", "        }"]
            lines += ["    }", ""]
        if view.get("children"):
            lines += ["    internal override bool SetChildren(MSUINode node, MSUINode[] children) =>",
                      f"        ((MSUI{name})node).SetChildren(children);", ""]
        if view.get("destination"):
            lines += ["    internal override void SetDestination(MSUINode node, MSUINode? destination) =>",
                      f"        ((MSUI{name})node).Destination = destination!;", "",
                      "    internal override IntPtr GetDestinationHandle(MSUINode node)", "    {",
                      "        SwiftUIDiagnostics.CountRead();",
                      f"        return ((MSUI{name})node).Destination?.Handle ?? IntPtr.Zero;", "    }", ""]
        if view.get("label"):
            lines += ["    internal override void SetLabel(MSUINode node, MSUINode[] label) =>",
                      f"        ((MSUI{name})node).Label = label;", ""]
        if view.get("path"):
            lines += ["    internal override bool SetPath(MSUINode node, MSUINode[] path) =>",
                      f"        ((MSUI{name})node).SetPath(path);", ""]
        lines += ["    internal override bool SetModifiers(MSUINode node, MSUIModifier[] modifiers)", "    {",
                  f"        ((MSUI{name})node).Modifiers = modifiers;", "        return true;", "    }", ""]
        lines += ["}", ""]
    return "\n".join(lines)


# ---------------------------------------------------------------------------------------------
# SwiftUI modifiers. The schema "modifiers" array lists SwiftUI view modifiers one to one. C# calls
# them as extension methods on any element (view.Padding(20).Background(Color.Red)). The element
# keeps them in call order, and the native view applies them in the same order, as SwiftUI does.
# "enums" lists the SwiftUI enumerations that modifier arguments use.

# Value types that cross to Swift as a string spec. Each has a hand-written C# type
# (ModifierValues.cs) and a Swift parser (Runtime.swift).
SPEC_TYPES = {
    "Animation": ("Animation", "msuiModAnimation"),
    "AnyTransition": ("AnyTransition", "msuiModTransition"),
    "Color": ("Color", "msuiModColor"),
    "ShapeStyle": ("AnyShapeStyle", "msuiModShapeStyle"),
    "Font": ("Font", "msuiModFont"),
    "Shape": ("AnyShape", "msuiModShape"),
    "ShapeView": ("AnyView", "msuiModShapeView"),
    # AttributedString.LineHeight is iOS 26+; the modifier body parses the spec behind #available.
    "LineHeight": ("String", "String"),
    "EdgeInsets": ("EdgeInsets", "msuiModEdgeInsets"),
    "UnitPoint": ("UnitPoint", "msuiModUnitPoint"),
}
# "action" is a C# System.Action. The native closure calls the action of the current element, so a new
# lambda on each render is the same modifier (see ModifierTarget in ModifierValues.cs).
SCALAR_TYPES = {"double", "int", "bool", "string", "EdgeSet", "action", "content"}
SCALAR_TYPES.add("NSObject")
# "content" is view content (a SwiftUI @ViewBuilder closure): C# "params Element[]". The reconciler
# mounts the elements as a keyed modifier slot and patches them on each render, as it does children.
# Swift gets [MSUINode]; the body renders them with ForEach(name, id: \.key) { msuiRender($0) }.
# "action(T)" is a C# System.Action<T> that SwiftUI calls with a value (for example the size from
# onGeometryChange). It is routed as "action" is. The value types are the SwiftUI types.
# "action(E)" with a schema enum E (with a swiftType) is a C# System.Action<E>. The value crosses the
# transport as the case name: Swift maps the SwiftUI value with msuiEnumName<E> and C# maps the name back.
ACTION_PAYLOADS = {"double": ("Double", "double"), "bool": ("Bool", "bool"), "string": ("String", "string"),
                   "CGSize": ("CGSize", "CoreGraphics.CGSize"), "CGRect": ("CGRect", "CoreGraphics.CGRect")}


def is_action(kind):
    return kind == "action" or action_payload(kind) is not None


def action_payload(kind):
    """The value type of an "action(T)" argument, or None."""
    if kind.startswith("action(") and kind.endswith(")"):
        payload = kind[7:-1]
        if payload in ACTION_PAYLOADS or IDENTIFIER.fullmatch(payload) and payload[0].isupper():
            return payload
    return None


def enum_payload(kind):
    """The schema enum of an "action(E)" argument, or None."""
    payload = action_payload(kind)
    return payload if payload and payload not in ACTION_PAYLOADS else None


def payload_enums(modifiers):
    return sorted({enum_payload(argument_parts(a)[0]) for m in modifiers for a in m["arguments"]} - {None})


def swift_stored(kind):
    if kind == "NSObject":
        return "NSObject"
    payload = action_payload(kind)
    if payload:
        return f"({ACTION_PAYLOADS[payload][0] if payload in ACTION_PAYLOADS else 'String'}) -> Void"
    return {"double": "Double", "int": "Int", "bool": "Bool", "string": "String", "EdgeSet": "Int",
            "action": "() -> Void", "content": "[MSUINode]"}.get(kind, "String")
# A null int crosses the transport as nint.MinValue (Int.min in Swift), a null double as NaN.
NULLABLE_SCALARS = {"double", "int"}
CSHARP_KEYWORDS = {"in", "out", "ref", "base", "this", "params", "event", "object", "string", "default", "fixed",
                   "checked", "lock", "operator", "explicit", "implicit", "internal", "is", "as", "new", "null",
                   "for", "foreach", "while", "do", "if", "else", "switch", "case", "return", "break", "continue",
                   "goto", "try", "catch", "finally", "throw", "class", "struct", "interface", "enum", "delegate",
                   "true", "false", "void", "bool", "byte", "sbyte", "char", "short", "ushort", "int", "uint", "long",
                   "ulong", "float", "double", "decimal", "public", "private", "protected", "static", "const",
                   "readonly", "virtual", "override", "abstract", "sealed", "volatile", "extern", "unsafe", "sizeof",
                   "typeof", "stackalloc", "unchecked", "using", "namespace"}


def modifier_class(modifier):
    return pascal(modifier["name"]) + modifier.get("variant", "")


def argument_parts(argument):
    kind = argument["type"]
    return (kind[:-1], True) if kind.endswith("?") else (kind, False)


def load_modifiers(schema, views, records):
    enums = schema.get("enums", [])
    modifiers = schema.get("modifiers", [])
    if not isinstance(enums, list) or not isinstance(modifiers, list):
        raise ValueError("enums and modifiers must be arrays")
    taken = {view["name"] for view in views + records} | set(SPEC_TYPES) | {"EdgeSet", "Modifier", "Element"}
    enum_map = {}
    for enum in enums:
        name = enum.get("name") if isinstance(enum, dict) else None
        if not isinstance(name, str) or not IDENTIFIER.fullmatch(name) or not name[0].isupper() or name in taken:
            raise ValueError(f"Invalid or duplicate enum: {name!r}")
        taken.add(name)
        cases = enum.get("cases")
        if (not isinstance(cases, list) or not cases or not isinstance(enum.get("doc"), str)
                or not isinstance(enum.get("swiftType", ""), str)):
            raise ValueError(f"Enum {name} needs a doc and cases")
        seen = set()
        for case in cases:
            if (not isinstance(case, dict) or not isinstance(case.get("name"), str)
                    or not IDENTIFIER.fullmatch(case["name"]) or not case["name"][0].islower()
                    or case["name"] in seen or not isinstance(case.get("swift"), str) or not case["swift"].strip()
                    or not isinstance(case.get("doc", ""), str)):
                raise ValueError(f"Invalid or duplicate case in enum {name}")
            # A case that exists on one system only (for example ToolbarTitleDisplayMode.large on iOS or
            # ToggleStyle.checkbox on macOS) is compiled only for that system. On other systems the value
            # uses the first case, which must be portable.
            if case.get("platform", "iOS") not in ("iOS", "macOS") or ("platform" in case and case is cases[0]):
                raise ValueError(f"Enum {name}.{case['name']}: platform must be \"iOS\" or \"macOS\" and not on the first case")
            for key in ("supportedOSPlatform", "unsupportedOSPlatform"):
                if key in case and case[key] not in ("ios", "macos"):
                    raise ValueError(f"Enum {name}.{case['name']}: {key} must be ios or macos")
            seen.add(case["name"])
        enum_map[name] = enum
    for view in views:
        for prop in view.get("properties", []):
            if "values" in prop:
                # A string with a fixed set of accepted values (the native body has a default branch).
                values = prop["values"]
                if (prop["type"] != "string" or "enum" in prop or prop.get("controlled") or prop.get("controlledBy")
                        or not isinstance(values, list) or not values
                        or not all(isinstance(value, str) for value in values)
                        or len(set(values)) != len(values) or prop["default"] not in values):
                    raise ValueError(f"{view['name']}.{prop['name']}: values is a list of strings that holds the default")
            if "enum" not in prop:
                continue
            enum = enum_map.get(prop["enum"])
            if (prop["type"] != "string" or enum is None or not enum.get("swiftType")
                    or prop["default"] not in {case["name"] for case in enum["cases"]}):
                raise ValueError(f"{view['name']}.{prop['name']}: an enum property is a string with a case of a SwiftUI enum")
    members = {}
    for view in views:
        for member in [p["name"] for p in view.get("properties", [])] + [e["name"] for e in view.get("events", [])]:
            members.setdefault(pascal(member), []).append(view["name"])
    classes = set()
    for modifier in modifiers:
        name = modifier.get("name") if isinstance(modifier, dict) else None
        if not isinstance(name, str) or not IDENTIFIER.fullmatch(name) or not name[0].islower():
            raise ValueError(f"Invalid modifier name: {name!r}")
        variant = modifier.get("variant", "")
        if not isinstance(variant, str) or variant and not (IDENTIFIER.fullmatch(variant) and variant[0].isupper()):
            raise ValueError(f"Invalid variant of modifier {name}")
        if modifier_class(modifier) in classes:
            raise ValueError(f"Duplicate modifier: {name} {variant}".strip())
        classes.add(modifier_class(modifier))
        if not isinstance(modifier.get("swift"), str) or not isinstance(modifier.get("doc"), str):
            raise ValueError(f"Modifier {name} needs the SwiftUI signature (swift) and a doc")
        validate_managed_validator(modifier, name)
        body = modifier.get("body")
        # A modifier is one SwiftUI call chain on the content, so it adds nothing that SwiftUI does not do.
        if not isinstance(body, str) or not body.startswith("content.") or "\n" in body:
            raise ValueError(f"Modifier {name} body must be one expression that starts with 'content.'")
        arguments = modifier.get("arguments")
        if not isinstance(arguments, list):
            raise ValueError(f"Modifier {name} needs an arguments array")
        names, optional, dispatch = set(), False, 0
        for argument in arguments:
            arg_name = argument.get("name") if isinstance(argument, dict) else None
            if (not isinstance(arg_name, str) or not IDENTIFIER.fullmatch(arg_name) or not arg_name[0].islower()
                    or arg_name in names or arg_name in {"content", "self", "element"}):
                raise ValueError(f"Invalid or duplicate argument in modifier {name}: {arg_name!r}")
            names.add(arg_name)
            kind, nullable = argument_parts(argument)
            if kind not in SCALAR_TYPES | set(SPEC_TYPES) | set(enum_map) and not action_payload(kind):
                raise ValueError(f"{name}.{arg_name} has an unknown type: {argument.get('type')!r}")
            if enum_payload(kind) and not enum_map.get(enum_payload(kind), {}).get("swiftType"):
                raise ValueError(f"{name}.{arg_name}: an action value must be a SwiftUI enum with a swiftType")
            if nullable and kind not in NULLABLE_SCALARS | set(SPEC_TYPES) | set(enum_map):
                raise ValueError(f"{name}.{arg_name}: {kind} cannot be nullable")
            label = argument.get("label", arg_name)
            if not isinstance(label, str) or not IDENTIFIER.fullmatch(label) or label == "element":
                raise ValueError(f"{name}.{arg_name} has an invalid label")
            if kind in enum_map and not enum_map[kind].get("swiftType"):
                # An enum with no Swift type (the built-in styles) is a set of static members of
                # different types, so the body is generated once for each case.
                dispatch += 1
                if nullable or "$" + arg_name not in body:
                    raise ValueError(f"{name}.{arg_name}: a style enum must be non-null and used as ${arg_name}")
            if "default" in argument:
                optional = True
                default = argument["default"]
                valid = (default is None and nullable
                         or kind == "double" and type(default) in (int, float) and not nullable
                         or kind == "int" and type(default) is int
                         or kind == "bool" and isinstance(default, bool)
                         or kind == "string" and isinstance(default, str)
                         or kind == "EdgeSet" and default in ("All", "Horizontal", "Vertical", "Top", "Leading", "Bottom", "Trailing")
                         or kind in enum_map and default in {case["name"] for case in enum_map[kind]["cases"]})
                if not valid:
                    raise ValueError(f"{name}.{arg_name} has an invalid default")
            elif optional and kind != "content":
                raise ValueError(f"{name}.{arg_name}: a required argument cannot follow an optional one")
        if dispatch > 1:
            raise ValueError(f"Modifier {name} has more than one style enum")
        slots = [a for a in arguments if a["type"] == "content"]
        if slots and (len(slots) > 1 or arguments[-1] is not slots[0] or "default" in slots[0]):
            raise ValueError(f"Modifier {name}: one content argument, last, with no default")
        # An internal modifier has no public C# method: a hand-written generic adapter (for example
        # the Environment adapter) creates it. Its actions report to C# without a render.
        if not isinstance(modifier.get("internal", False), bool):
            raise ValueError(f"Modifier {name}: internal must be true or false")
        method = pascal(name)
        hidden = [] if modifier.get("internal") else sorted(set(members.get(method, [])))
        if len(hidden) == len(views) and views:
            raise ValueError(
                f"Modifier {name}: every view has a member named {method}, so the method cannot be called. "
                "For a partial collision, keep the SwiftUI name; the generator adds a hiddenOn remark. "
                f"For a full collision, use the With prefix (schema name with{method}) "
                "and keep the SwiftUI signature and body.")
        modifier["hiddenOn"] = hidden
    return enum_map, modifiers


def escaping(argument):
    return "@escaping " if is_action(argument["type"]) else ""


def swift_modifier_source(enum_map, modifiers):
    lines = ["// MARK: SwiftUI enumerations and modifiers (schema \"enums\" and \"modifiers\")", ""]
    for name, enum in enum_map.items():
        if not enum.get("swiftType"):
            continue
        lines += [f"func msuiEnum{name}(_ value: String) -> {enum['swiftType']} {{", "    switch value {"]
        for case in enum["cases"]:
            entry = f'    case {swift_string(case["name"])}: return {case["swift"]}'
            lines += [f"    #if os({case['platform']})", entry, "    #endif"] if case.get("platform") else [entry]
        lines += [f'    default: return {enum["cases"][0]["swift"]}', "    }", "}", ""]
    for name in payload_enums(modifiers):
        # The reverse of msuiEnum<E>: the case name of a SwiftUI value that an action gives to C#.
        enum = enum_map[name]
        lines.append(f"func msuiEnumName{name}(_ value: {enum['swiftType']}) -> String {{")
        for case in enum["cases"]:
            entry = f'    if value == {case["swift"]} {{ return {swift_string(case["name"])} }}'
            lines += [f"    #if os({case['platform']})", entry, "    #endif"] if case.get("platform") else [entry]
        lines += ['    return ""', "}", ""]
    for modifier in modifiers:
        cls = "MSUIMod" + modifier_class(modifier)
        arguments = modifier["arguments"]
        lines += [f"final class {cls}: MSUIModifier {{"]
        for argument in arguments:
            kind, _ = argument_parts(argument)
            lines.append(f'    let {argument["name"]}: {swift_stored(kind)}')
        params = ", ".join(f'{a["name"]}: {escaping(a)}{swift_stored(argument_parts(a)[0])}' for a in arguments)
        lines.append(f"    {'override ' if not arguments else ''}init({params}) {{")
        lines += [f'        self.{a["name"]} = {a["name"]}' for a in arguments]
        lines += ["        super.init()", "    }", "", "    override func apply(_ content: AnyView) -> AnyView {"]
        dispatch = None
        for argument in arguments:
            arg, (kind, nullable) = argument["name"], argument_parts(argument)
            if kind in enum_map and not enum_map[kind].get("swiftType"):
                dispatch = (arg, enum_map[kind])
                continue
            if kind == "double":
                value = f"self.{arg}.isNaN ? nil : CGFloat(self.{arg})" if nullable else f"self.{arg}"
                declared = ": CGFloat?" if nullable else ""
            elif kind == "int" and nullable:
                value, declared = f"self.{arg} == Int.min ? nil : self.{arg}", ": Int?"
            elif kind == "NSObject":
                value, declared = f"self.{arg}", ""
            elif kind in ("int", "bool", "string", "content") or is_action(kind):
                value, declared = f"self.{arg}", ""
            elif kind == "EdgeSet":
                value, declared = f"msuiModEdges(self.{arg})", ""
            elif kind in SPEC_TYPES:
                swift_type, parser = SPEC_TYPES[kind]
                value = f"self.{arg}.isEmpty ? nil : {parser}(self.{arg})" if nullable else f"{parser}(self.{arg})"
                declared = f": {swift_type}?" if nullable else ""
            else:
                swift_type = enum_map[kind]["swiftType"]
                value = (f"self.{arg}.isEmpty ? nil : msuiEnum{kind}(self.{arg})" if nullable
                         else f"msuiEnum{kind}(self.{arg})")
                declared = f": {swift_type}?" if nullable else ""
            lines.append(f"        let {arg}{declared} = {value}")
        body = modifier["body"]
        if dispatch:
            arg, enum = dispatch
            lines.append(f"        switch self.{arg} {{")
            for case in enum["cases"][1:]:
                entry = f'        case {swift_string(case["name"])}: return AnyView({body.replace("$" + arg, case["swift"])})'
                # A style for one system only (for example ListStyle.insetGrouped) uses the first case elsewhere.
                lines += [f"        #if os({case['platform']})", entry, "        #endif"] if case.get("platform") else [entry]
            lines.append(f'        default: return AnyView({body.replace("$" + arg, enum["cases"][0]["swift"])})')
            lines.append("        }")
        else:
            lines.append(f"        return AnyView({body})")
        lines += ["    }", "}", ""]
    return lines


def swift_modifier_factories(modifiers):
    lines = []
    for modifier in modifiers:
        cls = modifier_class(modifier)
        arguments = modifier["arguments"]
        selector = "mod" + cls + "".join(
            ("With" + pascal(a["name"]) if i == 0 else a["name"]) + ":" for i, a in enumerate(arguments))
        params = ", ".join(f'{a["name"]}: {escaping(a)}{swift_stored(argument_parts(a)[0])}' for a in arguments)
        values = ", ".join(f'{a["name"]}: {a["name"]}' for a in arguments)
        lines += [f"    @objc({selector})",
                  f"    public static func mod{cls}({params}) -> MSUIModifier {{ MSUIMod{cls}({values}) }}"]
    return lines


def binding_modifier_factories(modifiers):
    native = {"double": "double", "int": "nint", "bool": "bool", "string": "string", "EdgeSet": "nint",
              "action": "Action", "content": "MSUINode[]"}
    lines = []
    for modifier in modifiers:
        cls = modifier_class(modifier)
        arguments = modifier["arguments"]
        selector = "mod" + cls + "".join(
            ("With" + pascal(a["name"]) if i == 0 else a["name"]) + ":" for i, a in enumerate(arguments))
        params = ", ".join(f'{binding_type(argument_parts(a)[0], native)} {a["name"]}' for a in arguments)
        lines += [f'    [Static, Export("{selector}")]', f"    MSUIModifier Mod{cls}({params});", ""]
    return lines


def binding_type(kind, native):
    if kind == "NSObject":
        return "NSObject"
    payload = action_payload(kind)
    if payload:
        return f"Action<{ACTION_PAYLOADS[payload][1] if payload in ACTION_PAYLOADS else 'string'}>"
    return native.get(kind, "string")


def xml_text(text):
    return text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def wrap_doc(text, indent="    "):
    words, rows, row = xml_text(text).split(), [], ""
    for word in words:
        if row and len(row) + 1 + len(word) > 96:
            rows.append(row)
            row = word
        else:
            row = f"{row} {word}" if row else word
    if row:
        rows.append(row)
    return [f"{indent}/// {r}" for r in rows]


def modifiers_source(enum_map, modifiers):
    ns = "global::Microsoft.SwiftUI.Elements."
    lines = [
        "// Generated by tools/swiftui/generate.py. Do not edit.",
        "#nullable enable",
        "using Microsoft.SwiftUI.Native;",
        "",
        "namespace Microsoft.SwiftUI.Elements;",
        "",
    ]
    return modifier_lines(lines + enum_source(enum_map, "SwiftUIEnumSpecs", payload_enums(modifiers)),
                          enum_map, modifiers, ns)


def enum_source(enum_map, specs, payloads=()):
    """The public C# enums and the internal Spec() names that are sent to the msuiEnum functions."""
    ns = "global::Microsoft.SwiftUI.Elements."
    lines = []
    for name, enum in enum_map.items():
        lines += ["/// <summary>"] + wrap_doc(enum["doc"], "") + ["/// </summary>", f"public enum {name}", "{"]
        for case in enum["cases"]:
            lines.append(f'    /// <summary>SwiftUI <c>{xml_text(case["swift"])}</c>.</summary>')
            # A case doc is a remark, for example the SDK replacement text of a case that the SDK will deprecate.
            if case.get("doc"):
                lines += ["    /// <remarks>"] + wrap_doc(case["doc"], "    ") + ["    /// </remarks>"]
            for key, attribute in (("supportedOSPlatform", "SupportedOSPlatform"), ("unsupportedOSPlatform", "UnsupportedOSPlatform")):
                if key in case:
                    lines.append(f'    [global::System.Runtime.Versioning.{attribute}({json.dumps(case[key])})]')
            lines.append(f'    {pascal(case["name"])},')
        lines += ["}", ""]
    lines += ["// Serialization handles all values; the public API validates platform availability.",
              "#pragma warning disable CA1416"]
    lines += [f"internal static class {specs}", "{"]
    for name, enum in enum_map.items():
        lines.append(f"    internal static string Spec(this {ns}{name} value) => value switch")
        lines.append("    {")
        lines += [f'        {ns}{name}.{pascal(case["name"])} => {json.dumps(case["name"])},' for case in enum["cases"]]
        # A value that is not a defined case (a cast int) gives a diagnostic and sends the first case.
        lines += [f'        _ => SwiftUIDiagnostics.UnknownEnum({json.dumps(name)}, (int)value, {json.dumps(enum["cases"][0]["name"])}),',
                  "    };", ""]
    for name in payloads:
        # The C# value of a case name that an action gives from SwiftUI; null for an unknown name.
        lines.append(f"    internal static {ns}{name}? Parse{name}(string value) => value switch")
        lines.append("    {")
        lines += [f'        {json.dumps(case["name"])} => {ns}{name}.{pascal(case["name"])},'
                  for case in enum_map[name]["cases"]]
        lines += ["        _ => null,", "    };", ""]
    lines += ["}", "#pragma warning restore CA1416", ""]
    return lines


def modifier_lines(lines, enum_map, modifiers, ns):
    def csharp_type(argument):
        kind, nullable = argument_parts(argument)
        payload = action_payload(kind)
        base = (f"System.Action<{ns}{payload}>" if enum_payload(kind)
                else f"System.Action<{ACTION_PAYLOADS[payload][1]}>" if payload
                else "System.Action" if kind == "action"
                else ns + "Element[]" if kind == "content"
                else "global::Foundation.NSObject" if kind == "NSObject"
                else kind if kind in ("double", "int", "bool", "string") else ns + kind)
        return base + ("?" if nullable else "")

    def to_native(argument, modifier):
        arg, (kind, nullable) = pascal(argument["name"]), argument_parts(argument)
        if kind == "NSObject":
            return arg
        if kind == "double":
            return f"{arg} ?? double.NaN" if nullable else arg
        if kind in ("bool", "string"):
            return arg
        if kind == "int":
            return f"{arg} is {{ }} {arg.lower()}Value ? (nint){arg.lower()}Value : nint.MinValue" if nullable else f"(nint){arg}"
        if kind == "content":
            return "target.Slot()"
        method = "Callback" if modifier.get("internal") else "Action"
        if kind == "action":
            return f"target.{method}<{modifier_class(modifier)}Modifier>(modifier => modifier.{arg})"
        if enum_payload(kind):
            # An unknown case name (a newer SwiftUI case) does not call the C# action.
            parse = f"SwiftUIEnumSpecs.Parse{enum_payload(kind)}(value)"
            accepted = ", ".join(case["name"] for case in enum_map[enum_payload(kind)]["cases"])
            diagnostic = (f"SwiftUIDiagnostics.UnknownValue(target.Key, {json.dumps(enum_payload(kind))}, value, "
                          f"{json.dumps(accepted)}, \"no action\")")
            return (f"target.{method}<{modifier_class(modifier)}Modifier, string>(modifier => value => "
                    f"{{ if ({parse} is {{ }} parsed) modifier.{arg}(parsed); else {diagnostic}; }})")
        if action_payload(kind):
            value = ACTION_PAYLOADS[action_payload(kind)][1]
            return f"target.{method}<{modifier_class(modifier)}Modifier, {value}>(modifier => modifier.{arg})"
        if kind == "EdgeSet":
            return f"(nint)(int){arg}"
        if kind in SPEC_TYPES:
            return f"{arg}?.Spec ?? \"\"" if nullable else f"{arg}.Spec"
        return f"{arg}?.Spec() ?? \"\"" if nullable else f"{arg}.Spec()"

    def payload(argument):
        # Estimated bytes of one argument of the native factory call (G2 diagnostics). View content
        # is 0 here: the reconciler counts one handle for each slot node.
        arg, (kind, nullable) = pascal(argument["name"]), argument_parts(argument)
        if kind in ("double", "int") or kind == "EdgeSet":
            return "8"
        if kind == "bool":
            return "1"
        if kind == "string":
            return f"SwiftUIDiagnostics.Bytes({arg})"
        if kind == "content":
            return "0"
        if kind in ("action", "NSObject") or action_payload(kind):
            return "System.IntPtr.Size"
        if kind in SPEC_TYPES:
            return f"SwiftUIDiagnostics.Bytes({arg}?.Spec)" if nullable else f"SwiftUIDiagnostics.Bytes({arg}.Spec)"
        return f"SwiftUIDiagnostics.Bytes({arg}?.Spec())" if nullable else f"SwiftUIDiagnostics.Bytes({arg}.Spec())"

    for modifier in modifiers:
        cls = modifier_class(modifier)
        arguments = modifier["arguments"]
        fields = ", ".join(f"{csharp_type(a)} {pascal(a['name'])}" for a in arguments)
        values = ", ".join(to_native(a, modifier) for a in arguments)
        bytes_ = " + ".join(payload(a) for a in arguments) or "0"
        lines += [f"internal sealed record {cls}Modifier({fields}) : Modifier",
                  "{",
                  f"    internal override MSUIModifier ToNative(ModifierTarget target) => MSUIFactory.Mod{cls}({values});",
                  f"    internal override long PayloadBytes => {bytes_};"]
        slot = next((pascal(a["name"]) for a in arguments if a["type"] == "content"), None)
        if slot:
            lines.append(f"    internal override {ns}Element[] SlotElements => {slot};")
        if slot or any(is_action(a["type"]) for a in arguments):
            # The actions are not compared: a new lambda on each render does not resend the chain, and
            # the native closure finds the action of the current element when it runs. View content is
            # compared by identity (keys and element types): its values reach the mounted slot nodes.
            values = [pascal(a["name"]) for a in arguments if not is_action(a["type"]) and a["type"] != "content"]
            same = " && ".join(["other is not null"] + [f"other.{v} == {v}" for v in values]
                               + ([f"SameSlot(other.{slot}, {slot})"] if slot else []))
            lines += ["", f"    public bool Equals({cls}Modifier? other) => {same};", "",
                      "    public override int GetHashCode() => "
                      + (f"System.HashCode.Combine({', '.join(values)});" if values else "0;")]
        lines += ["}", ""]

    lines += [
        "/// <summary>",
        "/// SwiftUI view modifiers for every element. Each method adds one modifier to a copy of the",
        "/// element, and the native view applies the modifiers in call order, as SwiftUI does: for example,",
        "/// <c>Padding(20).Background(Color.Red)</c> fills the padding, and <c>Background(Color.Red).Padding(20)</c>",
        "/// does not. A changed list of modifier types replaces the SwiftUI view identity below the element,",
        "/// as an if/else in Swift does, so keep the same modifiers on each render and change only their values.",
        "/// </summary>",
        "public static class ElementModifiers",
        "{",
    ]
    for modifier in modifiers:
        if modifier.get("internal"):
            continue
        cls = modifier_class(modifier)
        arguments = modifier["arguments"]
        params = []
        for a in arguments:
            label = a.get("label", a["name"])
            label = "@" + label if label in CSHARP_KEYWORDS else label
            kind, nullable = argument_parts(a)
            text = f"{csharp_type(a)} {label}"
            if kind == "content":
                text = "params " + text
            if "default" in a:
                default = a["default"]
                if default is None:
                    text += " = null"
                elif kind in ("double", "int"):
                    text += f" = {repr(float(default))}" if isinstance(default, float) else f" = {default}"
                elif kind == "bool":
                    text += " = true" if default else " = false"
                elif kind == "string":
                    text += f" = {json.dumps(default)}"
                else:
                    text += f" = {ns}{kind}.{pascal(default)}"
            params.append(text)
        args = ", ".join(("@" + a.get("label", a["name"]) if a.get("label", a["name"]) in CSHARP_KEYWORDS
                          else a.get("label", a["name"])) for a in arguments)
        lines += ["    /// <summary>"] + wrap_doc(modifier["doc"]) + ["    /// </summary>"]
        remarks = f"SwiftUI: {modifier['swift']}."
        if modifier["hiddenOn"]:
            remarks += (" A property of the same name hides this method on " + ", ".join(modifier["hiddenOn"])
                        + "; set that property there.")
        lines += ["    /// <remarks>"] + wrap_doc(remarks) + ["    /// </remarks>"]
        checks = [f"        ArgumentNullException.ThrowIfNull({a.get('label', a['name'])});"
                  for a in arguments if a["type"] in ("string", "content") or is_action(a["type"])]
        signature = ", ".join(["this T element"] + params)
        lines.append(f"    public static T {pascal(modifier['name'])}<T>({signature}) where T : {ns}Element")
        lines.append("    {")
        lines += checks
        if modifier.get("managedValidator"):
            lines.append(f"        {modifier['managedValidator']}({args});")
        lines.append(f"        return (T)element.WithModifier(new {cls}Modifier({args}));")
        lines += ["    }", ""]
        if len(arguments) > 1 and arguments[-1]["type"] == "content" and all("default" in x for x in arguments[:-1]):
            # C# cannot skip optional arguments before "params", so Swift's trailing-closure call
            # (.swipeActions { ... }) is a second overload with only the content.
            label = arguments[-1].get("label", arguments[-1]["name"])
            lines += ["    /// <summary>"] + wrap_doc(modifier["doc"]) + ["    /// </summary>"]
            lines += ["    /// <remarks>"] + wrap_doc(remarks + " The other arguments use their SwiftUI defaults.") + ["    /// </remarks>"]
            lines.append(f"    public static T {pascal(modifier['name'])}<T>(this T element, params {ns}Element[] {label}) where T : {ns}Element")
            lines += ["    {", f"        ArgumentNullException.ThrowIfNull({label});"]
            defaults = []
            for x in arguments[:-1]:
                kind = argument_parts(x)[0]
                dv = x["default"]
                defaults.append("null" if dv is None else ("true" if dv else "false") if kind == "bool"
                                else json.dumps(dv) if kind == "string"
                                else (repr(float(dv)) if isinstance(dv, float) else str(dv)) if kind in ("double", "int")
                                else f"{ns}{kind}.{pascal(dv)}")
            lines.append(f"        return (T)element.WithModifier(new {cls}Modifier({', '.join(defaults + [label])}));")
            lines += ["    }", ""]
    lines += ["}", ""]
    return "\n".join(lines)


def generate(schema_path):
    """Returns {relative output path: text} for a core or a module schema."""
    schema = load_schema(schema_path)
    views, records = schema["views"], schema.get("records", [])
    module = schema.get("module")
    if module:
        # The enum check needs the core enums; a module has no modifiers of its own.
        enum_map, _ = load_modifiers({"enums": schema["enums"], "modifiers": []}, views, records)
        module_enums = {name: enum_map[name] for name in schema["moduleEnums"]}
        outputs = {"swift": swift_source(views, records, module_enums, module=module),
                   "binding": binding_source(views, records, module=module),
                   "elements": elements_source(views, records, module=module, enum_map=module_enums)}
        return {module["outputs"][kind]: text for kind, text in outputs.items()}
    enum_map, modifiers = load_modifiers(schema, views, records)
    outputs = {"swift": swift_source(views, records, enum_map, modifiers),
               "binding": binding_source(views, records, modifiers),
               "facade": facade_source(views, records), "elements": elements_source(views, records),
               "modifiers": modifiers_source(enum_map, modifiers)}
    return {OUTPUTS[kind]: text for kind, text in outputs.items()}


# The core schema and its module schemas (each a separate package). --schema selects one schema.
DEFAULT_SCHEMAS = ("schemas/views.json", "schemas/map.json")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--schema", type=Path, action="append")
    parser.add_argument("--output-root", type=Path, default=ROOT)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    outputs = {}
    for schema_path in args.schema or [ROOT / name for name in DEFAULT_SCHEMAS]:
        outputs.update(generate(schema_path))
    stale = []
    for relative, text in outputs.items():
        path = args.output_root / relative
        current = path.is_file() and path.read_text(encoding="utf-8") == text
        if args.check:
            if not current:
                stale.append(str(path))
        elif not current:
            # Unchanged files are not rewritten: a touched binding file forces a Hot Reload restart.
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(text, encoding="utf-8")
            print(path)
    if stale:
        print("Generated files are missing or stale:\n" + "\n".join(stale), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
