import XCTest

// .38 probes. The expected values come from the plain SwiftUI probe app (PlainProbeTests, the same
// Swift code), not from Microsoft.SwiftUI.
final class Parity38Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    // H1: the choose-own dashboard tree (-SwiftUIScreen p38hang; plain: PlainProbeTests.test20HangLazy and
    // test21HangVStack, both push in about 1.5 s). A tile tap disables the tiles, adds a spinner at
    // the end of the scroll content and then pushes a page. Plain SwiftUI does not hang.
    func test1DashboardTileTapPushes() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38hang"])
        XCTAssertTrue(app.buttons["h.tile.1"].waitForExistence(timeout: 15))
        app.buttons["See All"].tap()
        let tile = app.buttons["h.tile.12"]
        for _ in 0..<6 where !(tile.isHittable && tile.frame.maxY < app.frame.maxY - 120) { app.swipeUp(velocity: .slow) }
        let start = Date()
        tile.tap()
        let pushed = app.staticTexts["h.pushed"].waitForExistence(timeout: 20)
        print("MSUI_HANG pushed=\(pushed) seconds=\(String(format: "%.1f", Date().timeIntervalSince(start)))")
        shot("p38-hang")
        XCTAssertTrue(pushed)
    }

    // G1: VGrid default cell alignment (-SwiftUIScreen p38grid; plain: PlainProbeTests.test22GridAlign,
    // a plain LazyVGrid centres each cell in its column: red.minX 78.7, blue.minX 283.7).
    func test2GridAlign() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38grid"])
        XCTAssertTrue(app.otherElements["g.grid"].waitForExistence(timeout: 15))
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let area = CGRect(x: 0, y: 0, width: 500, height: 300)
        let red = SwiftUIOrderProbe.box(area) { r, g, b in r > 200 && g < 40 && b < 40 }
        let blue = SwiftUIOrderProbe.box(area) { r, g, b in r < 40 && g < 40 && b > 200 }
        print("MSUI_GRID red.minX=\(red.minX) blue.minX=\(blue.minX)")
        shot("p38-grid")
        XCTAssertEqual(red.minX, 78.7, accuracy: 0.5)
        XCTAssertEqual(blue.minX, 283.7, accuracy: 0.5)
    }

    // H1 with the app shell (-SwiftUIScreen p38tab): Tabs with minimize on scroll down, the dashboard
    // scrolled down (minimized bar), then a tile pushes an activity that loads in a Scroll that hides
    // the tab bar and then changes to a bounded board page (SentenceStudio Matching).
    func test3TabShellTilePushes() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38tab"])
        XCTAssertTrue(app.buttons["h.tile.1"].waitForExistence(timeout: 15))
        app.buttons["See All"].tap()
        let tile = app.buttons["h.tile.8"]
        for _ in 0..<6 where !(tile.isHittable && tile.frame.maxY < app.frame.maxY - 120) { app.swipeUp(velocity: .slow) }
        shot("p38-tab-before")
        let start = Date()
        tile.tap()
        let ready = app.staticTexts["t.status"].waitForExistence(timeout: 20)
        print("MSUI_TABHANG ready=\(ready) seconds=\(String(format: "%.1f", Date().timeIntervalSince(start)))")
        shot("p38-tab-after")
        XCTAssertTrue(ready)
    }

    // B1: .Brightness(0.08) (-SwiftUIScreen p38bright; plain: PlainProbeTests.test24Brightness, the same squares in Swift).
    func test4Brightness() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38bright"])
        XCTAssertTrue(app.staticTexts["b.grey"].waitForExistence(timeout: 15))
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let out = PixelProbe.row(app)
        print("MSUI_BRIGHT \(out)")
        shot("p38-bright")
        XCTAssertEqual(out, "b.grey=128,128,128 b.grey.b=148,148,148 b.blue=51,102,204 b.blue.b=71,122,224", "the same pixels as plain SwiftUI")
    }

    // H3: HStack(Text, Spacer, Circle) with a long Text (-SwiftUIScreen p38hstack; plain:
    // PlainProbeTests.test25HStackSpacer row t0).
    func test5HStackSpacer() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38hstack"])
        let t = app.staticTexts["hs.t0"]
        XCTAssertTrue(t.waitForExistence(timeout: 15))
        print("MSUI_HSTACK t0=\(Int(t.frame.width.rounded()))x\(Int(t.frame.height.rounded()))")
        // t4: the Spacer inside a Group (a Group modifier applies to each child in SwiftUI).
        let t4 = app.staticTexts["hs.t4"].frame
        print("MSUI_HSTACK t4=\(Int(t4.width.rounded()))x\(Int(t4.height.rounded()))")
        XCTAssertEqual("\(Int(t4.width.rounded()))x\(Int(t4.height.rounded()))", "219x24", "plain row t4")
        // t5: a child of a Group keeps its own layoutPriority.
        let t5a = app.staticTexts["hs.t5a"].frame, t5 = app.staticTexts["hs.t5"].frame
        let out5 = "t5a=\(Int(t5a.width.rounded()))x\(Int(t5a.height.rounded())) t5=\(Int(t5.width.rounded()))x\(Int(t5.height.rounded()))"
        print("MSUI_HSTACK \(out5)")
        XCTAssertEqual(out5, "t5a=112x49 t5=219x24", "plain row t5")
        // t6: an outer fixedSize on a Group hides the child's own layoutPriority; t7: control without it.
        let out6 = "t6a=\(Int(app.scrollViews["hs.t6a"].frame.height.rounded())) t7a=\(Int(app.scrollViews["hs.t7a"].frame.height.rounded()))"
        print("MSUI_HSTACK \(out6)")
        XCTAssertEqual(out6, "t6a=75 t7a=0", "plain rows t6 and t7")
        XCTAssertEqual("\(Int(t.frame.width.rounded()))x\(Int(t.frame.height.rounded()))", "219x24",
                       "plain SwiftUI gives the Text its ideal width; 157x49 was the wrapped-Spacer split")
        shot("p38-hstack")
    }

    // S1: Symbol with Size 0 and .ImageScale(Large) in a plain Button (-SwiftUIScreen p38symbol; plain:
    // PlainProbeTests.test26SymbolScale).
    func test6SymbolScale() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38symbol"])
        XCTAssertTrue(app.buttons["s.a"].waitForExistence(timeout: 15))
        let out = ["s.a", "s.b", "s.c"].map { id -> String in
            let f = app.buttons[id].frame
            return String(format: "%@=%.1fx%.1f", id, f.width, f.height)
        }.joined(separator: " ")
        print("MSUI_SYMBOL \(out)")
        XCTAssertEqual(out, "s.a=16.0x18.0 s.b=13.0x14.7 s.c=19.3x16.3", "the same frames as plain SwiftUI")
        shot("p38-symbol")
    }

    // P1: accessibility frame and hit area of a plain Button whose label (or the Button) has a 44 pt
    // frame (-SwiftUIScreen p38labelframe; plain: PlainProbeTests.test27LabelFrame).
    func test7LabelFrame() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38labelframe"])
        XCTAssertTrue(app.buttons["p.a"].waitForExistence(timeout: 15))
        var parts: [String] = []
        for id in ["p.a", "p.b", "p.c", "p.d", "p.e", "p.f"] {
            let b = app.buttons[id]
            let f = b.frame
            // Tap above the dot center at a larger distance each time; "reach" is the largest distance
            // that still activates this button (the 8 pt dot is 4 pt, a 44 pt frame 22 pt, an 80 pt frame 40 pt).
            let origin = app.coordinate(withNormalizedOffset: .zero)
            var reach = 0
            for d in stride(from: 6, through: 38, by: 4) {
                let before = app.staticTexts["p.last"].label
                origin.withOffset(CGVector(dx: f.midX, dy: f.midY - CGFloat(d))).tap()
                let after = app.staticTexts["p.last"].label
                if after != before && after.hasPrefix(id + " ") { reach = d }
            }
            parts.append(String(format: "%@=%.0fx%.0f reach=%d", id, f.width, f.height, reach))
        }
        let out = parts.joined(separator: " ")
        print("MSUI_LABELFRAME \(out)")
        XCTAssertEqual(out, "p.a=8x8 reach=22 p.b=8x8 reach=22 p.c=8x8 reach=22 p.d=8x8 reach=22 p.e=8x8 reach=22 p.f=80x80 reach=38")
        shot("p38-labelframe")
    }

    // A LayoutPriority change on a scrolled Scroll keeps the view (the scroll offset stays), as in plain
    // SwiftUI (-SwiftUIScreen p38lpstate; plain: PlainProbeTests.test28PriorityState).
    func test8PriorityState() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38lpstate"])
        XCTAssertTrue(app.buttons["lp.toggle"].waitForExistence(timeout: 15))
        func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
        let row = app.staticTexts["lp.row.10"]
        let start = row.frame.minY
        app.scrollViews["lp.scroll"].swipeUp(); settle()
        let scrolled = row.frame.minY
        var parts = ["moved=\(scrolled < start)"]
        for id in ["lp.toggle", "lp.toggle", "lp.fixed", "lp.fixed", "lp.nested", "lp.nested"] {
            app.buttons[id].tap(); settle()
            parts.append("\(app.staticTexts["lp.value"].label) kept=\(row.frame.minY == scrolled)")
        }
        let out = parts.joined(separator: " ")
        print("MSUI_LPSTATE \(out)")
        // Plain keeps the offset for all six flips. The two nested-Group flips (n) are a known Microsoft.SwiftUI limit:
        // a Group value that changes between set and not set rebuilds the Group's children (report §5).
        XCTAssertEqual(parts.prefix(5).joined(separator: " "), "moved=true p=1 f=0 n=0 kept=true p=0 f=0 n=0 kept=true p=0 f=1 n=0 kept=true p=0 f=0 n=0 kept=true")
    }

    // S2: the font of a Symbol with no Size (-SwiftUIScreen p38symfont; plain: PlainProbeTests.test29SymbolFont).
    func test9SymbolFont() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38symfont"])
        XCTAssertTrue(app.buttons["f.a"].waitForExistence(timeout: 15))
        let out = ["f.a", "f.b", "f.c", "f.d", "f.e"].map { id -> String in
            let f = app.buttons[id].frame
            return String(format: "%@=%.1fx%.1f", id, f.width, f.height)
        }.joined(separator: " ")
        print("MSUI_SYMFONT \(out)")
        XCTAssertEqual(out, "f.a=18.0x18.0 f.b=29.3x29.3 f.c=31.7x31.3 f.d=98.3x33.7 f.e=23.0x22.7")
        shot("p38-symfont")
    }
}

