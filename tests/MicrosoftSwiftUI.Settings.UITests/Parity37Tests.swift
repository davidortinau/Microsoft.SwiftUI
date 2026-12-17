import XCTest

// .37 generic adapter probes. The expected values come from the plain SwiftUI probe app
// (PlainProbeTests, the same Swift code), not from Microsoft.SwiftUI.
final class Parity37Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    // onGeometryChange G1-G3 (-SwiftUIScreen p37geo; plain: PlainProbeTests.test13GeometryChange).
    func test1GeometryChange() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37geo"])
        XCTAssertTrue(app.staticTexts["g1.text"].waitForExistence(timeout: 15))
        let out = GeoProbe.run(app)
        for line in out { print("MSUI_GEO \(line)") }
        GeoProbe.check(out)
        shot("p37-geo")
    }

    // Environment E1-E7 (-SwiftUIScreen p37env; plain: PlainProbeTests.test14Environment). Microsoft.SwiftUI also shows
    // the render count of each reader: one render at start (no second render for the native report),
    // and one more render only for the readers whose value changes.
    func test2Environment() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37env"])
        XCTAssertTrue(app.staticTexts["e1.value"].waitForExistence(timeout: 15))
        let start = EnvProbe.ids.map { "\($0)=\(app.staticTexts[$0 + ".renders"].label)" }
        let out = EnvProbe.run(app)
        for line in out { print("MSUI_ENV \(line)") }
        let end = EnvProbe.ids.map { "\($0)=\(app.staticTexts[$0 + ".renders"].label)" }
        print("MSUI_ENV renders start \(start.joined(separator: " "))")
        print("MSUI_ENV renders end \(end.joined(separator: " "))")
        EnvProbe.check(out)
        XCTAssertEqual(start, EnvProbe.ids.map { "\($0)=1" })
        let late = EnvProbe.late(app)
        print("MSUI_ENV \(late)")
        XCTAssertEqual(late, EnvProbe.lateExpected)
        XCTAssertEqual(end, ["e1=2", "e2=1", "e3=1", "e4=2", "e5=2", "e6=1", "e7=1"])
        shot("p37-env")
    }

    // ScaledMetric M1-M5 (-SwiftUIScreen p37scaled). The expected values are measured in plain SwiftUI
    // (PlainProbeTests.test15ScaledMetric, @ScaledMetric(relativeTo:)).
    func test3ScaledMetric() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37scaled"])
        XCTAssertTrue(app.staticTexts["m1.value"].waitForExistence(timeout: 15))
        let out = ScaledProbe.run(app)
        for line in out { print("MSUI_SCALED \(line)") }
        XCTAssertEqual(out, ScaledProbe.expected)
        shot("p37-scaled")
    }

    // ButtonStyle B1-B5 (-SwiftUIScreen p37btnstyle). The expected values are measured in plain SwiftUI
    // (PlainProbeTests.test16ButtonStyle, the same ProbeStyle in Swift).
    func test4ButtonStyle() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37btnstyle"])
        XCTAssertTrue(app.buttons["b1"].waitForExistence(timeout: 15))
        let out = BtnProbe.run(app)
        for line in out { print("MSUI_BTN \(line)") }
        XCTAssertEqual(out, BtnProbe.expected)
        let dim = BtnProbe.dim(app)
        for line in dim { print("MSUI_BTN \(line)") }
        XCTAssertEqual(dim, BtnProbe.dimExpected)
        shot("p37-btnstyle")
    }

    // Layout adapter L1-L4 (-SwiftUIScreen p37layout; plain: PlainProbeTests.test17Layout).
    func test5Layout() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37layout"])
        XCTAssertTrue(app.buttons["l.wide"].waitForExistence(timeout: 15))
        let out = LayoutProbe.run(app)
        for line in out { print("MSUI_LAYOUT \(line)") }
        XCTAssertEqual(out.filter { $0.contains(" size = ") || $0.contains(" rows = ") }, [
            "L1 size = 299.3x263.7", "L1 rows = 11", "L2 size = 199.0x458.3", "L2 rows = 19",
            "L3 size = 196.7x596.7", "L3 rows = 20", "L4 size = 311.3x323.7", "L4 rows = 11",
        ])
        shot("p37-layout")
    }

    func test6Extras() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37extras"])
        XCTAssertTrue(app.buttons["x.hide"].waitForExistence(timeout: 15))
        let out = ExtrasProbe.run(app)
        for line in out { print("MSUI_EXTRAS \(line)") }
        ExtrasProbe.verify(out)
        shot("p37-extras")
        // R1: a C#-only Environment before OnTapGesture moves its chain index; taps still count.
        let taps = app.staticTexts["r1.taps"]
        taps.tap()
        app.buttons["r1.shift"].tap()
        taps.tap()
        app.buttons["r1.shift"].tap()
        taps.tap()
        RunLoop.current.run(until: Date().addingTimeInterval(0.5))
        print("MSUI_EXTRAS R1 \(taps.label)")
        XCTAssertEqual(taps.label, "chainTaps=3")
        let keyboard = ExtrasProbe.keyboard(app)
        for line in keyboard { print("MSUI_EXTRAS \(line)") }
        XCTAssertEqual(keyboard, ExtrasProbe.keyboardExpected)
        shot("p37-extras-keyboard")
    }

    // Y1-Y3: a symbol with no color or size inherits the parent foreground style, font and tint.
    func test7Symbol() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p37symbol"])
        XCTAssertTrue(app.staticTexts["y.end"].waitForExistence(timeout: 15))
        let out = SymbolProbe.run(app)
        for line in out { print("MSUI_SYMBOL \(line)") }
        XCTAssertEqual(out, SymbolProbe.expected)
        shot("p37-symbol")
    }
}

