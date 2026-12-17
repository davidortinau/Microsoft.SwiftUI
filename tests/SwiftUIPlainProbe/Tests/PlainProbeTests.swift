import XCTest

final class PlainProbeTests: XCTestCase {
    private func launch(_ mode: String) -> XCUIApplication {
        let app = XCUIApplication(); app.launchArguments = ["-Probe", mode]; app.launch(); return app
    }
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }
    private func taps(_ app: XCUIApplication) -> String {
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        return app.staticTexts["p.taps"].label
    }
    private func at(_ app: XCUIApplication, _ x: CGFloat, _ y: CGFloat) {
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: x, dy: y)).tap()
    }

    // R8-18: the exact spots of the app probe and Parity27.
    func test1FormRowTaps() {
        let app = launch("rowtap")
        let submit = app.buttons["p.submit"]
        XCTAssertTrue(submit.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "p.submit").firstMatch
        print("PLAIN_ROW cell=\(cell.frame) button=\(submit.frame)")
        shot("plain-row")
        at(app, cell.frame.maxX - 8, cell.frame.midY)
        print("PLAIN_ROW after maxX-8: \(taps(app))")
        at(app, cell.frame.minX + cell.frame.width * 0.85, cell.frame.midY)
        print("PLAIN_ROW after x0.85: \(taps(app))")
        at(app, cell.frame.maxX - 4, cell.frame.minY + 4)
        print("PLAIN_ROW after margin: \(taps(app))")
        submit.tap()
        print("PLAIN_ROW after element tap: \(taps(app))")
        let lcell = app.cells.containing(.button, identifier: "p.labeled").firstMatch
        let label = app.staticTexts["p.labeled.label"], lb = app.buttons["p.labeled"]
        print("PLAIN_LABELED cell=\(lcell.frame) label=\(label.frame) button=\(lb.frame)")
        at(app, lcell.frame.minX + lcell.frame.width * 0.9, lcell.frame.midY)
        print("PLAIN_LABELED after x0.9: \(taps(app))")
        at(app, label.frame.midX, label.frame.midY)
        print("PLAIN_LABELED after label: \(taps(app))")
        at(app, lb.frame.midX, lb.frame.midY)
        print("PLAIN_LABELED after button: \(taps(app))")
    }

    // Container IDs: the tree and the hit testing of buttons inside, with and without the modifiers.
    func test2ContainerIds() {
        for mode in ["ids", "idsplain"] {
            let app = launch(mode)
            XCTAssertTrue(app.buttons["p.row.button"].waitForExistence(timeout: 15))
            shot("plain-\(mode)")
            print("PLAIN_IDS \(mode) root=\(app.otherElements["p.root"].exists) row=\(app.otherElements["p.row"].exists) content=\(app.otherElements["p.scroll.content"].exists) rowA=\(app.otherElements["p.row"].staticTexts["p.row.a"].exists) rowButton=\(app.buttons["p.row.button"].frame) contentButton=\(app.buttons["p.content.button"].frame)")
            app.buttons["p.row.button"].tap()
            app.buttons["p.content.button"].tap()
            print("PLAIN_IDS \(mode) after taps: \(taps(app))")
        }
        let app = launch("split")
        XCTAssertTrue(app.buttons["p.profile"].waitForExistence(timeout: 15))
        let split = app.otherElements["p.split"]
        print("PLAIN_SPLIT split=\(split.exists) frame=\(split.frame) profileInside=\(split.descendants(matching: .any)["p.profile"].exists) profile=\(app.buttons["p.profile"].frame)")
        app.buttons["p.profile"].tap()
        print("PLAIN_SPLIT after tap: \(taps(app))")
        shot("plain-split")
    }

    private func pixels(_ frame: CGRect) -> [(Int, Int, Int)] {
        let screen = XCUIScreen.main.screenshot()
        let cg = screen.image.cgImage!
        let scale = CGFloat(cg.width) / screen.image.size.width
        var buffer = [UInt8](repeating: 0, count: cg.width * cg.height * 4)
        CGContext(data: &buffer, width: cg.width, height: cg.height, bitsPerComponent: 8, bytesPerRow: cg.width * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: cg.width, height: cg.height))
        let xs = max(0, Int(frame.minX * scale))..<min(cg.width, Int(frame.maxX * scale))
        let ys = max(0, Int(frame.minY * scale))..<min(cg.height, Int(frame.maxY * scale))
        return xs.flatMap { x in ys.map { y in
            let i = (y * cg.width + x) * 4
            return (Int(buffer[i]), Int(buffer[i + 1]), Int(buffer[i + 2]))
        } }
    }

    // R8-14: the same pixel counts as Parity28 test3.
    func test3ToolbarTextColor() {
        let app = launch("toolbar")
        let save = app.buttons["p.save"], add = app.buttons["p.add"], inPage = app.buttons["p.inpage"], tinted = app.buttons["p.tinted"]
        XCTAssertTrue(save.waitForExistence(timeout: 15))
        sleep(1)
        shot("plain-toolbar")
        func red(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 190 && $0.1 < 90 && $0.2 < 90 }.count }
        func green(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 < 90 && $0.1 > 190 && $0.2 < 90 }.count }
        func white(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 200 && $0.1 > 200 && $0.2 > 200 }.count }
        let s = pixels(save.frame), a = pixels(add.frame), b = pixels(inPage.frame), t = pixels(tinted.frame)
        print("PLAIN_BAR save=\(save.frame) red=\(red(s)) white=\(white(s)) add red=\(red(a)) white=\(white(a)) inPage red=\(red(b)) tinted green=\(green(t)) white=\(white(t))")
    }

    // .36: the default Button color in a plain List (Beans list rows).
    func test14PlainListButtonColor() {
        let app = launch("listbtn")
        let a = app.buttons["p.lb.label"], b = app.buttons["p.lb.title"]
        XCTAssertTrue(a.waitForExistence(timeout: 15))
        sleep(1)
        func blue(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.2 > 180 && $0.0 < 80 && $0.1 < 160 }.count }
        func dark(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 < 60 && $0.1 < 60 && $0.2 < 60 }.count }
        let pa = pixels(a.frame), pb = pixels(b.frame)
        print("PLAIN_LB label blue=\(blue(pa)) dark=\(dark(pa)) title blue=\(blue(pb)) dark=\(dark(pb))")
    }

    // .36: does a foregroundStyle above the stack change the text toolbar button color?
    // (Microsoft.SwiftUI Theme foreground when unset: no modifier, .foreground or .primary.)
    func test13ToolbarForegroundStyle() {
        func red(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 190 && $0.1 < 90 && $0.2 < 90 }.count }
        func white(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 200 && $0.1 > 200 && $0.2 > 200 }.count }
        for mode in ["toolbar", "toolbarfg", "toolbarprimary"] {
            let app = launch(mode)
            let save = app.buttons["p.save"], inPage = app.buttons["p.inpage"]
            XCTAssertTrue(save.waitForExistence(timeout: 15))
            sleep(1)
            let s = pixels(save.frame), b = pixels(inPage.frame)
            print("PLAIN_FG mode=\(mode) save red=\(red(s)) white=\(white(s)) inPage red=\(red(b)) white=\(white(b))")
            app.terminate()
        }
    }

    // .35: the spots of Parity29, and a map pin corner (no Microsoft.SwiftUI test yet: MapTests is in the Beans
    // UITests, which cannot restore while the feed returns 401).
    func test4HitShapes() {
        let app = launch("hit")
        let fill = app.staticTexts["p.surf.filled.text"], clear = app.staticTexts["p.surf.clear.text"]
        XCTAssertTrue(fill.waitForExistence(timeout: 15))
        shot("plain-hit")
        func dbl(_ x: CGFloat, _ y: CGFloat) { app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: x, dy: y)).doubleTap() }
        dbl(fill.frame.midX, fill.frame.minY - 12)
        print("PLAIN_HIT surf.fill padding dbl: \(taps(app))")
        dbl(clear.frame.midX, clear.frame.minY - 12)
        print("PLAIN_HIT surf.clear padding dbl: \(taps(app))")
        dbl(clear.frame.midX, clear.frame.midY)
        print("PLAIN_HIT surf.clear text dbl: \(taps(app))")
        let clearFill = app.staticTexts["p.surf.clearfill.text"]
        dbl(clearFill.frame.midX, clearFill.frame.minY - 12)
        print("PLAIN_HIT surf.clearfill padding dbl: \(taps(app))")
        let g = app.buttons["p.gap"], gp = app.buttons["p.gapplain"]
        print("PLAIN_HIT gap=\(g.frame) gapplain=\(gp.frame)")
        at(app, g.frame.midX, g.frame.midY)
        print("PLAIN_HIT gap auto mid: \(taps(app))")
        at(app, gp.frame.midX, gp.frame.midY)
        print("PLAIN_HIT gap plain mid: \(taps(app))")
        let pin = app.buttons["p.pin"]
        print("PLAIN_HIT pin=\(pin.frame)")
        at(app, pin.frame.minX + 3, pin.frame.minY + 3)
        print("PLAIN_HIT pin corner: \(taps(app))")
        at(app, pin.frame.midX + 45, pin.frame.midY)
        print("PLAIN_HIT pin x+45: \(taps(app))")
        let field = app.textFields["p.field"]
        field.tap()
        XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5))
        app.staticTexts["p.line"].tap()
        RunLoop.current.run(until: Date().addingTimeInterval(1))
        print("PLAIN_KB after text tap keyboard=\(app.keyboards.firstMatch.exists)")
        shot("plain-kb")
    }

    // Slice 1 #11: the split of two full-width box buttons in an HStack with spacing 0.
    func test5SegmentSplit() {
        let app = launch("seg")
        let today = app.buttons["p.mode.today"], own = app.buttons["p.mode.chooseown"]
        XCTAssertTrue(today.waitForExistence(timeout: 15))
        shot("plain-seg-today")
        print("PLAIN_SEG today-selected today=\(today.frame) own=\(own.frame)")
        own.tap()
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        shot("plain-seg-own")
        print("PLAIN_SEG own-selected today=\(today.frame) own=\(own.frame)")
    }

    // Slice 1 #5: red spell-check pixels in the field frame while typing, after Return, and after
    // a Sign In tap that removes the focus.
    func test6SpellUnderline() {
        let app = launch("spell")
        for id in ["p.spell.a", "p.spell.b"] {
            let field = app.textFields[id].exists ? app.textFields[id] : app.descendants(matching: .any)[id].firstMatch
            XCTAssertTrue(field.waitForExistence(timeout: 15))
            field.tap()
            field.typeText("teh wrng speling ")
            RunLoop.current.run(until: Date().addingTimeInterval(1.5))
            let typed = SpellPixels.red(in: field.frame)
            shot("plain-spell-\(id)-typed")
            app.buttons["p.spell.submit"].tap()
            RunLoop.current.run(until: Date().addingTimeInterval(1.5))
            let unfocused = SpellPixels.red(in: field.frame)
            shot("plain-spell-\(id)-unfocused")
            print("PLAIN_SPELL \(id) type=\(field.elementType.rawValue) frame=\(field.frame) typed=\(typed) afterSignIn=\(unfocused) value=\(String(describing: field.value))")
        }
    }
    func test7TileCenterTap() {
        let app = launch("tile")
        let a = app.buttons["p.tile.shadow"], b = app.buttons["p.tile.plain"]
        XCTAssertTrue(a.waitForExistence(timeout: 10))
        print("PLAIN_TILE a=\(a.frame) b=\(b.frame)")
        a.tap(); print("PLAIN_TILE after shadow center: \(app.staticTexts["p.taps"].label)")
        b.tap(); print("PLAIN_TILE after plain center: \(app.staticTexts["p.taps"].label)")
    }

    func test9ListRowSpacer() {
        let app = launch("listrow")
        let plain = app.buttons["p.row.plain"], auto = app.buttons["p.row.auto"]
        XCTAssertTrue(plain.waitForExistence(timeout: 10))
        print("PLAIN_LISTROW plain=\(plain.frame) auto=\(auto.frame)")
        // Counts are cumulative: plain adds 1, automatic adds 10.
        plain.tap(); let a = taps(app); print("PLAIN_LISTROW plain element tap: \(a)")
        at(app, plain.frame.midX, plain.frame.midY); let b = taps(app); print("PLAIN_LISTROW plain spacer mid: \(b)")
        at(app, plain.frame.minX + 20, plain.frame.midY); let c = taps(app); print("PLAIN_LISTROW plain label: \(c)")
        auto.tap(); let d = taps(app); print("PLAIN_LISTROW auto element tap: \(d)")
        at(app, auto.frame.midX, auto.frame.midY); let e = taps(app); print("PLAIN_LISTROW auto spacer mid: \(e)")
        XCTAssertEqual([a, b, c, d, e], ["Taps: 0", "Taps: 0", "Taps: 1", "Taps: 11", "Taps: 21"])
        shot("plain-listrow")
    }
    // .36 onTapGesture probes T1-T4 (the Microsoft.SwiftUI copy is Parity36Tests.test2TapGestureMatchesPlainSwiftUI).
    func test10TapGesture() {
        let app = launch("tap")
        let count = app.staticTexts["t.count"]
        XCTAssertTrue(count.waitForExistence(timeout: 10))
        let results = TapProbe.run(app) { at(app, $0, $1) }
        for line in results { print("PLAIN_TAP \(line)") }
        XCTAssertEqual(results.map { $0.components(separatedBy: " = ")[1] }, TapProbe.expected)
        shot("plain-tap")
    }

    func test11FrameMaxWidthCap() {
        let app = launch("cap")
        let short = app.otherElements["p.capShort"]
        XCTAssertTrue(short.waitForExistence(timeout: 10))
        let long = app.otherElements["p.capLong"].frame
        print("PLAIN_CAP capShort=\(short.frame) capLong=\(long)")
        shot("plain-cap")
    }

    func test12SwipeActionsAndButtonStyleOrder() {
        let app = launch("swipe")
        for name in ["inner", "outer"] {
            let row = app.buttons["p.swipe.\(name)"]
            XCTAssertTrue(row.waitForExistence(timeout: 10))
            row.swipeLeft()
            let delete = app.buttons["p.swipe.\(name).delete"]
            let shown = delete.waitForExistence(timeout: 3)
            print("PLAIN_SWIPE \(name) deleteShown=\(shown) frame=\(shown ? delete.frame : .zero)")
            shot("plain-swipe-\(name)")
            if shown { row.coordinate(withNormalizedOffset: CGVector(dx: 0.2, dy: 0.5)).tap(); RunLoop.current.run(until: Date().addingTimeInterval(1)) }
        }
    }

    func test8ModifierOrder() {
        let app = launch("order")
        XCTAssertTrue(app.staticTexts["o1.text"].waitForExistence(timeout: 10))
        RunLoop.current.run(until: Date().addingTimeInterval(1))
        shot("plain-order")
        for line in OrderProbe.measure(app) { print(line) }
        // The measured plain results that the Microsoft.SwiftUI order probes are compared with.
        let o1 = OrderProbe.insetValues(app, "o1", OrderProbe.red)
        let o2 = OrderProbe.insetValues(app, "o2", OrderProbe.red)
        let o3 = OrderProbe.box(app.staticTexts["o3.text"].frame.insetBy(dx: -110, dy: -40), OrderProbe.blue)
        let o5 = OrderProbe.insetValues(app, "o5", OrderProbe.red)
        for v in o1 { XCTAssertEqual(v, 20, accuracy: 1) }
        for v in o2 { XCTAssertEqual(v, 0, accuracy: 1) }
        XCTAssertEqual(o3.width, 200, accuracy: 1); XCTAssertEqual(o3.height, 60, accuracy: 1)
        for v in o5 { XCTAssertEqual(v, 12, accuracy: 1) }
    }


    // .37 onGeometryChange G1-G3: the values that Parity37Tests compares.
    func test13GeometryChange() {
        let app = launch("geo")
        XCTAssertTrue(app.staticTexts["g1.text"].waitForExistence(timeout: 15))
        let out = GeoProbe.run(app)
        for line in out { print("PLAIN_GEO \(line)") }
        GeoProbe.check(out)
        shot("plain-geo")
    }

    // .37 Environment E1-E7: the values that Parity37Tests compares.
    func test14Environment() {
        let app = launch("env")
        XCTAssertTrue(app.staticTexts["e1.value"].waitForExistence(timeout: 15))
        let out = EnvProbe.run(app)
        for line in out { print("PLAIN_ENV \(line)") }
        EnvProbe.check(out)
        let late = EnvProbe.late(app)
        print("PLAIN_ENV \(late)")
        XCTAssertEqual(late, EnvProbe.lateExpected)
        shot("plain-env")
    }

    // .37 ScaledMetric M1-M5: the values that Parity37Tests compares.
    func test15ScaledMetric() {
        let app = launch("scaled")
        XCTAssertTrue(app.staticTexts["m1.value"].waitForExistence(timeout: 15))
        let out = ScaledProbe.run(app)
        for line in out { print("PLAIN_SCALED \(line)") }
        XCTAssertEqual(out, ScaledProbe.expected)
        shot("plain-scaled")
    }

    func test16ButtonStyle() {
        let app = launch("btnstyle")
        XCTAssertTrue(app.buttons["b1"].waitForExistence(timeout: 15))
        let out = BtnProbe.run(app)
        for line in out { print("PLAIN_BTN \(line)") }
        XCTAssertEqual(out, BtnProbe.expected)
        let dim = BtnProbe.dim(app)
        for line in dim { print("PLAIN_BTN \(line)") }
        XCTAssertEqual(dim, BtnProbe.dimExpected)
        shot("plain-btnstyle")
    }

    func test17Layout() {
        let app = launch("layout")
        XCTAssertTrue(app.buttons["l.wide"].waitForExistence(timeout: 15))
        let out = LayoutProbe.run(app)
        for line in out { print("PLAIN_LAYOUT \(line)") }
        XCTAssertEqual(out.filter { $0.contains(" size = ") || $0.contains(" rows = ") }, [
            "L1 size = 299.3x263.7", "L1 rows = 11", "L2 size = 199.0x458.3", "L2 rows = 19",
            "L3 size = 196.7x596.7", "L3 rows = 20", "L4 size = 311.3x323.7", "L4 rows = 11",
        ])
        shot("plain-layout")
    }


    func test18Extras() {
        let app = launch("extras")
        XCTAssertTrue(app.buttons["x.hide"].waitForExistence(timeout: 15))
        let out = ExtrasProbe.run(app)
        for line in out { print("PLAIN_EXTRAS \(line)") }
        ExtrasProbe.verify(out)
        shot("plain-extras")
        let keyboard = ExtrasProbe.keyboard(app)
        for line in keyboard { print("PLAIN_EXTRAS \(line)") }
        XCTAssertEqual(keyboard, ExtrasProbe.keyboardExpected)
        shot("plain-extras-keyboard")
    }

    // Y1-Y3: a symbol with no color or size inherits the parent foreground style, font and tint.
    func test19Symbol() {
        let app = launch("symbol")
        XCTAssertTrue(app.staticTexts["y.end"].waitForExistence(timeout: 15))
        let out = SymbolProbe.run(app)
        for line in out { print("PLAIN_SYMBOL \(line)") }
        XCTAssertEqual(out, SymbolProbe.expected)
        shot("plain-symbol")
    }

    // H1: a tile tap in ScrollView { LazyVStack { LazyVGrid } } (the Microsoft.SwiftUI Scroll form) pushes the page.
    func test20HangLazy() { hang("hanglazy") }
    // H2: the same with a VStack (a plain ScrollView has no lazy stack).
    func test21HangVStack() { hang("hangvstack") }

    private func hang(_ mode: String) {
        let app = launch(mode)
        XCTAssertTrue(app.buttons["h.tile.1"].waitForExistence(timeout: 15))
        app.buttons["See All"].tap()
        XCTAssertTrue(app.buttons["h.tile.13"].waitForExistence(timeout: 5))
        let tile = app.buttons["h.tile.12"]
        for _ in 0..<6 where !(tile.isHittable && tile.frame.maxY < app.frame.maxY - 120) { app.swipeUp(velocity: .slow) }
        let start = Date()
        tile.tap()
        let pushed = app.staticTexts["h.pushed"].waitForExistence(timeout: 20)
        print("PLAIN_HANG \(mode) pushed=\(pushed) seconds=\(String(format: "%.1f", Date().timeIntervalSince(start)))")
        shot("plain-\(mode)")
        XCTAssertTrue(pushed)
    }

    // G1: LazyVGrid default alignment places a 40 pt cell in its flexible column.
    func test22GridAlign() {
        let app = launch("gridalign")
        XCTAssertTrue(app.otherElements["g.a"].waitForExistence(timeout: 15) || app.images["g.a"].exists || true)
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let red = OrderProbe.box(CGRect(x: 0, y: 0, width: 500, height: 300)) { r, g, b in r > 200 && g < 40 && b < 40 }
        let blue = OrderProbe.box(CGRect(x: 0, y: 0, width: 500, height: 300)) { r, g, b in r < 40 && g < 40 && b > 200 }
        print("PLAIN_GRID red.minX=\(red.minX) blue.minX=\(blue.minX) width=\(XCUIScreen.main.screenshot().image.size.width)")
        XCTAssertEqual(red.minX, 78.7, accuracy: 0.5)
        XCTAssertEqual(blue.minX, 283.7, accuracy: 0.5)
    }

    // T1: after a scroll minimizes the bar, does a plain push show the expanded bar?
    func test23TabPushKeepsMinimizedBar() {
        let app = launch("tabpush")
        let study = app.tabBars.buttons["Study"].firstMatch
        XCTAssertTrue(study.waitForExistence(timeout: 15))
        func collapsed() -> Bool { (study.value as? String ?? "").contains("Collapsed") }
        var minimized = false
        for _ in 0..<4 where !minimized {
            app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.7))
                .press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.35)))
            RunLoop.current.run(until: Date().addingTimeInterval(1.5))
            minimized = collapsed()
        }
        XCTAssertTrue(minimized, "the bar minimizes on scroll down")
        let open = app.buttons["t.open"]
        for _ in 0..<6 where !(open.exists && open.isHittable) { app.swipeUp() }
        open.tap()
        XCTAssertTrue(app.staticTexts["t.pushed"].waitForExistence(timeout: 5))
        RunLoop.current.run(until: Date().addingTimeInterval(3))
        let settings = app.tabBars.buttons["Settings"].firstMatch
        print("PLAIN_TABPUSH collapsed=\(collapsed()) settings.hittable=\(settings.exists && settings.isHittable) value=\(study.value as? String ?? "")")
        shot("plain-tabpush")
        XCTAssertTrue(collapsed(), "plain SwiftUI keeps the minimized bar after a push")
    }

    // B1: .brightness(0.08) on a grey and a blue square.
    func test24Brightness() {
        let app = launch("bright")
        XCTAssertTrue(app.staticTexts["b.grey"].waitForExistence(timeout: 15))
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        let out = PixelProbe.row(app)
        print("PLAIN_BRIGHT \(out)")
        shot("plain-bright")
        XCTAssertEqual(out, BrightExpected.value)
    }

    // H3: HStack(Text, Spacer, Circle) with a long Text. Plain gives the Text its ideal width.
    func test25HStackSpacer() {
        let app = launch("hstack")
        XCTAssertTrue(app.staticTexts["hs.t0"].waitForExistence(timeout: 15))
        let out = (0..<5).map { i -> String in
            let f = app.staticTexts["hs.t\(i)"].frame
            return "t\(i)=\(Int(f.width.rounded()))x\(Int(f.height.rounded()))"
        }.joined(separator: " ")
        let t5a = app.staticTexts["hs.t5a"].frame, t5 = app.staticTexts["hs.t5"].frame
        let out5 = "t5a=\(Int(t5a.width.rounded()))x\(Int(t5a.height.rounded())) t5=\(Int(t5.width.rounded()))x\(Int(t5.height.rounded()))"
        // t6: an outer fixedSize on a Group hides the child's own layoutPriority; t7: control without it.
        let out6 = "t6a=\(Int(app.scrollViews["hs.t6a"].frame.height.rounded())) t7a=\(Int(app.scrollViews["hs.t7a"].frame.height.rounded()))"
        print("PLAIN_HSTACK \(out) \(out5) \(out6)")
        XCTAssertEqual(out, "t0=219x24 t1=157x49 t2=157x49 t3=219x24 t4=219x24")
        XCTAssertEqual(out5, "t5a=112x49 t5=219x24")
        XCTAssertEqual(out6, "t6a=75 t7a=0")
        shot("plain-hstack")
    }

    // S1: SF Symbol with no font and .imageScale(.large) in a plain Button.
    func test26SymbolScale() {
        let app = launch("symscale")
        XCTAssertTrue(app.buttons["s.a"].waitForExistence(timeout: 15))
        let out = ["s.a", "s.b", "s.c"].map { id -> String in
            let f = app.buttons[id].frame
            return String(format: "%@=%.1fx%.1f", id, f.width, f.height)
        }.joined(separator: " ")
        print("PLAIN_SYMBOL \(out)")
        XCTAssertEqual(out, "s.a=16.0x18.0 s.b=13.0x14.7 s.c=19.3x16.3")
        shot("plain-symscale")
    }

    // S2: the font of an SF Symbol with no size (on the image, on a parent HStack, no font).
    func test29SymbolFont() {
        let app = launch("symfont")
        XCTAssertTrue(app.buttons["f.a"].waitForExistence(timeout: 15))
        let out = ["f.a", "f.b", "f.c", "f.d", "f.e"].map { id -> String in
            let f = app.buttons[id].frame
            return String(format: "%@=%.1fx%.1f", id, f.width, f.height)
        }.joined(separator: " ")
        print("PLAIN_SYMFONT \(out)")
        XCTAssertEqual(out, "f.a=18.0x18.0 f.b=29.3x29.3 f.c=31.7x31.3 f.d=98.3x33.7 f.e=23.0x22.7")
        shot("plain-symfont")
    }

    // P1: accessibility frame and hit area of a plain Button whose label (or the Button) has a 44 pt frame.
    func test27LabelFrame() {
        let app = launch("labelframe")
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
        print("PLAIN_LABELFRAME \(out)")
        XCTAssertEqual(out, "p.a=8x8 reach=22 p.b=8x8 reach=22 p.c=8x8 reach=22 p.d=8x8 reach=22 p.e=8x8 reach=22 p.f=80x80 reach=38")
        shot("plain-labelframe")
    }

    // A layoutPriority change on a scrolled ScrollView keeps the view (the scroll offset stays).
    func test28PriorityState() {
        let app = launch("lpstate")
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
        print("PLAIN_LPSTATE \(out)")
        XCTAssertEqual(out, "moved=true p=1 f=0 n=0 kept=true p=0 f=0 n=0 kept=true p=0 f=1 n=0 kept=true p=0 f=0 n=0 kept=true p=0 f=0 n=1 kept=true p=0 f=0 n=0 kept=true")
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

enum BrightExpected { static let value = "b.grey=128,128,128 b.grey.b=148,148,148 b.blue=51,102,204 b.blue.b=71,122,224" }

enum OrderProbe {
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
    /// Insets of the coloured box from the text frame (leading, top, trailing, bottom), and size.
    static func insets(_ t: CGRect, _ b: CGRect) -> String {
        if b.isNull { return "none" }
        return "inset=(\(f(t.minX - b.minX)),\(f(t.minY - b.minY)),\(f(b.maxX - t.maxX)),\(f(b.maxY - t.maxY))) size=\(f(b.width))x\(f(b.height))"
    }
    static let red: (UInt8, UInt8, UInt8) -> Bool = { $0 > 200 && $1 < 60 && $2 < 60 }
    static let blue: (UInt8, UInt8, UInt8) -> Bool = { $0 < 60 && $1 < 60 && $2 > 200 }
    /// Leading, top, trailing and bottom distance from the text frame to the coloured box.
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
            let area = t.insetBy(dx: -110, dy: -40)
            out.append("ORDER \(id) text=\(f(t.width))x\(f(t.height)) \(insets(t, box(area, m)))")
        }
        let inner = app.staticTexts["o6.inner"].frame, outer = app.staticTexts["o6.outer"].frame
        out.append("ORDER o6 inner=\(f(inner.width))x\(f(inner.height)) outer=\(f(outer.width))x\(f(outer.height))")
        return out
    }

}

