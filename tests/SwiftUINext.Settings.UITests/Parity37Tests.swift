import XCTest

// .37 generic adapter probes. The expected values come from the plain SwiftUI probe app
// (PlainProbeTests, the same Swift code), not from Next.
final class Parity37Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    // onGeometryChange G1-G3 (-NextScreen p37geo; plain: PlainProbeTests.test13GeometryChange).
    func test1GeometryChange() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p37geo"])
        XCTAssertTrue(app.staticTexts["g1.text"].waitForExistence(timeout: 15))
        let out = GeoProbe.run(app)
        for line in out { print("NEXT_GEO \(line)") }
        GeoProbe.check(out)
        shot("p37-geo")
    }

    // Environment E1-E7 (-NextScreen p37env; plain: PlainProbeTests.test14Environment). Next also shows
    // the render count of each reader: one render at start (no second render for the native report),
    // and one more render only for the readers whose value changes.
    func test2Environment() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p37env"])
        XCTAssertTrue(app.staticTexts["e1.value"].waitForExistence(timeout: 15))
        let start = EnvProbe.ids.map { "\($0)=\(app.staticTexts[$0 + ".renders"].label)" }
        let out = EnvProbe.run(app)
        for line in out { print("NEXT_ENV \(line)") }
        let end = EnvProbe.ids.map { "\($0)=\(app.staticTexts[$0 + ".renders"].label)" }
        print("NEXT_ENV renders start \(start.joined(separator: " "))")
        print("NEXT_ENV renders end \(end.joined(separator: " "))")
        EnvProbe.check(out)
        XCTAssertEqual(start, EnvProbe.ids.map { "\($0)=1" })
        XCTAssertEqual(end, ["e1=2", "e2=1", "e3=1", "e4=2", "e5=2", "e6=1", "e7=1"])
        shot("p37-env")
    }

    // ScaledMetric M1-M5 (-NextScreen p37scaled). The expected values are measured in plain SwiftUI
    // (PlainProbeTests.test15ScaledMetric, @ScaledMetric(relativeTo:)).
    func test3ScaledMetric() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p37scaled"])
        XCTAssertTrue(app.staticTexts["m1.value"].waitForExistence(timeout: 15))
        let out = ScaledProbe.run(app)
        for line in out { print("NEXT_SCALED \(line)") }
        XCTAssertEqual(out, ["before m1 = 40.00", "before m2 = 34.67", "before m3 = 46.67", "before m4 = 41.33",
                             "before m5 = 40.00", "after m5 = 112.67"])
        shot("p37-scaled")
    }

    // ButtonStyle B1-B5 (-NextScreen p37btnstyle). The expected values are measured in plain SwiftUI
    // (PlainProbeTests.test16ButtonStyle, the same ProbeStyle in Swift).
    func test4ButtonStyle() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p37btnstyle"])
        XCTAssertTrue(app.buttons["b1"].waitForExistence(timeout: 15))
        let out = BtnProbe.run(app)
        for line in out { print("NEXT_BTN \(line)") }
        XCTAssertEqual(out, [
            "b1 label = Tap, enabled, none", "b1 enabled = true", "b1 frame = 0.0,178.7,166.7,44.3",
            "b2 label = Off, disabled, none", "b2 enabled = false", "b2 frame = 0.0,231.0,167.0,44.3",
            "b3 label = Delete, enabled, destructive", "b3 enabled = true", "b3 frame = 0.0,283.3,236.0,44.3",
            "b4 label = Inner, enabled, none", "b4 enabled = true", "b4 frame = 0.0,335.7,177.7,44.3",
            "start taps=0 presses=0", "B1 tap taps=1 presses=1", "B1 press taps=2 presses=2",
            "B2 tap taps=2 presses=2", "B4 tap taps=12", "b1 frame after = 0.0,178.7,166.7,44.3",
        ])
        shot("p37-btnstyle")
    }

    // Layout adapter L1-L4 (-NextScreen p37layout; plain: PlainProbeTests.test17Layout).
    func test5Layout() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p37layout"])
        XCTAssertTrue(app.buttons["l.wide"].waitForExistence(timeout: 15))
        let out = LayoutProbe.run(app)
        for line in out { print("NEXT_LAYOUT \(line)") }
        XCTAssertEqual(out.filter { $0.contains(" size = ") || $0.contains(" rows = ") }, [
            "L1 size = 299.3x263.7", "L1 rows = 11", "L2 size = 199.0x458.3", "L2 rows = 19",
            "L3 size = 196.7x596.7", "L3 rows = 20", "L4 size = 311.3x323.7", "L4 rows = 11",
        ])
        shot("p37-layout")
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
    static let ids = ["b1", "b2", "b3", "b4"]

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
