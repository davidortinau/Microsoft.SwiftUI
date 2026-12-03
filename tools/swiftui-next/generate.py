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
}
PRIMITIVES = {"string": ("String", "string"), "double": ("Double", "double")}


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
        for flag in ("children", "action", "destination"):
            if flag in view and not isinstance(view[flag], bool):
                raise ValueError(f"{name}.{flag} must be a boolean")
        properties = view.get("properties", [])
        if not isinstance(properties, list):
            raise ValueError(f"{name}.properties must be an array")
        property_names = {"key", "children", "action", "destination"}
        events = view.get("events", [])
        if not isinstance(events, list):
            raise ValueError(f"{name}.events must be an array")
        for event in events:
            if (not isinstance(event, dict) or not isinstance(event.get("name"), str)
                    or not IDENTIFIER.fullmatch(event["name"]) or not event["name"][0].islower()
                    or event["name"] in property_names
                    or event.get("type") not in {"string"} | record_names):
                raise ValueError(f"Invalid event in {name}")
            property_names.add(event["name"])
        for prop in properties:
            if not isinstance(prop, dict):
                raise ValueError(f"{name} properties must be objects")
            prop_name = prop.get("name")
            if (not isinstance(prop_name, str) or not IDENTIFIER.fullmatch(prop_name)
                    or not prop_name[0].islower()
                    or prop_name in {"key", "children", "action", "destination"}
                    or prop_name in property_names):
                raise ValueError(f"Invalid or duplicate property in {name}: {prop_name!r}")
            property_names.add(prop_name)
            kind = prop.get("type")
            default = prop.get("default")
            valid = (kind == "string" and isinstance(default, str)
                     or kind == "double" and type(default) in (float, int)
                     or isinstance(kind, str) and kind.endswith("[]")
                     and kind[:-2] in record_names and default == [])
            if not valid:
                raise ValueError(f"{name}.{prop_name} has an invalid type or default")
    return schema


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
        lines += [f"@objc(NXT{name})", "@Observable", f"public final class NXT{name}: {base} {{"]
        for prop in view.get("properties", []):
            default = swift_string(prop["default"]) if prop["type"] == "string" else json.dumps(prop["default"])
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
        lines.append(f"    case let model as NXT{name}: return AnyView(NXT{name}View(model: model))")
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
                '    [Export("clearChildren")]',
                "    bool ClearChildren();",
                "",
            ]
        if view.get("action"):
            lines += ['    [Export("setAction:")]', "    void SetAction(Action action);", ""]
        if view.get("destination"):
            lines += ['    [NullAllowed, Export("destination", ArgumentSemantic.Strong)]', "    NXTNode Destination { get; set; }", ""]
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
        '    [Static, Export("runWithRoot:")]',
        "    void Run(NXTNode root);",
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
            if prop["type"] != "double":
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


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--schema", type=Path, default=ROOT / "schemas/next-views.json")
    parser.add_argument("--output-root", type=Path, default=ROOT)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    schema = load_schema(args.schema)
    views, records = schema["views"], schema.get("records", [])
    outputs = {"swift": swift_source(views, records), "binding": binding_source(views, records),
               "facade": facade_source(views, records)}
    stale = []
    for kind, relative in OUTPUTS.items():
        path = args.output_root / relative
        if args.check:
            if not path.is_file() or path.read_text(encoding="utf-8") != outputs[kind]:
                stale.append(str(path))
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_text(outputs[kind], encoding="utf-8")
            print(path)
    if stale:
        print("Generated files are missing or stale:\n" + "\n".join(stale), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