/// The G1-G3 geometry checks. The same code is in PlainProbeTests and Parity37Tests.
enum GeoProbe {
    /// G1 the padded size, G2 the global frame against the accessibility frame, G3 the size after a change.
    static func run(_ app: XCUIApplication) -> [String] {
        func label(_ id: String) -> String { app.staticTexts[id].label }
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        settle()
        var out = ["G1 size = \(label("g.size"))", "G1 text = \(fmt(app.staticTexts["g1.text"].frame.size))"]
        let ax = app.staticTexts["g2.text"].frame
        out.append("G2 frame = \(label("g.frame"))")
        out.append("G2 ax = \(String(format: "%.1f,%.1f,%.1f,%.1f", ax.minX, ax.minY, ax.width, ax.height))")
        app.buttons["g.grow"].tap(); settle()
        out.append("G3 size = \(label("g.size"))")
        out.append("G3 text = \(fmt(app.staticTexts["g1.text"].frame.size))")
        return out
    }

    static func fmt(_ s: CGSize) -> String { String(format: "%.1fx%.1f", s.width, s.height) }

    /// The padded size is the text size plus 10 on each side.
    static func check(_ out: [String]) {
        func value(_ prefix: String) -> String { out.first { $0.hasPrefix(prefix) }!.components(separatedBy: " = ")[1] }
        func size(_ s: String) -> (Double, Double) { let p = s.split(separator: "x").map { Double($0)! }; return (p[0], p[1]) }
        for g in ["G1", "G3"] {
            let reported = size(value("\(g) size")), text = size(value("\(g) text"))
            XCTAssertEqual(reported.0, text.0 + 20, accuracy: 1, "\(g) width"); XCTAssertEqual(reported.1, text.1 + 20, accuracy: 1, "\(g) height")
        }
        XCTAssertNotEqual(value("G1 size"), value("G3 size"), "G3 reports again after the change")
        let frame = value("G2 frame").split(separator: ",").map { Double($0)! }, ax = value("G2 ax").split(separator: ",").map { Double($0)! }
        for i in 0..<4 { XCTAssertEqual(frame[i], ax[i], accuracy: 1, "G2 \(i)") }
    }
}

/// The E1-E7 environment checks. The same code is in PlainProbeTests and Parity37Tests.
enum EnvProbe {
    static let ids = ["e1", "e2", "e3", "e4", "e5", "e6", "e7"]