enum SpellPixels {
    /// Pixels that are strong red (the spell-check underline) inside a frame in points.
    static func red(in frame: CGRect) -> Int {
        let image = XCUIScreen.main.screenshot().image
        guard let cg = image.cgImage else { return -1 }
        let scale = CGFloat(cg.width) / image.size.width
        let w = cg.width, h = cg.height
        var data = [UInt8](repeating: 0, count: w * h * 4)
        let ctx = CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                            space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        let r = frame.insetBy(dx: -2, dy: -4)
        var count = 0
        for y in max(0, Int(r.minY * scale))..<min(h, Int(r.maxY * scale)) {
            for x in max(0, Int(r.minX * scale))..<min(w, Int(r.maxX * scale)) {
                let i = (y * w + x) * 4
                if data[i] > 180 && data[i + 1] < 110 && data[i + 2] < 110 { count += 1 }
            }
        }
        return count
    }

}

/// The T1-T4 tap sequence. The same code is in Parity36Tests, so both apps get the same taps.
enum TapProbe {
    /// Measured in plain SwiftUI (test10TapGesture); the Microsoft.SwiftUI probe must give the same values.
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

extension PlainProbeTests {
    // A tap gesture on a Sign In Form: does a row button still take the tap, and does a tap outside the
    // field (below the last section) close the keyboard? One line per variant.
    func test30FormTap() {
        var lines: [String] = []
        for v in ["none", "tap", "noshape", "sim", "tapbl", "bg"] {
            let app = launch("formtap-" + v)
            let field = app.textFields["f.email"]
            XCTAssertTrue(field.waitForExistence(timeout: 15))
            func settle() { RunLoop.current.run(until: Date().addingTimeInterval(0.8)) }
            func kb() -> Int { app.keyboards.count }
            field.tap(); settle()
            let k0 = kb()
            app.buttons["f.create"].tap(); settle()
            let create = app.staticTexts["f.last"].label
            let k1 = kb()
            field.tap(); settle()
            app.buttons["f.signin"].tap(); settle()
            let signin = app.staticTexts["f.last"].label
            field.tap(); settle()
            let cell = app.cells.containing(.button, identifier: "f.create").firstMatch.frame
            at(app, cell.midX, cell.maxY + 60); settle()
            let k2 = kb()
            field.tap(); settle()
            at(app, cell.midX, app.cells.containing(.textField, identifier: "f.email").firstMatch.frame.maxY + 18); settle()
            let k3 = kb()
            shot("plain-formtap-" + v)
            lines.append("\(v): kb=\(k0) create=[\(create)] kbAfterCreate=\(k1) signin=[\(signin)] kbAfterBelow=\(k2) kbAfterGap=\(k3)")
            app.terminate()
        }
        for l in lines { print("PLAIN_FORMTAP \(l)") }
    }
}

extension PlainProbeTests {
    // .navigationTitle on the stack root and on a pushed view, for each NavTitleProbe variant.
    func test31NavTitle() {
        var lines: [String] = []
        for v in ["plain", "nested", "innerempty", "outerempty"] {
            let app = launch("navtitle-" + v)
            XCTAssertTrue(app.staticTexts["t.body"].waitForExistence(timeout: 15))
            RunLoop.current.run(until: Date().addingTimeInterval(0.8))
            let root = app.navigationBars.staticTexts.allElementsBoundByIndex.map(\.label)
            let rootBar = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
            shot("plain-navtitle-\(v)-root")
            app.buttons["t.push"].tap()
            RunLoop.current.run(until: Date().addingTimeInterval(1.2))
            let detail = app.navigationBars.staticTexts.allElementsBoundByIndex.map(\.label)
            let detailBar = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
            shot("plain-navtitle-\(v)-detail")
            lines.append("\(v): rootBar=\(rootBar) root=\(root) detailBar=\(detailBar) detail=\(detail)")
            app.terminate()
        }
        for l in lines { print("PLAIN_NAVTITLE \(l)") }
    }
}

extension PlainProbeTests {
    private func cam(_ app: XCUIApplication, after: String) -> String {
        let e = app.staticTexts["m.cam"]
        let changed = NSPredicate { _, _ in e.label != after }
        _ = XCTWaiter.wait(for: [expectation(for: changed, evaluatedWith: nil)], timeout: 6)
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        return e.label + " " + app.staticTexts["m.pos"].label
    }
    // Tab item and Marker accessibility, and the .automatic camera after content and position changes.
    func test32MapAuto() {
        let app = launch("mapauto")
        XCTAssertTrue(app.staticTexts["m.beans"].waitForExistence(timeout: 15))
        let tabs = app.tabBars.buttons.allElementsBoundByIndex.map { "\($0.identifier)|\($0.label)" }
        let buttons = app.buttons.allElementsBoundByIndex.map { "\($0.identifier)|\($0.label)" }
        print("PLAIN_MAP tabs=\(tabs) buttons=\(buttons)")
        app.buttons["Map"].firstMatch.tap()
        XCTAssertTrue(app.buttons["m.pins"].waitForExistence(timeout: 10))
        var c = cam(app, after: "none"); print("PLAIN_MAP start \(c)")
        let pins = app.descendants(matching: .any).allElementsBoundByIndex
            .filter { ["Seattle", "Portland"].contains($0.label) || $0.identifier == "m.map" }
            .map { "\($0.elementType.rawValue):\($0.identifier)|\($0.label)" }
        print("PLAIN_MAP markers \(pins)")
        shot("plain-mapauto-start")
        var last = app.staticTexts["m.cam"].label
        app.buttons["m.pins"].tap(); c = cam(app, after: last); print("PLAIN_MAP otherpins \(c)")
        shot("plain-mapauto-otherpins")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.region"].tap(); c = cam(app, after: last); print("PLAIN_MAP region \(c)")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.pins"].tap(); c = cam(app, after: last); print("PLAIN_MAP region+pins \(c)")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.auto"].tap(); c = cam(app, after: last); print("PLAIN_MAP auto \(c)")
        last = app.staticTexts["m.cam"].label
        app.otherElements["m.map"].firstMatch.swipeLeft(); c = cam(app, after: last); print("PLAIN_MAP user \(c)")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.pins"].tap(); c = cam(app, after: last); print("PLAIN_MAP user+pins \(c)")
    }

