import XCTest

// .36 modifier-order probes O1-O6 (-SwiftUIScreen p36order). The expected values come from the plain
// SwiftUI probe (PlainProbeTests.test8ModifierOrder, the same Swift code), not from Microsoft.SwiftUI.
final class Parity36Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    func test1ModifierOrderMatchesPlainSwiftUI() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p36order"])
        XCTAssertTrue(app.staticTexts["o1.text"].waitForExistence(timeout: 15))
        RunLoop.current.run(until: Date().addingTimeInterval(1))
        shot("p36-order")
        for line in SwiftUIOrderProbe.measure(app) { print(line) }
        let o1 = SwiftUIOrderProbe.insetValues(app, "o1", SwiftUIOrderProbe.red)
        let o2 = SwiftUIOrderProbe.insetValues(app, "o2", SwiftUIOrderProbe.red)
        let o3 = SwiftUIOrderProbe.box(app.staticTexts["o3.text"].frame.insetBy(dx: -110, dy: -40), SwiftUIOrderProbe.blue)
        let o4 = SwiftUIOrderProbe.box(app.staticTexts["o4.text"].frame.insetBy(dx: -110, dy: -12), SwiftUIOrderProbe.blue)
        let o5 = SwiftUIOrderProbe.insetValues(app, "o5", SwiftUIOrderProbe.red)
        // Plain: O1 inset 20 (padding inside the background); O2 inset 0 (padding outside).
        for v in o1 { XCTAssertEqual(v, 20, accuracy: 1, "O1") }
        for v in o2 { XCTAssertEqual(v, 0, accuracy: 1, "O2") }
        // Plain: O3 border on the 200x60 frame; O4 border at the text size, not 200x60.
        XCTAssertEqual(o3.width, 200, accuracy: 1, "O3"); XCTAssertEqual(o3.height, 60, accuracy: 1, "O3")
        XCTAssertLessThan(o4.width, 150, "O4 border stays at the text size")
        XCTAssertLessThan(o4.height, 40, "O4 border stays at the text size")
        // Plain: O5 inset 12 (capsule inside the outer padding 8).
        for v in o5 { XCTAssertEqual(v, 12, accuracy: 1, "O5") }
        // Plain: O6 inner 38.7x20.3, outer 43.3x20.3 (the identifier names the text, not the padding).
        let inner = app.staticTexts["o6.inner"].frame, outer = app.descendants(matching: .any)["o6.outer"].firstMatch.frame
        XCTAssertEqual(inner.height, 20.3, accuracy: 1, "O6 inner"); XCTAssertEqual(outer.height, 20.3, accuracy: 1, "O6 outer")
    }

    // .36 onTapGesture probes T1-T4 (-SwiftUIScreen p36tap). The same taps as PlainProbeTests.test10TapGesture.
    func test2TapGestureMatchesPlainSwiftUI() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p36tap"])
        XCTAssertTrue(app.staticTexts["t.count"].waitForExistence(timeout: 15))
        let results = SwiftUITapProbe.run(app) { x, y in
            app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: x, dy: y)).tap()
        }
        for line in results { print("MSUI_TAP \(line)") }
        XCTAssertEqual(results.map { $0.components(separatedBy: " = ")[1] }, SwiftUITapProbe.expected)
        shot("p36-tap")
    }
}

/// A copy of PlainProbeTests TapProbe: the same taps at the same spots.
enum SwiftUITapProbe {
    /// The plain SwiftUI values (PlainProbeTests.test10TapGesture), not values from Microsoft.SwiftUI.
    static let expected = ["Taps: 1", "Taps: 2", "Taps: 12", "Taps: 112", "Taps: 1112", "Taps: 1112", "Taps: 11112"]