    /// E8: a first environment read in a later body keeps the view identity (focus and text stay).
    static func late(_ app: XCUIApplication) -> String {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        let field = app.textFields["e8.field"]
        field.tap(); settle()
        field.typeText("abc"); settle()
        app.buttons["e8.read"].tap(); settle()
        let focus = (field.value(forKey: "hasKeyboardFocus") as? Bool) ?? false
        return "E8 value = \(app.staticTexts["e8.value"].label) field = \(field.value as? String ?? "") focus = \(focus) keyboard = \(app.keyboards.count)"
    }

    static let lateExpected = "E8 value = scheme=light field = abc focus = true keyboard = 1"

    static func run(_ app: XCUIApplication) -> [String] {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        settle()
        var out = ids.map { "before \($0) = \(app.staticTexts[$0 + ".value"].label)" }
        let a = app.staticTexts["e3.a"].frame, b = app.staticTexts["e3.b"].frame
        out.append("before e3.order = \(a.minX > b.minX ? "A right of B" : "A left of B")")
        out.append("before e2.text = \(String(format: "%.1fx%.1f", app.staticTexts["e2.text"].frame.width, app.staticTexts["e2.text"].frame.height))")
        app.buttons["e.toggle"].tap(); settle()
        out += ids.map { "after \($0) = \(app.staticTexts[$0 + ".value"].label)" }
        return out
    }

    /// The expected values are the SwiftUI semantics, measured in the plain app.
    static func check(_ out: [String]) {
        let expected = [
            "before e1 = scheme=dark", "before e2 = size=xxxLarge", "before e3 = direction=rightToLeft locale=fr_FR",
            "before e4 = accent=green", "before e5 = accent=green", "before e6 = accent=inner", "before e7 = scheme=light",
            "before e3.order = A right of B",
            "after e1 = scheme=light", "after e4 = accent=purple", "after e5 = accent=purple", "after e6 = accent=inner",
            "after e7 = scheme=light",
        ]
        for line in expected { XCTAssertTrue(out.contains(line), "missing: \(line)") }
    }
}

/// The M1-M5 ScaledMetric checks. The same code is in PlainProbeTests and Parity37Tests.
enum ScaledProbe {
    static let ids = ["m1", "m2", "m3", "m4", "m5"]
    /// The measured plain SwiftUI values (@ScaledMetric(relativeTo:)).
    static let expected = ["before m1 = 40.00", "before m2 = 34.67", "before m3 = 46.67", "before m4 = 41.33",
                           "before m5 = 40.00", "after m5 = 112.67"]

    static func run(_ app: XCUIApplication) -> [String] {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        settle()
        var out = ids.map { "before \($0) = \(app.staticTexts[$0 + ".value"].label)" }
        app.buttons["m.toggle"].tap(); settle()
        out.append("after m5 = \(app.staticTexts["m5.value"].label)")
        return out
    }
}

/// The B1-B5 ButtonStyle checks. The same code is in PlainProbeTests and Parity37Tests.
enum BtnProbe {
    static let ids = ["b1", "b2", "b3", "b4", "b5"]

    /// D1: the pixels of an enabled (b1) and a disabled (b2) button with the custom style at rest: a
    /// background pixel inside the padding, and the darkest pixel (the label text). An added disabled dim
    /// makes both lighter.
    // Measured in plain SwiftUI: a disabled custom ButtonStyle gets no system dim.
    static let dimExpected = ["D1 b1 bg = 0,136,255 darkest = 0,0,0", "D1 b2 bg = 0,136,255 darkest = 0,0,0"]