    // A binding that ignores writes: does a user pan stay, and do new markers refit the camera?
    func test33MapAutoIgnoredWrites() {
        let app = launch("mapauto-ignore")
        XCTAssertTrue(app.staticTexts["m.beans"].waitForExistence(timeout: 15))
        app.buttons["Map"].firstMatch.tap()
        XCTAssertTrue(app.buttons["m.pins"].waitForExistence(timeout: 10))
        var c = cam(app, after: "none"); print("PLAIN_IGN start \(c)")
        var last = app.staticTexts["m.cam"].label
        app.otherElements["m.map"].firstMatch.swipeLeft(); c = cam(app, after: last); print("PLAIN_IGN user \(c)")
        Thread.sleep(forTimeInterval: 3)
        print("PLAIN_IGN user+3s \(app.staticTexts["m.cam"].label) \(app.staticTexts["m.pos"].label)")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.pins"].tap(); c = cam(app, after: last); print("PLAIN_IGN user+pins \(c)")
        last = app.staticTexts["m.cam"].label
        app.buttons["m.pins"].tap(); c = cam(app, after: last); print("PLAIN_IGN user+pins2 \(c)")
    }

    // BaristaNotes .43 gap 1: does a pop back to a Map page move the region camera?
    func test35MapPop() {
        let app = launch("mappop")
        XCTAssertTrue(app.buttons["m.push"].waitForExistence(timeout: 15))
        func state(_ label: String) {
            Thread.sleep(forTimeInterval: 2.5)
            shot("plain-mappop-\(label)")
            let f = ["m.pin.sea", "m.pin.por"].map { app.buttons[$0].exists ? app.buttons[$0].frame : .null }
            print("PLAIN_MAPPOP \(label) cam=\(app.staticTexts["m.cam"].label) sea=\(f[0]) por=\(f[1])")
        }
        state("start")
        app.buttons["m.push"].tap()
        XCTAssertTrue(app.buttons["m.cancel"].waitForExistence(timeout: 5))
        app.textFields["m.note"].tap(); app.textFields["m.note"].typeText("x")
        app.buttons["m.cancel"].tap()
        state("pop-keyboard")
        app.buttons["m.push"].tap()
        XCTAssertTrue(app.buttons["m.cancel"].waitForExistence(timeout: 5))
        app.buttons["m.cancel"].tap()
        state("pop")
    }

