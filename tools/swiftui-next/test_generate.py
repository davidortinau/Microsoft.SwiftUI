import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


GENERATOR = Path(__file__).with_name("generate.py")


class GeneratorTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.schema = self.root / "schema.json"

    def run_generator(self, schema, *args):
        self.schema.write_text(json.dumps(schema), encoding="utf-8")
        return subprocess.run(
            [sys.executable, str(GENERATOR), "--schema", str(self.schema),
             "--output-root", str(self.root), *args],
            capture_output=True, text=True, check=False,
        )

    def test_new_kind_generates_swift_dispatch_and_csharp_binding(self):
        schema = {
            "version": 1,
            "views": [{
                "name": "Greeting",
                "properties": [{"name": "value", "type": "string", "default": "café\n\u0000\b"}],
                "body": "Text(verbatim: model.value)",
            }],
        }
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift"
        binding = self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs"
        facade = self.root / "src/Microsoft.SwiftUI.Next/NextUI.g.cs"
        self.assertIn('case let model as NXTGreeting: return AnyView(NXTGreetingView(model: model))',
                      swift.read_text(encoding="utf-8"))
        self.assertIn("interface NXTGreeting", binding.read_text(encoding="utf-8"))
        self.assertIn("NXTFactory.Greeting(key)", facade.read_text(encoding="utf-8"))
        self.assertFalse((swift.parent / "Runtime.swift").exists())
        if shutil.which("swiftc"):
            result = subprocess.run(["swiftc", "-parse", str(swift)], capture_output=True, text=True)
            self.assertEqual(result.returncode, 0, result.stderr)

    def test_property_groups_add_properties_and_protocols(self):
        group = {"protocol": "BoxModel", "properties": [{"name": "fillLight", "type": "string", "default": ""}]}
        schema = {
            "version": 1,
            "propertyGroups": {"box": group},
            "views": [{"name": "Card", "groups": ["box"], "children": True, "body": "EmptyView()"},
                      {"name": "Dot", "groups": ["box"], "body": "EmptyView()"}],
        }
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        self.assertIn("public final class NXTCard: NXTNode, BoxModel {", swift)
        self.assertIn("public final class NXTDot: NXTNode, BoxModel {", swift)
        self.assertEqual(swift.count('@objc public var fillLight: String = ""'), 2)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("FillLight", elements)
        for bad, message in [
            ({**schema, "views": [{"name": "Card", "groups": ["none"], "body": "EmptyView()"}]}, "unknown property group"),
            ({**schema, "views": [{"name": "Card", "groups": ["box", "box"], "body": "EmptyView()"}]}, "distinct"),
            ({**schema, "views": [{"name": "Card", "groups": ["box"], "body": "EmptyView()",
                                   "properties": [{"name": "fillLight", "type": "string", "default": ""}]}]},
             "duplicate property"),
        ]:
            result = self.run_generator(bad)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(message, result.stderr)

    def test_all_views_group_adds_events_and_wraps_render_with_modifier(self):
        group = {"protocol": "CommonModel", "modifier": "nextCommon", "allViews": True,
                 "properties": [{"name": "accessibilityText", "type": "string", "default": ""}],
                 "events": [{"name": "swipeSelected", "type": "string"}]}
        schema = {
            "version": 1,
            "propertyGroups": {"common": group},
            "views": [{"name": "Card", "children": True, "body": "EmptyView()"},
                      {"name": "Dot", "body": "EmptyView()"}],
        }
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        for name in ("Card", "Dot"):
            self.assertIn(f"public final class NXT{name}: NXTNode, CommonModel {{", swift)
            self.assertIn(f"return AnyView(NXT{name}View(model: model).nextCommon(model))", swift)
        self.assertEqual(swift.count("var swipeSelected: ((String) -> Void)?"), 2)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("SwipeSelected", elements)
        for bad, message in [
            ({**schema, "views": [{"name": "Card", "groups": ["common"], "body": "EmptyView()"}]}, "allViews group"),
            ({**schema, "propertyGroups": {"common": {**group, "protocol": ""}}}, "Invalid property group"),
        ]:
            result = self.run_generator(bad)
            self.assertNotEqual(result.returncode, 0)
            self.assertIn(message, result.stderr)

    def test_invalid_or_duplicate_entries_are_rejected(self):
        view = {"name": "Greeting", "body": 'Text("Hi")'}
        invalid = [
            ({"version": 1, "views": [view, view]}, "Duplicate view"),
            ({"version": 1, "views": [{"name": "lower", "body": "EmptyView()"}]}, "Invalid view name"),
            ({"version": 1, "views": [{"name": "Greeting", "body": "EmptyView()", "properties": [
                {"name": "value", "type": "string", "default": ""},
                {"name": "value", "type": "string", "default": ""},
            ]}]}, "Invalid or duplicate property"),
            ({"version": 1, "records": [{"name": "MapPin", "properties": [
                {"name": "title", "type": "string", "default": ""}]}],
              "views": [{"name": "Map", "body": "EmptyView()", "properties": [
                {"name": "pinTitle", "type": "string", "default": ""}]}]},
             "NextDefaults name collision: MapPinTitle"),
            ({"version": 1, "views": [None]}, "Each view must be an object"),
            ({"version": 1, "views": [{"name": "Tab", "body": "EmptyView()"},
                                      {"name": "TabView", "body": "EmptyView()"}]},
             "View name collision: NXTTabView"),
        ]
        for schema, message in invalid:
            with self.subTest(message=message):
                result = self.run_generator(schema)
                self.assertNotEqual(result.returncode, 0)
                self.assertIn(message, result.stderr)

    def test_check_reports_stale_output(self):
        schema = {"version": 1, "views": [{"name": "Greeting", "body": "EmptyView()"}]}
        self.assertEqual(self.run_generator(schema).returncode, 0)
        self.assertEqual(self.run_generator(schema, "--check").returncode, 0)
        facade = self.root / "src/Microsoft.SwiftUI.Next/NextUI.g.cs"
        facade.write_text("stale", encoding="utf-8")
        result = self.run_generator(schema, "--check")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Generated files are missing or stale", result.stderr)

    def test_record_arrays_and_typed_events_generate_without_runtime_edits(self):
        schema = {
            "version": 1,
            "records": [{"name": "Location", "properties": [
                {"name": "latitude", "type": "double", "default": 0.0}
            ]}],
            "views": [{
                "name": "Places",
                "imports": ["MapKit"],
                "properties": [{"name": "locations", "type": "Location[]", "default": []}],
                "events": [{"name": "moved", "type": "Location"}],
                "members": ["@State private var count = 0"],
                "body": ["Text(String(count))"],
            }],
        }
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift"
        binding = self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs"
        facade = self.root / "src/Microsoft.SwiftUI.Next/NextUI.g.cs"
        self.assertIn("public var locations: [NXTLocation] = []", swift.read_text())
        self.assertIn("import MapKit", swift.read_text())
        self.assertIn("void SetMoved(Action<NXTLocation> handler);", binding.read_text())
        self.assertIn("NXTLocation[] Locations", binding.read_text())
        self.assertIn("Location(double latitude)", facade.read_text())
        self.assertFalse((swift.parent / "Runtime.swift").exists())
        schema["views"][0]["events"][0]["type"] = "Missing"
        result = self.run_generator(schema)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Invalid event", result.stderr)

    def test_bool_properties_and_primitive_events_generate(self):
        schema = {"version": 1, "views": [{
            "name": "Switch",
            "properties": [{"name": "isOn", "type": "bool", "default": True}],
            "events": [{"name": "toggled", "type": "bool"}, {"name": "slid", "type": "double"}],
            "body": "Toggle(\"\", isOn: .constant(model.isOn))",
        }]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("@objc public var isOn: Bool = true", swift)
        self.assertIn("var toggled: ((Bool) -> Void)?", swift)
        self.assertIn("void SetToggled(Action<bool> handler);", binding)
        self.assertIn("void SetSlid(Action<double> handler);", binding)
        self.assertIn("public System.Action<double>? Slid", elements)
        self.assertNotIn("ArgumentNullException.ThrowIfNull(isOn)", (self.root / "src/Microsoft.SwiftUI.Next/NextUI.g.cs").read_text())
        schema["views"][0]["properties"][0]["default"] = "yes"
        result = self.run_generator(schema)
        self.assertNotEqual(result.returncode, 0)

    def test_data_properties_generate_bytes_compared_by_reference(self):
        schema = {"version": 1, "views": [{
            "name": "Picture",
            "properties": [{"name": "data", "type": "data", "default": None}],
            "body": "Text(\"\\(model.data.count)\")",
        }]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("@objc public var data: Data = Data()", swift)
        self.assertIn("NSData Data { get; set; }", binding)
        self.assertIn("public byte[] Data { get; init; } = NextDefaults.PictureData;", elements)
        self.assertIn("!ReferenceEquals(old.Data, Data)", elements)
        self.assertIn("NSData.FromArray(Data)", elements)
        schema["views"][0]["properties"][0]["default"] = "bytes"
        self.assertNotEqual(self.run_generator(schema).returncode, 0)
        schema["views"][0]["properties"][0]["default"] = None
        schema["records"] = [{"name": "Blob", "properties": schema["views"][0]["properties"]}]
        self.assertNotEqual(self.run_generator(schema).returncode, 0)

    def test_managed_record_events_reach_csharp_as_records_with_bytes(self):
        schema = {"version": 1,
                  "records": [{"name": "Pick", "managed": True, "properties": [
                      {"name": "bytes", "type": "data", "default": None},
                      {"name": "contentType", "type": "string", "default": ""}]}],
                  "views": [{"name": "Picker2", "events": [{"name": "picked", "type": "Pick"}], "body": "EmptyView()"}]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("public System.Action<Pick>? Picked", elements)
        self.assertIn("Picked?.Invoke(global::Microsoft.SwiftUI.Next.Elements.Pick.FromNative(value))", elements)
        self.assertIn("Bytes = native.Bytes.ToArray(),", elements)
        self.assertIn("native.Bytes = NSData.FromArray(Bytes);", elements)

    def test_controlled_properties_are_written_on_every_apply(self):
        schema = {"version": 1, "views": [{
            "name": "Dial",
            "properties": [{"name": "value", "type": "double", "default": 0.0, "controlled": True},
                           {"name": "title", "type": "string", "default": ""}],
            "events": [{"name": "changed", "type": "double"}],
            "body": "Text(model.title)",
        }]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        # Compared with the native value on every apply; an equal value is not written (IME-safe).
        self.assertIn("        if (native.Value != Value)\n            native.Value = Value;\n"
                      "        if (old is null || old.Value != Value)", elements)
        self.assertIn("        if (old is null || old.Title != Title)\n        {\n            native.Title = Title;", elements)

    def test_path_views_generate_native_setter_and_element_path(self):
        schema = {"version": 1, "views": [{
            "name": "Stack", "children": True, "path": True,
            "events": [{"name": "pathChanged", "type": "double"}],
            "body": "EmptyView()",
        }]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("public func setPath(_ nodes: [NXTNode]) -> Bool", swift)
        self.assertIn("zip(nodes, path).contains(where: { $0 !== $1 })", swift)
        self.assertIn('[Export("setPath:")]\n    bool SetPath(NXTNode[] path);', binding)
        self.assertIn("public Element[] Path { get; init; } = [];", elements)
        self.assertIn("((NXTStack)node).SetPath(path)", elements)
        if shutil.which("swiftc"):
            parsed = subprocess.run(["swiftc", "-parse", str(self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift")],
                                    capture_output=True, text=True)
            self.assertEqual(parsed.returncode, 0, parsed.stderr)

    def test_elements_use_default_getters_and_unchanged_outputs_are_not_rewritten(self):
        schema = {"version": 1, "views": [
            {"name": "Label", "properties": [{"name": "size", "type": "double", "default": 12.0}],
             "body": "EmptyView()"},
            {"name": "Stack", "children": True, "body": "EmptyView()"},
        ]}
        self.assertEqual(self.run_generator(schema).returncode, 0)
        elements = self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs"
        binding = self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs"
        text = elements.read_text(encoding="utf-8")
        # A default is a getter, so a schema default edit is a Hot Reload method-body edit.
        self.assertIn("public static double LabelSize => 12.0;", text)
        self.assertIn("public double Size { get; init; } = NextDefaults.LabelSize;", text)
        self.assertIn("((NXTStack)node).SetChildren(children)", text)
        self.assertIn('[Export("setChildren:")]', binding.read_text(encoding="utf-8"))
        before = binding.stat().st_mtime_ns
        schema["views"][0]["properties"][0]["default"] = 14.0
        self.assertEqual(self.run_generator(schema).returncode, 0)
        self.assertIn("LabelSize => 14.0;", elements.read_text(encoding="utf-8"))
        # A rewritten binding file forces dotnet watch to restart the app.
        self.assertEqual(binding.stat().st_mtime_ns, before)


if __name__ == "__main__":
    unittest.main()