    static func dim(_ app: XCUIApplication) -> [String] {
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let pixels = ExtrasProbe.Pixels()
        return ["b1", "b2"].map { id in
            let f = app.buttons[id].frame
            let bg = pixels.rgb(CGPoint(x: f.minX + 4, y: f.minY + 4))
            var dark = (255, 255, 255)
            for y in stride(from: f.minY + 2, to: f.maxY - 2, by: 1.0 / pixels.scale) {
                for x in stride(from: f.minX + 2, to: f.maxX - 2, by: 1.0 / pixels.scale) {
                    let c = pixels.rgb(CGPoint(x: x, y: y))
                    if c.0 + c.1 + c.2 < dark.0 + dark.1 + dark.2 { dark = c }
                }
            }
            return "D1 \(id) bg = \(bg.0),\(bg.1),\(bg.2) darkest = \(dark.0),\(dark.1),\(dark.2)"
        }
    }
    /// The measured plain SwiftUI values (the same ProbeStyle in Swift).
    static let expected = [
        "b1 label = Tap, enabled, none", "b1 enabled = true", "b1 frame = 0.0,178.7,166.7,44.3",
        "b2 label = Off, disabled, none", "b2 enabled = false", "b2 frame = 0.0,231.0,167.0,44.3",
        "b3 label = Delete, enabled, destructive", "b3 enabled = true", "b3 frame = 0.0,283.3,236.0,44.3",
        "b4 label = Inner, enabled, none", "b4 enabled = true", "b4 frame = 35.0,335.7,178.0,44.3",
        "b5 label = Remove, enabled, destructive", "b5 enabled = true", "b5 frame = 0.0,388.0,248.0,44.3",
        "start taps=0 presses=0", "B1 tap taps=1 presses=1", "B1 press taps=2 presses=2",
        "B2 tap taps=2 presses=2", "B4 tap taps=12", "b1 frame after = 0.0,178.7,166.7,44.3",
    ]

    static func run(_ app: XCUIApplication) -> [String] {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        func rect(_ r: CGRect) -> String { String(format: "%.1f,%.1f,%.1f,%.1f", r.minX, r.minY, r.width, r.height) }
        settle()
        var out: [String] = []
        for id in ids {
            let b = app.buttons[id]
            out.append("\(id) label = \(b.label)")
            out.append("\(id) enabled = \(b.isEnabled)")
            out.append("\(id) frame = \(rect(b.frame))")
        }
        out.append("start \(app.staticTexts["b.taps"].label) \(app.staticTexts["b.presses"].label)")
        app.buttons["b1"].tap(); settle()
        out.append("B1 tap \(app.staticTexts["b.taps"].label) \(app.staticTexts["b.presses"].label)")
        app.buttons["b1"].press(forDuration: 1.2); settle()
        out.append("B1 press \(app.staticTexts["b.taps"].label) \(app.staticTexts["b.presses"].label)")
        app.buttons["b2"].coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.5)).tap(); settle()
        out.append("B2 tap \(app.staticTexts["b.taps"].label) \(app.staticTexts["b.presses"].label)")
        app.buttons["b4"].tap(); settle()
        out.append("B4 tap \(app.staticTexts["b.taps"].label)")
        out.append("b1 frame after = \(rect(app.buttons["b1"].frame))")
        return out
    }
}

/// The L1-L4 FlowLayout checks. The same code is in PlainProbeTests and Parity37Tests.
enum LayoutProbe {
    /// L1 width 320, L2 width 200, L3 200 with spacing 10, L4 320 with spacing 10. Each state gives the
    /// container size and the frame of each of the 30 chips.
    static func run(_ app: XCUIApplication) -> [String] {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        func state(_ name: String) -> [String] {
            settle()
            var out = ["\(name) size = \(app.staticTexts["l.size"].label)"]
            var rows = Set<String>()
            for i in 0..<30 {
                let f = app.staticTexts["c\(i)"].frame
                rows.insert(String(format: "%.1f", f.minY))
                out.append(String(format: "\(name) c\(i) = %.1f,%.1f,%.1f,%.1f", f.minX, f.minY, f.width, f.height))
            }
            out.append("\(name) rows = \(rows.count)")
            return out
        }
        var out = state("L1")
        app.buttons["l.wide"].tap(); out += state("L2")
        app.buttons["l.spacing"].tap(); out += state("L3")
        app.buttons["l.wide"].tap(); out += state("L4")
        return out
    }
}