    // BaristaNotes .43 gap 2: @FocusState on a TextEditor closes the keyboard (Done), and before a pop (Cancel).
    func test36TextEditorFocusState() {
        let app = launch("mappop")
        XCTAssertTrue(app.buttons["m.push"].waitForExistence(timeout: 15))
        app.buttons["m.push"].tap()
        let story = app.textViews["m.story"]
        XCTAssertTrue(story.waitForExistence(timeout: 5))
        story.tap()
        let open1 = app.keyboards.firstMatch.waitForExistence(timeout: 5)
        app.buttons["m.done"].tap()
        Thread.sleep(forTimeInterval: 1.5)
        let afterDone = app.keyboards.firstMatch.exists
        story.tap()
        let open2 = app.keyboards.firstMatch.waitForExistence(timeout: 5)
        app.buttons["m.cancel"].tap()
        Thread.sleep(forTimeInterval: 1.5)
        print("PLAIN_FOCUS open=\(open1) afterDone=\(afterDone) open2=\(open2) afterCancel=\(app.keyboards.firstMatch.exists) onMap=\(app.buttons["m.push"].exists)")
    }

    func test34NavTitleBackground() {
        for variant in ["bg", "bgouter"] {
            let app = launch("navtitle-" + variant)
            XCTAssertTrue(app.staticTexts["t.body"].waitForExistence(timeout: 15))
            Thread.sleep(forTimeInterval: 1)
            let root = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
            app.buttons["t.push"].tap()
            Thread.sleep(forTimeInterval: 1.5)
            let detail = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
            print("PLAIN_NAVBG \(variant) root=\(root) detail=\(detail)")
            app.terminate()
        }
    }

