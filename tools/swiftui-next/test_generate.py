import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


GENERATOR = Path(__file__).with_name("generate.py")


class GeneratorTests(unittest.TestCase):
    def test_enum_cases_emit_platform_analysis_attributes(self):
        enum = {"name": "Bar", "swiftType": "ToolbarPlacement", "doc": "Toolbar.",
                "cases": [
                    {"name": "automatic", "swift": ".automatic"},
                    {"name": "tabBar", "swift": ".tabBar", "platform": "iOS", "unsupportedOSPlatform": "macos"},
                    {"name": "windowToolbar", "swift": ".windowToolbar", "platform": "macOS", "supportedOSPlatform": "macos"},
                ]}
        schema = self.modifier_schema([], [enum])
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        managed = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text()
        self.assertIn('[global::System.Runtime.Versioning.UnsupportedOSPlatform("macos")]\n    TabBar,', managed)
        self.assertIn('[global::System.Runtime.Versioning.SupportedOSPlatform("macos")]\n    WindowToolbar,', managed)
        enum["cases"][1]["unsupportedOSPlatform"] = 'macos")'
        result = self.run_generator(schema)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("unsupportedOSPlatform must be ios or macos", result.stderr)

    def test_managed_validators_guard_view_record_and_modifier(self):
        result = self.run_generator({
            "version": 1,
            "records": [{"name": "ActionRole", "properties": [
                {"name": "role", "type": "string", "default": "", "managedValidator": "Checks.Role"}
            ]}],
            "views": [{"name": "Control", "body": "EmptyView()", "properties": [
                {"name": "role", "type": "string", "default": "", "managedValidator": "Checks.Role"}
            ]}],
            "modifiers": [{
                "name": "toolbar", "swift": "toolbar(content:)", "doc": "Toolbar content.",
                "managedValidator": "Checks.Toolbar",
                "arguments": [{"name": "items", "type": "content", "label": "content"}],
                "body": "content.toolbar { EmptyView() }",
            }],
        })
        self.assertEqual(result.returncode, 0, result.stderr)
        managed = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertEqual(managed.count("init => _role = Checks.Role(value);"), 2)
        modifiers = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text()
        self.assertLess(modifiers.index("Checks.Toolbar(content);"),
                        modifiers.index("return (T)element.WithModifier(new ToolbarModifier(content));"))

    def test_managed_validator_rejects_source_expressions(self):
        result = self.run_generator({
            "version": 1,
            "views": [{"name": "Control", "body": "EmptyView()", "properties": [
                {"name": "role", "type": "string", "default": "", "managedValidator": "Checks.Role(value)"}
            ]}],
        })
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("managedValidator must be a qualified method name", result.stderr)

    def test_deferred_binding_and_finite_bounds(self):
        result = self.run_generator({
            "version": 1,
            "views": [{
                "name": "BoundDate",
                "properties": [
                    {"name": "selection", "type": "double", "default": 0.0, "finite": True, "deferredControlled": True},
                    {"name": "minimum", "type": "double", "default": None, "nullable": True, "finite": True, "upperBound": "maximum"},
                    {"name": "maximum", "type": "double", "default": None, "nullable": True, "finite": True, "lowerBound": "minimum"},
                ], "body": "EmptyView()",
            }],
        })
        self.assertEqual(result.returncode, 0, result.stderr)
        managed = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("!double.IsFinite(value)", managed)
        self.assertIn("value is { } number && !double.IsFinite(number)", managed)
        self.assertIn("if (value > Maximum) throw new ArgumentException", managed)
        self.assertIn("if (value < Minimum) throw new ArgumentException", managed)
        self.assertIn("internal override void RefreshBindings(NXTNode node)", managed)
        apply, refresh = managed.split("internal override void RefreshBindings")
        self.assertNotIn("if (native.Selection != Selection)", apply)
        self.assertIn("if (native.Selection != Selection)", refresh)

    def test_equatable_object_modifier_keeps_native_object(self):
        result = self.run_generator({
            "version": 1,
            "views": [{"name": "Greeting", "body": "Text(\"hello\")"}],
            "modifiers": [{
                "name": "animation", "variant": "Value", "internal": True,
                "swift": "animation(_:value:)", "doc": "Native value equality.",
                "arguments": [{"name": "value", "type": "NSObject"}],
                "body": "content.animation(nil, value: value)",
            }],
        })
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        managed = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        self.assertIn("let value: NSObject", swift)
        self.assertIn("content.animation(nil, value: value)", swift)
        self.assertIn("global::Foundation.NSObject Value", managed)
        self.assertIn("NXTFactory.ModAnimationValue(Value)", managed)
        self.assertIn("ModAnimationValue(NSObject value)", binding)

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
        self.assertIn('case let model as NXTGreeting: return AnyView(NextModifierChain(model: model, content: AnyView(NXTGreetingView(model: model))))',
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
        self.assertIn("public final class NXTCard: NXTNode, BoxModel, NXTModifiable {", swift)
        self.assertIn("public final class NXTDot: NXTNode, BoxModel, NXTModifiable {", swift)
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
            self.assertIn(f"public final class NXT{name}: NXTNode, CommonModel, NXTModifiable {{", swift)
            self.assertIn(f"content: AnyView(NXT{name}View(model: model).nextCommon(model))))", swift)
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

    def test_records_can_hold_records_and_apple_value_types(self):
        schema = {"version": 1, "records": [
            {"name": "Cam", "properties": [{"name": "center", "type": "CLLocationCoordinate2D", "default": None}]},
            {"name": "Context", "properties": [
                {"name": "camera", "type": "Cam", "default": None},
                {"name": "region", "type": "MKCoordinateRegion", "default": None},
                {"name": "rect", "type": "MKMapRect", "default": None}]}],
            "views": [{"name": "Globe2", "events": [{"name": "changed", "type": "Context"}], "body": "EmptyView()"}]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("@objc public var camera: NXTCam = NXTCam()", swift)
        self.assertIn("@objc public var rect: MKMapRect = MKMapRect()", swift)
        self.assertIn('[Export("camera", ArgumentSemantic.Strong)]', binding)
        self.assertIn("global::MapKit.MKCoordinateRegion Region { get; set; }", binding)
        self.assertIn("public static global::CoreLocation.CLLocationCoordinate2D CamCenter => default;", elements)
        # The nested record is managed with its container, so the event value converts as a whole.
        self.assertIn("native.Camera = Camera.ToNative();", elements)
        self.assertIn("Camera = Cam.FromNative(native.Camera),", elements)
        self.assertIn("internal static Cam FromNative(NXTCam native)", elements)
        # A record cannot hold itself, and value types and records are for records only.
        schema["records"][0]["properties"].append({"name": "self", "type": "Cam", "default": None})
        result = self.run_generator(schema)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Record cycle: Cam -> Cam", result.stderr)
        schema["records"][0]["properties"][-1] = {"name": "back", "type": "Context", "default": None}
        result = self.run_generator(schema)
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("Record cycle: Cam -> Context -> Cam", result.stderr)
        schema["records"][0]["properties"].pop()
        schema["views"][0]["properties"] = [{"name": "rect", "type": "MKMapRect", "default": None}]
        self.assertNotEqual(self.run_generator(schema).returncode, 0)

    def test_record_fields_count_structs_by_size_and_nested_records_once(self):
        schema = {"version": 1, "records": [
            {"name": "Cam", "properties": [
                {"name": "center", "type": "CLLocationCoordinate2D", "default": None},
                {"name": "title", "type": "string", "default": ""}]},
            {"name": "Context", "properties": [
                {"name": "camera", "type": "Cam", "default": None},
                {"name": "region", "type": "MKCoordinateRegion", "default": None},
                {"name": "rect", "type": "MKMapRect", "default": None}]}],
            "views": [{"name": "Globe3", "events": [{"name": "changed", "type": "Context"}], "body": "EmptyView()"}]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()

        def to_native_body(record):
            start = elements.index(f"internal NXT{record} ToNative()")
            return [line.strip() for line in elements[start:elements.index("return native;", start)].splitlines()]

        # G2: a struct field is counted by its unmanaged size, directly after its setter.
        context = to_native_body("Context")
        for field in ("Region", "Rect"):
            setter = context.index(f"native.{field} = {field};")
            self.assertEqual(context[setter + 1], f"NextDiagnostics.CountRecordStruct({field});")
        cam = to_native_body("Cam")
        setter = cam.index("native.Center = Center;")
        self.assertEqual(cam[setter + 1], "NextDiagnostics.CountRecordStruct(Center);")
        setter = cam.index("native.Title = Title;")
        self.assertEqual(cam[setter + 1], "NextDiagnostics.CountRecordField(Title);")
        # A nested record is counted by its own ToNative, so the container does not count it again.
        self.assertIn("native.Camera = Camera.ToNative();", context)
        self.assertFalse([line for line in context if "Count" in line and "Camera" in line])
        self.assertEqual(sum("Count" in line for line in context), 2)

    def test_module_enums_and_event_records_reach_csharp_as_public_types(self):
        core = {"version": 1, "enums": [{"name": "Edge", "doc": "Edge.", "swiftType": "Edge.Set",
                                          "cases": [{"name": "top", "swift": ".top"}]}],
                "views": [{"name": "Label2", "body": "EmptyView()"}]}
        (self.root / "core.json").write_text(json.dumps(core), encoding="utf-8")
        module = {"version": 1, "module": {
            "core": "core.json", "factory": "NXTGeoFactory", "defaults": "NextGeoDefaults",
            "nativeNamespace": "Geo.Native",
            "outputs": {"swift": "geo/Views.g.swift", "binding": "geo/Api.g.cs", "elements": "geo/Elements.g.cs"}},
            "enums": [{"name": "Speed", "doc": "Speed.", "swiftType": "Speed",
                       "cases": [{"name": "slow", "swift": ".slow"}, {"name": "fast", "swift": ".fast"}]}],
            "records": [{"name": "Spot", "properties": [{"name": "latitude", "type": "double", "default": 0.0}]}],
            "views": [{"name": "Globe", "properties": [
                {"name": "speed", "type": "string", "enum": "Speed", "default": "slow"}],
                "events": [{"name": "moved", "type": "Spot"}], "body": "EmptyView()"}]}
        result = self.run_generator(module)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "geo/Views.g.swift").read_text()
        elements = (self.root / "geo/Elements.g.cs").read_text()
        self.assertIn("func nextEnumSpeed(_ value: String) -> Speed {", swift)
        self.assertNotIn("nextEnumEdge", swift)
        self.assertIn("public enum Speed", elements)
        # The enum spec class is named for the module, so two modules cannot collide.
        self.assertIn("internal static class NextGeoEnumSpecs", elements)
        self.assertNotIn("public enum Edge", elements)
        self.assertIn("native.Speed = sentSpeed;", elements)
        # The event gets the public record, not the native NXTSpot object.
        self.assertIn("public System.Action<Spot>? Moved", elements)
        self.assertIn("Spot.FromNative(value)", elements)
        self.assertNotIn("Action<NXTSpot>", elements)
        module["enums"][0]["name"] = "Edge"
        module["views"][0]["properties"][0]["enum"] = "Edge"
        result = self.run_generator(module)
        self.assertNotEqual(result.returncode, 0)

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
        # Each native write is counted once (NextDiagnostics), only when it is written; each native read too.
        self.assertIn("        NextDiagnostics.CountRead();\n"
                      "        if (native.Value != Value)\n        {\n            native.Value = Value;\n"
                      "            NextDiagnostics.CountSet(Value);\n        }\n"
                      "        if (old is null || old.Value != Value)\n        {\n            changed.Add(\"value\");", elements)
        self.assertIn("        if (old is null || old.Title != Title)\n        {\n            var sentTitle = Title;\n"
                      "            native.Title = sentTitle;\n            NextDiagnostics.CountSet(sentTitle);", elements)
        views = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        self.assertIn("    var body: some View {\n        let _ = nextCountBody(model.key)\n", views)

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

    def test_label_slot_generates_native_label_and_element_label(self):
        schema = {"version": 1, "views": [
            {"name": "Picker", "children": True, "label": True, "body": "EmptyView()"},
            {"name": "Badge", "properties": [{"name": "label", "type": "string", "default": ""}], "body": "EmptyView()"},
        ]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text()
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text()
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text()
        self.assertIn("@objc public var label: [NXTNode] = []", swift)
        self.assertIn('[Export("label", ArgumentSemantic.Copy)]\n    NXTNode[] Label { get; set; }', binding)
        self.assertIn("internal override Element[]? LabelElements => Label;", elements)
        self.assertIn("((NXTPicker)node).Label = label;", elements)
        clash = {"version": 1, "views": [{"name": "Picker", "label": True, "body": "EmptyView()",
                                           "properties": [{"name": "label", "type": "string", "default": ""}]}]}
        self.assertNotEqual(self.run_generator(clash).returncode, 0)

    def modifier_schema(self, modifiers, enums=None):
        schema = {
            "version": 1,
            "views": [{"name": "Label", "properties": [{"name": "value", "type": "string", "default": ""},
                                                        {"name": "padding", "type": "double", "default": 0}],
                       "body": "Text(verbatim: model.value)"},
                      {"name": "Dot", "body": "EmptyView()"}],
            "modifiers": modifiers,
        }
        if enums is not None:
            schema["enums"] = enums
        return schema

    def test_modifiers_generate_ordered_chain_classes_factories_and_extensions(self):
        enums = [{"name": "Alignment", "swiftType": "Alignment", "doc": "Alignment.",
                  "cases": [{"name": "center", "swift": ".center"}, {"name": "leading", "swift": ".leading"}]},
                 {"name": "PrimitiveButtonStyle", "doc": "Styles.",
                  "cases": [{"name": "automatic", "swift": ".automatic"}, {"name": "plain", "swift": ".plain"},
                            {"name": "insetGrouped", "swift": ".insetGrouped", "platform": "iOS"},
                            {"name": "checkbox", "swift": ".checkbox", "platform": "macOS"}]}]
        modifiers = [
            {"name": "padding", "variant": "Length", "swift": "padding(_ length: CGFloat)", "doc": "Pads.",
             "arguments": [{"name": "length", "type": "double"}], "body": "content.padding(length)"},
            {"name": "frame", "swift": "frame(width:height:alignment:)", "doc": "Frames.",
             "arguments": [{"name": "width", "type": "double?", "default": None},
                           {"name": "alignment", "type": "Alignment", "default": "center"}],
             "body": "content.frame(width: width, alignment: alignment)"},
            {"name": "background", "swift": "background(_:in:)", "doc": "Fills.",
             "arguments": [{"name": "style", "type": "ShapeStyle"}, {"name": "shape", "type": "Shape", "label": "in"}],
             "body": "content.background(style, in: shape)"},
            {"name": "buttonStyle", "swift": "buttonStyle(_:)", "doc": "Styles.",
             "arguments": [{"name": "style", "type": "PrimitiveButtonStyle"}], "body": "content.buttonStyle($style)"},
            {"name": "hidden", "swift": "hidden()", "doc": "Hides.", "arguments": [], "body": "content.hidden()"},
            {"name": "lineLimit", "swift": "lineLimit(_ number: Int?)", "doc": "Limits.",
             "arguments": [{"name": "number", "type": "int?"}], "body": "content.lineLimit(number)"},
        ]
        result = self.run_generator(self.modifier_schema(modifiers, enums))
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text(encoding="utf-8")
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text(encoding="utf-8")
        csharp = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        self.assertIn("final class NXTModPaddingLength: NXTModifier {", swift)
        self.assertIn("return AnyView(content.padding(length))", swift)
        self.assertIn("let width: CGFloat? = self.width.isNaN ? nil : CGFloat(self.width)", swift)
        self.assertIn("let alignment = nextEnumAlignment(self.alignment)", swift)
        self.assertIn('case "plain": return AnyView(content.buttonStyle(.plain))', swift)
        self.assertIn("default: return AnyView(content.buttonStyle(.automatic))", swift)
        # An iOS-only style case compiles only on iOS; macOS uses the default case.
        self.assertIn('#if os(iOS)\n        case "insetGrouped": return AnyView(content.buttonStyle(.insetGrouped))\n        #endif', swift)
        self.assertIn('#if os(macOS)\n        case "checkbox": return AnyView(content.buttonStyle(.checkbox))\n        #endif', swift)
        self.assertIn("    override init() {", swift)
        self.assertIn("@objc(modBackgroundWithStyle:shape:)", swift)
        self.assertIn("@objc(modHidden)", swift)
        self.assertIn('[Static, Export("modFrameWithWidth:alignment:")]', binding)
        self.assertIn("NXTModifier ModFrame(double width, string alignment);", binding)
        self.assertIn('[Export("modifiers", ArgumentSemantic.Copy)]', binding)
        self.assertIn("ShapeStyle style, global::Microsoft.SwiftUI.Next.Elements.Shape @in)", csharp)
        self.assertIn("double? width = null, global::Microsoft.SwiftUI.Next.Elements.Alignment alignment = "
                      "global::Microsoft.SwiftUI.Next.Elements.Alignment.Center)", csharp)
        self.assertIn("NXTFactory.ModFrame(Width ?? double.NaN, Alignment.Spec())", csharp)
        self.assertIn("return (T)element.WithModifier(new PaddingLengthModifier(length));", csharp)
        # Label has a Padding property, so the Padding method cannot be called on it.
        self.assertIn("hides this method on Label", csharp)
        self.assertIn("((NXTDot)node).Modifiers = modifiers;", elements)
        # A null int crosses the transport as Int.min, so lineLimit(nil) stays "no limit".
        self.assertIn("let number: Int? = self.number == Int.min ? nil : self.number", swift)
        self.assertIn("NXTFactory.ModLineLimit(Number is { } numberValue ? (nint)numberValue : nint.MinValue)", csharp)
        if shutil.which("swiftc"):
            parsed = subprocess.run(["swiftc", "-parse", str(self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift")],
                                    capture_output=True, text=True)
            self.assertEqual(parsed.returncode, 0, parsed.stderr)

    def test_action_arguments_route_to_the_current_element_and_are_not_compared(self):
        modifiers = [{"name": "onTapGesture", "variant": "Count", "swift": "onTapGesture(count:perform:)",
                      "doc": "Taps.", "arguments": [{"name": "count", "type": "int"}, {"name": "perform", "type": "action"}],
                      "body": "content.onTapGesture(count: count, perform: perform)"}]
        result = self.run_generator(self.modifier_schema(modifiers))
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text(encoding="utf-8")
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text(encoding="utf-8")
        csharp = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        self.assertIn("init(count: Int, perform: @escaping () -> Void) {", swift)
        self.assertIn("public static func modOnTapGestureCount(count: Int, perform: @escaping () -> Void)", swift)
        self.assertIn("NXTModifier ModOnTapGestureCount(nint count, Action perform);", binding)
        self.assertIn("target.Action<OnTapGestureCountModifier>(modifier => modifier.Perform)", csharp)
        self.assertIn("public bool Equals(OnTapGestureCountModifier? other) => other is not null && other.Count == Count;", csharp)
        self.assertIn("ArgumentNullException.ThrowIfNull(perform);", csharp)
        bad = dict(modifiers[0], arguments=[{"name": "perform", "type": "action", "default": None}])
        self.assertNotEqual(self.run_generator(self.modifier_schema([bad])).returncode, 0)
        if shutil.which("swiftc"):
            parsed = subprocess.run(["swiftc", "-parse", str(self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift")],
                                    capture_output=True, text=True)
            self.assertEqual(parsed.returncode, 0, parsed.stderr)

    def test_enum_action_values_cross_as_case_names(self):
        enums = [{"name": "AccessibilityAdjustmentDirection", "swiftType": "AccessibilityAdjustmentDirection", "doc": "Direction.",
                  "cases": [{"name": "increment", "swift": ".increment"}, {"name": "decrement", "swift": ".decrement"}]}]
        modifiers = [{"name": "accessibilityAdjustableAction", "swift": "accessibilityAdjustableAction(_:)", "doc": "Adjusts.",
                      "arguments": [{"name": "action", "type": "action(AccessibilityAdjustmentDirection)"}],
                      "body": "content.accessibilityAdjustableAction { action(nextEnumNameAccessibilityAdjustmentDirection($0)) }"}]
        result = self.run_generator(self.modifier_schema(modifiers, enums))
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text(encoding="utf-8")
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text(encoding="utf-8")
        csharp = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        self.assertIn("init(action: @escaping (String) -> Void) {", swift)
        self.assertIn("func nextEnumNameAccessibilityAdjustmentDirection(_ value: AccessibilityAdjustmentDirection) -> String {", swift)
        self.assertIn('    if value == .decrement { return "decrement" }', swift)
        self.assertIn("NXTModifier ModAccessibilityAdjustableAction(Action<string> action);", binding)
        self.assertIn("System.Action<global::Microsoft.SwiftUI.Next.Elements.AccessibilityAdjustmentDirection> action)", csharp)
        self.assertIn('"decrement" => global::Microsoft.SwiftUI.Next.Elements.AccessibilityAdjustmentDirection.Decrement,', csharp)
        self.assertIn("target.Action<AccessibilityAdjustableActionModifier, string>(modifier => value => "
                      "{ if (NextEnumSpecs.ParseAccessibilityAdjustmentDirection(value) is { } parsed) modifier.Action(parsed); "
                      "else NextDiagnostics.UnknownValue(target.Key, \"AccessibilityAdjustmentDirection\", value, "
                      "\"increment, decrement\", \"no action\"); })", csharp)
        self.assertNotIn("key=(none)", csharp)
        unknown = dict(modifiers[0], arguments=[{"name": "action", "type": "action(Missing)"}])
        self.assertNotEqual(self.run_generator(self.modifier_schema([unknown], enums)).returncode, 0)

    def test_internal_modifiers_have_no_public_method_and_use_callbacks(self):
        modifiers = [{"name": "reader", "swift": "(adapter)", "doc": "Reads.", "internal": True,
                      "arguments": [{"name": "action", "type": "action(string)"}],
                      "body": "content.onChange(of: 0) { action(\"x\") }"}]
        result = self.run_generator(self.modifier_schema(modifiers))
        self.assertEqual(result.returncode, 0, result.stderr)
        csharp = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        self.assertIn("internal sealed record ReaderModifier(System.Action<string> Action) : Modifier", csharp)
        self.assertIn("target.Callback<ReaderModifier, string>(modifier => modifier.Action)", csharp)
        self.assertNotIn("public static T Reader<T>(", csharp)
        bad = dict(modifiers[0], internal="yes")
        self.assertNotEqual(self.run_generator(self.modifier_schema([bad])).returncode, 0)

    @unittest.skipUnless(shutil.which("dotnet"), "requires the .NET SDK")
    def test_unknown_adjustable_action_name_is_diagnosed_and_dropped(self):
        enums = [{"name": "AccessibilityAdjustmentDirection", "swiftType": "AccessibilityAdjustmentDirection", "doc": "Direction.",
                  "cases": [{"name": "increment", "swift": ".increment"}, {"name": "decrement", "swift": ".decrement"}]}]
        modifiers = [{"name": "accessibilityAdjustableAction", "swift": "accessibilityAdjustableAction(_:)", "doc": "Adjusts.",
                      "arguments": [{"name": "action", "type": "action(AccessibilityAdjustmentDirection)"}],
                      "body": "content.accessibilityAdjustableAction { action(nextEnumNameAccessibilityAdjustmentDirection($0)) }"}]
        result = self.run_generator(self.modifier_schema(modifiers, enums))
        self.assertEqual(result.returncode, 0, result.stderr)
        project = self.root / "probe"
        project.mkdir()
        (project / "Probe.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
            '<TargetFramework>net11.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings>'
            '<Nullable>enable</Nullable></PropertyGroup><ItemGroup>'
            '<Compile Include="../src/Microsoft.SwiftUI.Next/Modifiers.g.cs" />'
            '</ItemGroup></Project>', encoding="utf-8")
        # Execute the generated adapter and parser unchanged with a captured native callback.
        (project / "Program.cs").write_text("""
using Microsoft.SwiftUI.Next.Elements;
var modifier = new AccessibilityAdjustableActionModifier(value => Console.WriteLine($"ACTION:{value}"));
modifier.ToNative(new ModifierTarget(modifier, "stepper.key"));
var action = Microsoft.SwiftUI.Next.Native.NXTFactory.Action!;
action("increment");
action("decrement");
action("futureDirection");

namespace Microsoft.SwiftUI.Next.Elements
{
    public abstract record Modifier
    {
        internal abstract Microsoft.SwiftUI.Next.Native.NXTModifier ToNative(ModifierTarget target);
        internal abstract long PayloadBytes { get; }
    }
    internal readonly record struct ModifierTarget(Modifier Modifier, string Key)
    {
        internal Action<TValue> Action<T, TValue>(Func<T, Action<TValue>> select) where T : Modifier =>
            select((T)Modifier);
    }
    public class Element
    {
        internal Element WithModifier(Modifier modifier) => this;
    }
}
namespace Microsoft.SwiftUI.Next
{
    // The generated Spec() default arm (G5) calls this; it is not used on the parse path.
    internal static class NextDiagnostics
    {
        internal static string UnknownEnum(string type, int value, string fallback) => fallback;
        internal static void UnknownValue(string key, string property, string? value, string accepted, string fallback) =>
            Console.WriteLine($"NEXT_PROPERTY_ERROR key={key} property={property} value={value} error=Unknown " +
                $"fix=Use one of: {accepted}. The native view uses {fallback}.");
    }
}
namespace Microsoft.SwiftUI.Next.Native
{
    public class NXTModifier { }
    internal static class NXTFactory
    {
        internal static Action<string>? Action;
        internal static NXTModifier ModAccessibilityAdjustableAction(Action<string> action)
        {
            Action = action;
            return new();
        }
    }
}
""", encoding="utf-8")
        run = subprocess.run(["dotnet", "run", "--project", str(project), "-v", "q"],
                             capture_output=True, text=True, check=False)
        self.assertEqual(run.returncode, 0, run.stdout + run.stderr)
        self.assertEqual([line for line in run.stdout.splitlines() if line.startswith("ACTION:")],
                         ["ACTION:Increment", "ACTION:Decrement"])
        diagnostics = [line for line in run.stdout.splitlines() if line.startswith("NEXT_PROPERTY_ERROR ")]
        self.assertEqual(diagnostics, [
            "NEXT_PROPERTY_ERROR key=stepper.key property=AccessibilityAdjustmentDirection "
            "value=futureDirection error=Unknown fix=Use one of: increment, decrement. "
            "The native view uses no action.",
        ], run.stdout)

    def test_content_arguments_are_last_and_get_a_content_only_overload(self):
        enums = [{"name": "HorizontalEdge", "swiftType": "HorizontalEdge", "doc": "Edge.",
                  "cases": [{"name": "leading", "swift": ".leading"}, {"name": "trailing", "swift": ".trailing"}]}]
        good = {"name": "swipeActions", "swift": "swipeActions(edge:allowsFullSwipe:content:)", "doc": "Swipes.",
                "arguments": [{"name": "edge", "type": "HorizontalEdge", "default": "trailing"},
                              {"name": "allowsFullSwipe", "type": "bool", "default": True},
                              {"name": "actions", "type": "content", "label": "content"}],
                "body": "content.swipeActions(edge: edge, allowsFullSwipe: allowsFullSwipe) { ForEach(actions, id: \\.key) { nextRender($0) } }"}
        result = self.run_generator(self.modifier_schema([good], enums))
        self.assertEqual(result.returncode, 0, result.stderr)
        csharp = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        self.assertIn("target.Slot()", csharp)
        self.assertIn("public static T SwipeActions<T>(this T element, params global::Microsoft.SwiftUI.Next.Elements.Element[] content)", csharp)
        self.assertIn("new SwipeActionsModifier(global::Microsoft.SwiftUI.Next.Elements.HorizontalEdge.Trailing, true, content)", csharp)
        arguments = good["arguments"]
        for bad in (arguments[2:] + arguments[:2],
                    arguments[:2] + [dict(arguments[2], default=None)],
                    arguments + [dict(arguments[2], name="more")]):
            result = self.run_generator(self.modifier_schema([dict(good, arguments=bad)], enums))
            self.assertNotEqual(result.returncode, 0, bad)

    def test_enum_and_nullable_view_properties_map_to_swiftui_values(self):
        enums = [{"name": "HorizontalAlignment", "swiftType": "HorizontalAlignment", "doc": "Alignment.",
                  "cases": [{"name": "center", "swift": ".center"},
                            {"name": "leading", "swift": ".leading", "doc": "Use .center <soon>."}]}]
        schema = self.modifier_schema([], enums)
        schema["views"][1] = {"name": "Column", "children": True, "properties": [
            {"name": "alignment", "type": "string", "enum": "HorizontalAlignment", "default": "center"},
            {"name": "spacing", "type": "double", "nullable": True, "default": None}],
            "body": "VStack(alignment: nextEnumHorizontalAlignment(model.alignment), spacing: model.spacing.isNaN ? nil : model.spacing) { EmptyView() }"}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text(encoding="utf-8")
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        self.assertIn('@objc public var alignment: String = "center"', swift)
        self.assertIn("@objc public var spacing: Double = .nan", swift)
        self.assertIn("public static HorizontalAlignment ColumnAlignment => HorizontalAlignment.Center;", elements)
        self.assertIn("public static double? ColumnSpacing => null;", elements)
        modifiers = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        # A case doc becomes an XML remark; the case has no [Obsolete].
        self.assertIn("    /// <summary>SwiftUI <c>.leading</c>.</summary>\n    /// <remarks>\n"
                      "    /// Use .center &lt;soon&gt;.\n    /// </remarks>\n    Leading,", modifiers)
        # The counter gets the sent value: the spec string, and NaN for null.
        self.assertIn("var sentAlignment = Alignment.Spec();\n            native.Alignment = sentAlignment;\n"
                      "            NextDiagnostics.CountSet(sentAlignment);", elements)
        self.assertIn("var sentSpacing = Spacing ?? double.NaN;\n            native.Spacing = sentSpacing;\n"
                      "            NextDiagnostics.CountSet(sentSpacing);", elements)
        for bad in ({"name": "alignment", "type": "string", "enum": "HorizontalAlignment", "default": "top"},
                    {"name": "alignment", "type": "string", "enum": "Missing", "default": "center"},
                    {"name": "spacing", "type": "string", "nullable": True, "default": None},
                    {"name": "spacing", "type": "double", "default": None}):
            schema["views"][1]["properties"] = [bad]
            self.assertNotEqual(self.run_generator(schema).returncode, 0, bad)

    def test_unknown_enum_and_string_values_give_a_diagnostic(self):
        # G5: a value outside the schema gives a C# diagnostic line; the native body uses its default.
        enums = [{"name": "HorizontalAlignment", "swiftType": "HorizontalAlignment", "doc": "Alignment.",
                  "cases": [{"name": "center", "swift": ".center"}, {"name": "leading", "swift": ".leading"}]}]
        schema = self.modifier_schema([], enums)
        schema["views"][1] = {"name": "Picker", "properties": [
            {"name": "style", "type": "string", "default": "menu", "values": ["menu", "inline"]}],
            "body": "EmptyView()"}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        modifiers = (self.root / "src/Microsoft.SwiftUI.Next/Modifiers.g.cs").read_text(encoding="utf-8")
        self.assertIn('            NextDiagnostics.CountSet(sentStyle);\n'
                      '            if (sentStyle is not ("menu" or "inline")) NextDiagnostics.UnknownValue('
                      'Key, "Picker.Style", sentStyle, "menu, inline", "menu");\n', elements)
        self.assertIn('        _ => NextDiagnostics.UnknownEnum("HorizontalAlignment", (int)value, "center"),\n', modifiers)
        self.assertNotIn('_ => "center"', modifiers)
        for bad in ({"name": "style", "type": "string", "default": "wheel", "values": ["menu"]},
                    {"name": "style", "type": "string", "default": "menu", "values": []},
                    {"name": "style", "type": "string", "default": "menu", "values": ["menu", "menu"]},
                    {"name": "style", "type": "bool", "default": False, "values": [False]},
                    {"name": "style", "type": "string", "enum": "HorizontalAlignment", "default": "center",
                     "values": ["center"]}):
            schema["views"][1]["properties"] = [bad]
            self.assertNotEqual(self.run_generator(schema).returncode, 0, bad)

    def test_schema_strings_with_a_swift_default_branch_list_their_values(self):
        # G5: a free string that the Swift body switches on (or compares with a literal) has a default
        # branch for other values, so the schema lists the accepted values and C# names a bad value.
        import re
        schema = json.loads((GENERATOR.parents[2] / "schemas/next-views.json").read_text(encoding="utf-8"))
        missing = []
        for view in schema["views"]:
            text = json.dumps(view)
            for prop in view.get("properties", []):
                if prop["type"] != "string" or "enum" in prop:
                    continue
                name = re.escape(prop["name"])
                if any(re.search(pattern % name, text) for pattern in
                       (r'switch model\.%s\b', r'model\.%s == \\"', r'next\w*Style\(model\.%s\)')) \
                        and "values" not in prop:
                    missing.append(f"{view['name']}.{prop['name']}")
        self.assertEqual(missing, [])

    def test_split_view_gauge_and_photos_picker_styles_give_a_keyed_diagnostic_once(self):
        # G5: these styles are checked as other styles are. The check is in the changed-value branch,
        # so an unknown value gives one line with the element key when it changes, not on each render.
        schema = json.loads((GENERATOR.parents[2] / "schemas/next-views.json").read_text(encoding="utf-8"))
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        styles = {"SplitView": ["automatic", "balanced", "prominentDetail"],
                  "Gauge": ["ring", "circular", "circularCapacity", "linear"],
                  "PhotosPicker": ["", "automatic", "bordered", "borderedProminent", "borderless", "plain"]}
        for view, values in styles.items():
            pattern = " or ".join(json.dumps(value) for value in values)
            self.assertIn("        if (old is null || old.Style != Style)\n        {\n"
                          "            var sentStyle = Style;\n"
                          "            native.Style = sentStyle;\n"
                          "            NextDiagnostics.CountSet(sentStyle);\n"
                          f'            if (sentStyle is not ({pattern})) NextDiagnostics.UnknownValue('
                          f'Key, "{view}.Style", sentStyle, ', elements, view)

    def test_analyzer_closed_values_agree_with_schema_values(self):
        # G5: NEXT1003 (compile time) and the generated UnknownValue check (run time) must accept the same
        # strings. Otherwise a value that compiles clean is reported as unknown when the app runs.
        import re
        root = GENERATOR.parents[2]
        schema = json.loads((root / "schemas/next-views.json").read_text(encoding="utf-8"))
        analyzer = (root / "src/Microsoft.SwiftUI.Next.Analyzers/NextTypingAnalyzer.cs").read_text(encoding="utf-8")
        closed = {(view, prop): re.findall(r'"([^"]*)"', values) for view, prop, values in re.findall(
            r'\[\("(\w+)", "(\w+)"\)\] = \[([^\]]*)\]', analyzer)}
        compared, different = [], []
        for view in schema["views"]:
            for prop in view.get("properties", []):
                key = (view["name"], prop["name"][0].upper() + prop["name"][1:])
                if "values" in prop and key in closed:
                    compared.append(key)
                    if sorted(prop["values"]) != sorted(closed[key]):
                        different.append((key, prop["values"], closed[key]))
        self.assertIn(("PhotosPicker", "Style"), compared)
        self.assertEqual(different, [])

    def test_enum_properties_give_their_diagnostic_the_element_key(self):
        # G5: Apply opens a diagnostic scope with the key, so an undefined enum value names its element.
        enums = [{"name": "HorizontalAlignment", "swiftType": "HorizontalAlignment", "doc": "Alignment.",
                  "cases": [{"name": "center", "swift": ".center"}, {"name": "leading", "swift": ".leading"}]}]
        schema = self.modifier_schema([], enums)
        schema["views"][1] = {"name": "Stack", "properties": [
            {"name": "alignment", "type": "string", "enum": "HorizontalAlignment", "default": "center"}],
            "body": "EmptyView()"}
        schema["views"].append({"name": "Caption", "properties": [{"name": "text", "type": "string", "default": ""}],
                                "body": "EmptyView()"})
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        stack = elements[elements.index("class Stack"):elements.index("class Caption")]
        self.assertIn("        var old = previous as Stack;\n"
                      "        using var diagnosticScope = NextDiagnostics.Property(Key);\n", stack)
        self.assertNotIn("NextDiagnostics.Property", elements[elements.index("class Caption"):])

    def test_layout_flag_adds_a_delegate_that_changes_only_when_the_layout_is_not_equal(self):
        schema = {"version": 1, "views": [
            {"name": "Flow", "children": True, "layout": True, "body": "NextLayoutHost(delegate: model.layout) { EmptyView() }"}]}
        result = self.run_generator(schema)
        self.assertEqual(result.returncode, 0, result.stderr)
        swift = (self.root / "native/MicrosoftSwiftUINext/Sources/MicrosoftSwiftUINext/Views.g.swift").read_text(encoding="utf-8")
        binding = (self.root / "src/Microsoft.SwiftUI.Next/Native/ApiDefinition.g.cs").read_text(encoding="utf-8")
        elements = (self.root / "src/Microsoft.SwiftUI.Next/Elements.g.cs").read_text(encoding="utf-8")
        self.assertIn("@objc public var layout: NXTLayoutDelegate?", swift)
        self.assertIn("INXTLayoutDelegate Layout { get; set; }", binding)
        self.assertIn("public Layout? Layout { get; init; }", elements)
        self.assertIn("!Equals(before.Layout, Layout)", elements)
        self.assertIn("new LayoutBridge(Layout)", elements)
        schema["views"][0]["properties"] = [{"name": "layout", "type": "string", "default": ""}]
        self.assertNotEqual(self.run_generator(schema).returncode, 0)

    def test_invalid_modifiers_are_rejected(self):
        good = {"name": "zIndex", "swift": "zIndex(_:)", "doc": "Orders.",
                "arguments": [{"name": "value", "type": "double"}], "body": "content.zIndex(value)"}
        cases = [
            # The body must be one SwiftUI call chain on the content, not added behavior.
            dict(good, body="Color.red.onTapGesture { }"),
            dict(good, arguments=[{"name": "value", "type": "Unknown"}]),
            dict(good, arguments=[{"name": "a", "type": "double", "default": 0}, {"name": "value", "type": "double"}]),
            dict(good, arguments=[{"name": "value", "type": "bool?"}]),
            dict(good, arguments=[{"name": "element", "type": "double"}]),
        ]
        for modifier in cases:
            result = self.run_generator(self.modifier_schema([modifier]))
            self.assertNotEqual(result.returncode, 0, modifier)
        duplicate = self.run_generator(self.modifier_schema([good, good]))
        self.assertNotEqual(duplicate.returncode, 0)
        everywhere = dict(good, name="value", body="content.zIndex(value)")
        schema = self.modifier_schema([everywhere])
        schema["views"][1]["properties"] = [{"name": "value", "type": "string", "default": ""}]
        diagnostic = self.run_generator(schema).stderr
        self.assertIn("cannot be called", diagnostic)
        self.assertIn("partial collision, keep the SwiftUI name", diagnostic)
        self.assertIn("hiddenOn remark", diagnostic)
        self.assertIn("full collision, use the With prefix", diagnostic)
        self.assertIn("schema name withValue", diagnostic)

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