/// The T, C and S checks of the .37 additions. The same code is in PlainProbeTests and Parity37Tests.
enum ExtrasProbe {
    static func run(_ app: XCUIApplication) -> [String] {
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        func bar() -> String {
            let two = app.tabBars.buttons["Two"]
            return "tabBar=\(app.tabBars.firstMatch.exists) two.exists=\(two.exists) two.hittable=\(two.exists && two.isHittable)"
        }
        settle()
        var out = ["T1 \(bar())"]
        let pixels = Pixels()
        func row(_ from: String, _ to: String) -> CGRect {
            let a = app.staticTexts[from].frame, b = app.staticTexts[to].frame
            return CGRect(x: 0, y: a.maxY + 1, width: pixels.width, height: b.minY - a.maxY - 2)
        }
        let gray: (Int, Int, Int) -> Bool = { abs($0 - 230) < 12 && abs($1 - 230) < 12 && abs($2 - 230) < 12 }
        for (name, from, to) in [("C1", "x.c1", "x.c2"), ("C2", "x.c2", "x.s1")] {
            let area = row(from, to)
            let box = pixels.box(area) { !gray($0, $1, $2) && !($0 > 245 && $1 > 245 && $2 > 245) }
            if box.isNull { out.append("\(name) none"); continue }
            let c = pixels.rgb(CGPoint(x: box.midX, y: box.midY))
            out.append("\(name) size = \(f(box.width))x\(f(box.height)) overlap = \(c.0),\(c.1),\(c.2)")
        }
        for (name, from, to) in [("S1", "x.s1", "x.s2"), ("S2", "x.s2", "x.s3"), ("S3", "x.s3", "x.end")] {
            let area = row(from, to)
            let card = pixels.box(area) { $0 > 245 && $1 > 245 && $2 > 245 }
            let red = pixels.box(area) { $0 > 200 && $1 < 70 && $2 < 70 }
            if card.isNull || red.isNull { out.append("\(name) card=\(card.isNull ? "none" : "ok") red=\(red.isNull ? "none" : "ok")"); continue }
            // Inset by the corner radius: the offset shadow shows in the transparent rounded corners.
            let inside = pixels.count(card.insetBy(dx: 12, dy: 12)) { $0 > 200 && $1 < 70 && $2 < 70 }
            out.append("\(name) card = \(f(card.width))x\(f(card.height)) redBelow = \(f(red.maxY - card.maxY)) redOnCard = \(inside > 0)")
        }
        app.buttons["x.hide"].tap(); settle()
        out.append("T2 \(bar())")
        app.buttons["x.hide"].tap(); settle()
        out.append("T3 \(bar())")
        return out
    }

    /// The measured plain SwiftUI values (PlainProbeTests.test18Extras). Sizes allow 1 pt for the
    /// antialiased edges; colors, the shadow position and the bar state are exact.
    static func verify(_ out: [String]) {
        func line(_ prefix: String) -> String { out.first { $0.hasPrefix(prefix + " ") } ?? "\(prefix) missing" }
        func size(_ text: String, _ key: String) -> (CGFloat, CGFloat) {
            guard let r = text.range(of: key + " = ") else { return (-1, -1) }
            let parts = text[r.upperBound...].split(separator: " ")[0].split(separator: "x")
            return (CGFloat(Double(parts[0]) ?? -1), CGFloat(Double(parts[1]) ?? -1))
        }
        XCTAssertEqual(line("T1"), "T1 tabBar=true two.exists=true two.hittable=true")
        XCTAssertEqual(line("T2"), "T2 tabBar=false two.exists=false two.hittable=false")
        XCTAssertEqual(line("T3"), "T3 tabBar=true two.exists=true two.hittable=true")
        for (name, overlap) in [("C1", "121,57,185"), ("C2", "114,114,242")] {
            let text = line(name), s = size(text, "size")
            XCTAssertTrue(text.hasSuffix("overlap = \(overlap)"), text)
            XCTAssertEqual(s.0, 90, accuracy: 1, text); XCTAssertEqual(s.1, 60, accuracy: 1, text)
        }
        for (name, below, onCard) in [("S1", "5.7", false), ("S2", "5.7", true), ("S3", "6.0", false)] {
            let text = line(name), s = size(text, "card")
            XCTAssertTrue(text.hasSuffix("redBelow = \(below) redOnCard = \(onCard)"), text)
            XCTAssertEqual(s.0, 108.3, accuracy: 1, text); XCTAssertEqual(s.1, 72.7, accuracy: 1, text)
        }
    }

    static let keyboardExpected = ["K1 keyboard=1 key1=true keyDot=true keyA=false keyCount=12"]