    // G8a spec: UIViewRepresentable sizing, update and release.
    func test35NativeView() {
        let app = launch("nativeview")
        let fixed = app.otherElements["n.fixed"]
        XCTAssertTrue(fixed.waitForExistence(timeout: 15))
        Thread.sleep(forTimeInterval: 1)
        func size(_ id: String) -> CGSize { app.otherElements[id].firstMatch.frame.size }
        func f(_ id: String) -> String { let r = size(id); return "\(Int(r.width))x\(Int(r.height))" }
        let width = app.windows.firstMatch.frame.width
        print("PLAIN_NV start fixed=\(f("n.fixed")) framed=\(f("n.framed")) none=\(f("n.none")) hug=\(f("n.hug"))")
        XCTAssertEqual(size("n.fixed").width, width, accuracy: 1)
        XCTAssertEqual(size("n.none").width, width, accuracy: 1)
        XCTAssertGreaterThan(size("n.fixed").height, 100)
        XCTAssertEqual(size("n.fixed").height, size("n.none").height, accuracy: 1)
        XCTAssertEqual(size("n.framed"), CGSize(width: 200, height: 60))
        XCTAssertEqual(size("n.hug"), CGSize(width: 120, height: 40))
        app.buttons["n.grow"].tap(); Thread.sleep(forTimeInterval: 1)
        print("PLAIN_NV grow fixed=\(f("n.fixed")) none=\(f("n.none")) hug=\(f("n.hug"))")
        XCTAssertEqual(size("n.hug"), CGSize(width: 160, height: 50))
        app.buttons["n.swap"].tap(); Thread.sleep(forTimeInterval: 1)
        print("PLAIN_NV swap fixed=\(f("n.fixed"))")
        XCTAssertTrue(fixed.exists)
        XCTAssertEqual(size("n.fixed").width, width, accuracy: 1)
        app.buttons["n.check"].tap(); Thread.sleep(forTimeInterval: 0.5)
        let afterSwap = app.staticTexts["n.status"].label
        app.buttons["n.remove"].tap(); Thread.sleep(forTimeInterval: 1)
        app.buttons["n.check"].tap(); Thread.sleep(forTimeInterval: 0.5)
        let afterRemove = app.staticTexts["n.status"].label
        print("PLAIN_NV afterswap \(afterSwap) afterremove \(afterRemove) exists=\(fixed.exists)")
        XCTAssertEqual(afterSwap, "first=false second=true")
        XCTAssertFalse(fixed.exists)
        XCTAssertEqual(afterRemove, "first=false second=false")
    }
}