    static func run(_ app: XCUIApplication, tapAt: (CGFloat, CGFloat) -> Void) -> [String] {
        func value() -> String {
            RunLoop.current.run(until: Date().addingTimeInterval(0.8))
            // SwiftUI Text("\(Int)") adds a grouping separator; compare the number only.
            return app.staticTexts["t.count"].label.replacingOccurrences(of: ",", with: "")
        }
        var out: [String] = []
        let t1 = app.staticTexts["t1.text"].frame, t2 = app.staticTexts["t2.text"].frame
        let t3 = app.staticTexts["t3.text"].frame, t4 = app.staticTexts["t4.text"]
        tapAt(t1.midX, t1.midY); out.append("T1 text = \(value())")
        tapAt(t1.minX - 15, t1.midY); out.append("T1 padding (no content shape) = \(value())")
        tapAt(t2.minX - 15, t2.midY); out.append("T2 padding (content shape) = \(value())")
        app.buttons["t3.button"].tap(); out.append("T3 child button = \(value())")
        tapAt(t3.maxX + 15, t3.midY); out.append("T3 container padding = \(value())")
        t4.tap(); RunLoop.current.run(until: Date().addingTimeInterval(0.6)); out.append("T4 single tap on count 2 = \(value())")
        t4.doubleTap(); out.append("T4 double tap = \(value())")
        return out
    }
}

enum SwiftUIOrderProbe {
    /// Bounding box in points of the pixels that match `match`, inside `area`.
    static func box(_ area: CGRect, _ match: (UInt8, UInt8, UInt8) -> Bool) -> CGRect {
        let image = XCUIScreen.main.screenshot().image
        guard let cg = image.cgImage else { return .null }
        let scale = CGFloat(cg.width) / image.size.width
        let w = cg.width, h = cg.height
        var data = [UInt8](repeating: 0, count: w * h * 4)
        CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        var minX = Int.max, minY = Int.max, maxX = -1, maxY = -1
        for y in max(0, Int(area.minY * scale))..<min(h, Int(area.maxY * scale)) {
            for x in max(0, Int(area.minX * scale))..<min(w, Int(area.maxX * scale)) {
                let i = (y * w + x) * 4
                if match(data[i], data[i + 1], data[i + 2]) {
                    minX = min(minX, x); minY = min(minY, y); maxX = max(maxX, x); maxY = max(maxY, y)
                }
            }
        }
        if maxX < 0 { return .null }
        return CGRect(x: CGFloat(minX) / scale, y: CGFloat(minY) / scale,
                      width: CGFloat(maxX - minX + 1) / scale, height: CGFloat(maxY - minY + 1) / scale)
    }
    static func f(_ v: CGFloat) -> String { String(format: "%.1f", v) }
    static func insets(_ t: CGRect, _ b: CGRect) -> String {
        if b.isNull { return "none" }
        return "inset=(\(f(t.minX - b.minX)),\(f(t.minY - b.minY)),\(f(b.maxX - t.maxX)),\(f(b.maxY - t.maxY))) size=\(f(b.width))x\(f(b.height))"
    }
    static let red: (UInt8, UInt8, UInt8) -> Bool = { $0 > 200 && $1 < 60 && $2 < 60 }
    static let blue: (UInt8, UInt8, UInt8) -> Bool = { $0 < 60 && $1 < 60 && $2 > 200 }
    static func insetValues(_ app: XCUIApplication, _ id: String, _ match: (UInt8, UInt8, UInt8) -> Bool) -> [CGFloat] {
        let t = app.staticTexts["\(id).text"].frame
        let b = box(t.insetBy(dx: -110, dy: -40), match)
        if b.isNull { return [.infinity] }
        return [t.minX - b.minX, t.minY - b.minY, b.maxX - t.maxX, b.maxY - t.maxY]
    }
    static func measure(_ app: XCUIApplication) -> [String] {
        var out: [String] = []
        for (id, m) in [("o1", red), ("o2", red), ("o3", blue), ("o4", blue), ("o5", red)] {
            let t = app.staticTexts["\(id).text"].frame
            out.append("ORDER \(id) text=\(f(t.width))x\(f(t.height)) \(insets(t, box(t.insetBy(dx: -110, dy: -40), m)))")
        }
        let inner = app.staticTexts["o6.inner"].frame, outer = app.descendants(matching: .any)["o6.outer"].firstMatch.frame
        out.append("ORDER o6 inner=\(f(inner.width))x\(f(inner.height)) outer=\(f(outer.width))x\(f(outer.height))")
        return out
    }
}