    /// K1: keyboardType(.decimalPad). Run it last: the keyboard covers the lower part of the page.
    static func keyboard(_ app: XCUIApplication) -> [String] {
        app.textFields["k1"].tap()
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        let keys = app.keyboards.keys
        return ["K1 keyboard=\(app.keyboards.count) key1=\(keys["1"].exists) keyDot=\(keys["."].exists) keyA=\(keys["A"].exists || keys["a"].exists) keyCount=\(keys.count)"]
    }

    static func f(_ v: CGFloat) -> String { String(format: "%.1f", v) }

    /// One screenshot as RGBA bytes, read in points.
    struct Pixels {
        let data: [UInt8]
        let w: Int, h: Int, scale: CGFloat
        var width: CGFloat { CGFloat(w) / scale }
        init() {
            let image = XCUIScreen.main.screenshot().image
            let cg = image.cgImage!
            scale = CGFloat(cg.width) / image.size.width
            w = cg.width; h = cg.height
            var bytes = [UInt8](repeating: 0, count: w * h * 4)
            CGContext(data: &bytes, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                      space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
                .draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
            data = bytes
        }
        func rgb(_ p: CGPoint) -> (Int, Int, Int) {
            let i = (Int(p.y * scale) * w + Int(p.x * scale)) * 4
            return (Int(data[i]), Int(data[i + 1]), Int(data[i + 2]))
        }
        private func each(_ area: CGRect, _ body: (Int, Int, Int, Int, Int) -> Void) {
            for y in max(0, Int(area.minY * scale))..<max(0, min(h, Int(area.maxY * scale))) {
                for x in max(0, Int(area.minX * scale))..<max(0, min(w, Int(area.maxX * scale))) {
                    let i = (y * w + x) * 4
                    body(x, y, Int(data[i]), Int(data[i + 1]), Int(data[i + 2]))
                }
            }
        }
        func box(_ area: CGRect, _ match: (Int, Int, Int) -> Bool) -> CGRect {
            var minX = Int.max, minY = Int.max, maxX = -1, maxY = -1
            each(area) { x, y, r, g, b in
                if match(r, g, b) { minX = min(minX, x); minY = min(minY, y); maxX = max(maxX, x); maxY = max(maxY, y) }
            }
            if maxX < 0 { return .null }
            return CGRect(x: CGFloat(minX) / scale, y: CGFloat(minY) / scale,
                          width: CGFloat(maxX - minX + 1) / scale, height: CGFloat(maxY - minY + 1) / scale)
        }
        func count(_ area: CGRect, _ match: (Int, Int, Int) -> Bool) -> Int {
            var n = 0
            each(area) { _, _, r, g, b in if match(r, g, b) { n += 1 } }
            return n
        }
    }
}

/// Y1-Y3: the symbol glyph in each row (not the gray page and not the blue button). The same code is in
/// PlainProbeTests and Parity37Tests.
enum SymbolProbe {
    /// The measured plain SwiftUI values (PlainProbeTests.test19Symbol).
    static let expected = [
        "Y1 glyph = 22.0x21.0 center = 255,255,255",
        "Y2 glyph = 37.3x35.7 center = 255,0,0",
        "Y3 glyph = 18.7x18.0 center = 255,0,0",
    ]
    static func run(_ app: XCUIApplication) -> [String] {
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let pixels = ExtrasProbe.Pixels()
        var out: [String] = []
        for (name, from, to) in [("Y1", "y.1", "y.2"), ("Y2", "y.2", "y.3"), ("Y3", "y.3", "y.end")] {
            let a = app.staticTexts[from].frame, b = app.staticTexts[to].frame
            let area = CGRect(x: 0, y: a.maxY + 1, width: pixels.width, height: b.minY - a.maxY - 2)
            let glyph = pixels.box(area) { r, g, bl in
                let gray = abs(r - 230) < 20 && abs(g - 230) < 20 && abs(bl - 230) < 20
                let blue = r < 40 && g < 40 && bl > 215
                return !gray && !blue
            }
            if glyph.isNull { out.append("\(name) none"); continue }
            let c = pixels.rgb(CGPoint(x: glyph.midX, y: glyph.midY))
            out.append("\(name) glyph = \(ExtrasProbe.f(glyph.width))x\(ExtrasProbe.f(glyph.height)) center = \(c.0),\(c.1),\(c.2)")
        }
        return out
    }
}
