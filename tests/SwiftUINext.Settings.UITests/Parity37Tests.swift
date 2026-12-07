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