enum PixelProbe {
    /// The RGB value of the screenshot pixel at the centre of `frame` (points).
    static func rgb(_ frame: CGRect) -> String {
        let image = XCUIScreen.main.screenshot().image
        guard let cg = image.cgImage else { return "none" }
        let scale = CGFloat(cg.width) / image.size.width
        let w = cg.width, h = cg.height
        var data = [UInt8](repeating: 0, count: w * h * 4)
        CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        let x = Int(frame.midX * scale), y = Int(frame.midY * scale)
        let i = (y * w + x) * 4
        return "\(data[i]),\(data[i + 1]),\(data[i + 2])"
    }

    static func row(_ app: XCUIApplication) -> String {
        ["b.grey", "b.grey.b", "b.blue", "b.blue.b"].map { id in
            let e = app.staticTexts[id].firstMatch
            _ = e.waitForExistence(timeout: 10)
            return "\(id)=\(rgb(e.frame))"
        }.joined(separator: " ")
    }
}

extension Parity38Tests {
    // A tap gesture on a Sign In shaped Form (plain: PlainProbeTests.test30FormTap). Plain measured: every
    // tap gesture on the Form blocks a default-style row Button; a Borderless row Button still takes the tap.
    func test10FormTap() {
        var lines: [String] = []
        for v in ["none", "tap", "noshape", "tapbl"] {
            let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p38formtap-" + v])
            let field = app.textFields["f.email"]
            XCTAssertTrue(field.waitForExistence(timeout: 15))
            func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
            func at(_ x: CGFloat, _ y: CGFloat) { app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: x, dy: y)).tap() }
            field.tap(); settle()
            let k0 = app.keyboards.count
            app.buttons["f.create"].tap(); settle()
            let create = app.staticTexts["f.last"].label
            let k1 = app.keyboards.count
            field.tap(); settle()
            app.buttons["f.signin"].tap(); settle()
            let signin = app.staticTexts["f.last"].label
            field.tap(); settle()
            let cell = app.cells.containing(.button, identifier: "f.create").firstMatch.frame
            at(cell.midX, cell.maxY + 60); settle()
            let k2 = app.keyboards.count
            field.tap(); settle()
            at(cell.midX, app.cells.containing(.textField, identifier: "f.email").firstMatch.frame.maxY + 18); settle()
            let k3 = app.keyboards.count
            lines.append("\(v): kb=\(k0) create=[\(create)] kbAfterCreate=\(k1) signin=[\(signin)] kbAfterBelow=\(k2) kbAfterGap=\(k3)")
            app.terminate()
        }
        for l in lines { print("MSUI_FORMTAP \(l)") }
        XCTAssertEqual(lines, [
            "none: kb=1 create=[create 1] kbAfterCreate=1 signin=[signin 2] kbAfterBelow=1 kbAfterGap=1",
            "tap: kb=1 create=[none 0] kbAfterCreate=0 signin=[signin 1] kbAfterBelow=0 kbAfterGap=0",
            "noshape: kb=1 create=[none 0] kbAfterCreate=0 signin=[signin 1] kbAfterBelow=0 kbAfterGap=0",
            "tapbl: kb=1 create=[create 1] kbAfterCreate=1 signin=[signin 2] kbAfterBelow=0 kbAfterGap=0",
        ])
    }
}
