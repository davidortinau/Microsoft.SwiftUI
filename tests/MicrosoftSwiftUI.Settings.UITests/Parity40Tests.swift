import XCTest

// The BaristaNotes .40 gaps (-SwiftUIScreen p40). The plain SwiftUI reference is PlainProbeTests.test31NavTitle.
final class Parity40Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }
    private func titles(_ app: XCUIApplication) -> [String] {
        app.navigationBars.staticTexts.allElementsBoundByIndex.map(\.label)
    }

    // .navigationTitle on a stack root and on a pushed view shows with no Form.Title, as in plain SwiftUI.
    func test1NavigationTitle() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        Thread.sleep(forTimeInterval: 0.8)
        let root = titles(app)
        shot("dotnet-p40-root")
        app.buttons["p40.push"].tap()
        XCTAssertTrue(app.staticTexts["p40.detailbody"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1.2)
        let detail = titles(app)
        shot("dotnet-p40-detail")
        print("MSUI_NAVTITLE root=\(root) detail=\(detail)")
        XCTAssertEqual(root, ["Beans"])
        XCTAssertEqual(detail, ["Edit bean"])
    }

    // The tab bar items and the map pins are accessibility elements that a test can find and tap.
    func test2TabsAndPins() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        let tabs = app.tabBars.buttons.allElementsBoundByIndex.map(\.label)
        let all = app.buttons.allElementsBoundByIndex.map { "\($0.identifier)|\($0.label)" }
        print("MSUI_TABS tabBarButtons=\(tabs) buttons=\(all)")
        let mapTab = app.tabBars.buttons["Map"].exists ? app.tabBars.buttons["Map"] : app.buttons["Map"]
        XCTAssertTrue(mapTab.exists, "Map tab item is not an accessibility element")
        mapTab.tap()
        XCTAssertTrue(app.buttons["p40.pins"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 2)
        shot("dotnet-p40-map")
        let pins = app.descendants(matching: .any).allElementsBoundByIndex
            .filter { $0.identifier.hasPrefix("p40.map") || ["Seattle", "Portland"].contains($0.label) }
            .map { "\($0.elementType.rawValue):\($0.identifier)|\($0.label)" }
        print("MSUI_PINS \(pins)")
        XCTAssertTrue(app.buttons["Seattle"].exists || app.otherElements["Seattle"].exists, "pin is not accessible: \(pins)")
    }

    private func cam(_ app: XCUIApplication, after: String) -> String {
        let e = app.staticTexts["p40.cam"]
        let changed = NSPredicate { _, _ in e.label != after }
        _ = XCTWaiter.wait(for: [expectation(for: changed, evaluatedWith: nil)], timeout: 6)
        Thread.sleep(forTimeInterval: 1.5)
        return e.label + " " + app.staticTexts["p40.pos"].label
    }

    // Map(position:) with .automatic, measured against plain SwiftUI (test32MapAuto): automatic fits the
    // pins and refits when they change; a region stays when the pins change; Auto refits; a user pan
    // sets "user" and the camera stays when the pins change.
    func test3MapCameraPosition() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Map"].tap()
        XCTAssertTrue(app.buttons["p40.pins"].waitForExistence(timeout: 10))
        var steps: [String] = []
        func step(_ name: String, _ action: () -> Void) -> String {
            let last = app.staticTexts["p40.cam"].label
            action()
            let c = cam(app, after: last)
            steps.append("\(name)=\(c)"); shot("dotnet-p40-map-\(name)")
            return c
        }
        let start = cam(app, after: "none"); steps.append("start=\(start)"); shot("dotnet-p40-map-start")
        let other = step("otherpins") { app.buttons["p40.pins"].tap() }
        let region = step("region") { app.buttons["p40.region"].tap() }
        let regionPins = step("regionpins") { app.buttons["p40.pins"].tap() }
        let auto = step("auto") { app.buttons["p40.auto"].tap() }
        // One swipe can end before MapKit starts a pan on a loaded host; retry until the map reports a user pan.
        let user = step("user") {
            let map = app.otherElements["p40.map"].firstMatch
            for _ in 0..<4 {
                map.swipeLeft()
                let isUser = NSPredicate { _, _ in app.staticTexts["p40.pos"].label.hasSuffix("position=user") }
                if XCTWaiter.wait(for: [expectation(for: isUser, evaluatedWith: nil)], timeout: 4) == .completed { break }
            }
        }
        let userPins = step("userpins") { app.buttons["p40.pins"].tap() }
        print("MSUI_MAP \(steps)")
        func center(_ s: String) -> (Double, Double) {
            let p = s.split(separator: " ")[0].split(separator: ","); return (Double(p[0]) ?? 999, Double(p[1]) ?? 999)
        }
        func near(_ s: String, _ lat: Double, _ lon: Double) -> Bool {
            let c = center(s); return abs(c.0 - lat) < 1.5 && abs(c.1 - lon) < 1.5
        }
        XCTAssertTrue(near(start, 46.6, -122.5) && start.hasSuffix("position=automatic"), start)
        XCTAssertTrue(near(other, 4.6, 39.2) && other.hasSuffix("position=automatic"), other)
        XCTAssertTrue(near(region, 51.5, -0.1) && region.hasSuffix("position=region"), region)
        XCTAssertTrue(near(regionPins, 51.5, -0.1), regionPins)
        XCTAssertTrue(near(auto, 46.6, -122.5) && auto.hasSuffix("position=automatic"), auto)
        XCTAssertTrue(user.hasSuffix("position=user") && !near(user, 46.6, -122.5), user)
        XCTAssertEqual(center(userPins).0, center(user).0, accuracy: 0.2, userPins)
        XCTAssertEqual(center(userPins).1, center(user).1, accuracy: 0.2, userPins)
    }

    // The app ignores PositionChanged (PlainProbeTests.test33MapAutoIgnoredWrites): the user pan stays,
    // the model stays "automatic", and new pins refit the camera.
    func test4MapIgnoredPositionChanged() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Map"].tap()
        XCTAssertTrue(app.buttons["p40.ignore"].waitForExistence(timeout: 10))
        let start = cam(app, after: "none")
        app.buttons["p40.ignore"].tap()
        var last = app.staticTexts["p40.cam"].label
        app.otherElements["p40.map"].firstMatch.swipeLeft()
        let user = cam(app, after: last)
        Thread.sleep(forTimeInterval: 3)
        let later = app.staticTexts["p40.cam"].label + " " + app.staticTexts["p40.pos"].label
        last = app.staticTexts["p40.cam"].label
        app.buttons["p40.pins"].tap()
        let pins = cam(app, after: last)
        print("MSUI_IGN start=\(start) user=\(user) later=\(later) pins=\(pins)")
        XCTAssertNotEqual(user.split(separator: " ")[0], start.split(separator: " ")[0], user)
        XCTAssertEqual(later.split(separator: " ")[0], user.split(separator: " ")[0], "snapped back: \(later)")
        XCTAssertTrue(later.hasSuffix("position=automatic"), later)
        XCTAssertTrue(pins.hasPrefix("5.0,39.2") || pins.hasPrefix("4."), "no refit: \(pins)")
    }

    // BaristaNotes .43: with the same pins, a region or ResetToken change and a pop back to the map page
    // (keyboard open or not) must keep each pin visible, over its coordinate, and in the accessibility tree.
    func test6PinsFollowCameraAndPop() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Map"].tap()
        XCTAssertTrue(app.buttons["p40.near"].waitForExistence(timeout: 10))
        let sea = app.buttons["p40.map.pin.sea"], por = app.buttons["p40.map.pin.por"]
        func frames(_ label: String) -> [CGRect] {
            Thread.sleep(forTimeInterval: 2.5)
            shot("dotnet-p40-pins-\(label)")
            let f = [sea, por].map { $0.exists ? $0.frame : .null }
            print("MSUI_PINFRAME \(label) sea=\(f[0]) por=\(f[1]) hittable=\(sea.exists && sea.isHittable),\(por.exists && por.isHittable)")
            return f
        }
        func same(_ a: [CGRect], _ b: [CGRect], _ label: String) {
            for (x, y) in zip(a, b) {
                XCTAssertFalse(y.isNull, "\(label): pin is missing")
                XCTAssertEqual(x.midX, y.midX, accuracy: 3, label)
                XCTAssertEqual(x.midY, y.midY, accuracy: 3, label)
            }
        }
        app.buttons["p40.near"].tap()
        let near = frames("near")
        XCTAssertTrue(sea.exists && por.exists, "pins are not in the accessibility tree after a region change")
        XCTAssertTrue(sea.isHittable && por.isHittable, "pins are not hittable after a region change")
        XCTAssertEqual(sea.label, "Seattle")
        app.buttons["p40.reset"].tap()
        same(near, frames("reset"), "reset")
        // Plain SwiftUI (PlainProbeTests.test35MapPop) moves a region camera south after a pop back to the
        // Map page (46.50 -> 44.95), so a pin may leave the map. Each visible pin must stay over its
        // coordinate for the camera MapKit reports: its y moves by the camera's Mercator shift.
        func merc(_ lat: Double) -> Double { log(tan(.pi / 4 + lat * .pi / 360)) }
        let perMerc = (near[1].midY - near[0].midY) / (merc(47.61) - merc(45.52))
        func overCoordinate(_ label: String) {
            let f = frames(label)
            let lat = Double(app.staticTexts["p40.cam"].label.split(separator: ",")[0]) ?? .nan
            let expected = near[1].midY + (merc(lat) - merc(46.5)) * perMerc
            XCTAssertTrue(por.exists && por.isHittable, "\(label): Portland pin is missing")
            XCTAssertEqual(f[1].midX, near[1].midX, accuracy: 3, label)
            XCTAssertEqual(f[1].midY, expected, accuracy: 8, "\(label): pin is not over its coordinate (camera \(lat))")
            if !f[0].isNull && sea.isHittable {
                XCTAssertEqual(f[0].midY, expected - (near[1].midY - near[0].midY), accuracy: 8, label)
            }
        }
        app.buttons["p40.mappush"].tap()
        let note = app.textFields["p40.note"]
        XCTAssertTrue(note.waitForExistence(timeout: 10))
        note.tap()
        XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5), "no keyboard")
        app.buttons["p40.cancel"].tap()
        XCTAssertTrue(app.buttons["p40.near"].waitForExistence(timeout: 10))
        overCoordinate("pop-keyboard")
        app.buttons["p40.mappush"].tap()
        XCTAssertTrue(app.buttons["p40.cancel"].waitForExistence(timeout: 10))
        app.buttons["p40.cancel"].tap()
        XCTAssertTrue(app.buttons["p40.near"].waitForExistence(timeout: 10))
        overCoordinate("pop")
    }

    // BaristaNotes .43 gap 2: Focused + FocusChanged on a TextEditor is a binding, like @FocusState
    // (PlainProbeTests.test36TextEditorFocusState): false closes the keyboard (Done), also before a pop (Cancel).
    func test7TextEditorFocusBinding() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Map"].tap()
        XCTAssertTrue(app.buttons["p40.mappush"].waitForExistence(timeout: 10))
        app.buttons["p40.mappush"].tap()
        let story = app.textViews["p40.story"]
        XCTAssertTrue(story.waitForExistence(timeout: 10))
        story.tap()
        XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5), "no keyboard")
        XCTAssertEqual(app.staticTexts["p40.focus"].label, "focus=True", "FocusChanged did not report focus")
        app.buttons["p40.done"].tap()
        Thread.sleep(forTimeInterval: 1.5)
        shot("dotnet-p40-focus-done")
        XCTAssertFalse(app.keyboards.firstMatch.exists, "Focused=false did not close the keyboard")
        XCTAssertEqual(app.staticTexts["p40.focus"].label, "focus=False")
        story.tap()
        XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5), "no keyboard after a second tap")
        app.buttons["p40.cancel"].tap()
        XCTAssertTrue(app.buttons["p40.near"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1.5)
        shot("dotnet-p40-focus-cancel")
        XCTAssertFalse(app.keyboards.firstMatch.exists, "keyboard stays open after Cancel pops")
        XCTAssertTrue(app.buttons["p40.map.pin.sea"].exists || app.buttons["p40.map.pin.por"].exists, "no pins after the pop")
        print("MSUI_FOCUS ok")
    }

    // Gap 3: a modifier on a ComponentHost applies to the component (plain SwiftUI: any View takes a
    // modifier). Adding or removing it keeps the component's C# state, and its events still work.
    func test8ComponentHostModifiers() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        let count = app.staticTexts["p40.hostcount"], ref = app.staticTexts["p40.hostref"]
        let pad = app.buttons["p40.hostpad"], inc = count
        XCTAssertTrue(count.waitForExistence(timeout: 10))
        // In a Form row the accessibility frame is the row, so the row height shows the top padding.
        let x0 = count.frame.height
        XCTAssertEqual(count.frame.minX, ref.frame.minX, accuracy: 1, "host without modifiers moved")
        inc.tap()
        XCTAssertEqual(count.label, "count=1")
        pad.tap()
        Thread.sleep(forTimeInterval: 1)
        shot("dotnet-p40-host-padded")
        let x1 = count.frame.height
        print("MSUI_HOSTPAD x0=\(x0) x1=\(x1) ref=\(ref.frame.minX)")
        // The row minimum height absorbs part of the 40 pt (measured: +38.3 pt).
        XCTAssertGreaterThan(x1 - x0, 30, ".padding(.top, 40) on the host was not applied")
        XCTAssertEqual(count.label, "count=1", "component state was lost")
        inc.tap()
        XCTAssertEqual(count.label, "count=2", "component event does not work in a host with modifiers")
        pad.tap()
        Thread.sleep(forTimeInterval: 1)
        XCTAssertEqual(count.frame.height, x0, accuracy: 1, "padding stays after it was removed")
        XCTAssertEqual(count.label, "count=2")
    }

    // A Form.Title change keeps the Form's identity: the scroll position stays (plain test34: a background title).
    func test5TitleChangeKeepsScroll() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        let button = app.buttons["p40.title"]
        for _ in 0..<8 where !button.isHittable { app.swipeUp() }
        XCTAssertTrue(button.isHittable)
        Thread.sleep(forTimeInterval: 1)
        let before = button.frame
        button.tap()
        Thread.sleep(forTimeInterval: 1.5)
        let bars1 = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
        let after = button.frame
        button.tap()
        Thread.sleep(forTimeInterval: 1.5)
        let bars2 = app.navigationBars.allElementsBoundByIndex.map(\.identifier)
        let after2 = button.frame
        print("MSUI_TITLE before=\(before) after=\(after) bars=\(bars1) after2=\(after2) bars2=\(bars2)")
        shot("dotnet-p40-title")
        XCTAssertEqual(bars1, ["Renamed"]); XCTAssertEqual(bars2, ["Beans"])
        XCTAssertTrue(button.isHittable, "scroll reset: \(after2)")
        XCTAssertEqual(after.minY, before.minY, accuracy: 60)
    }
}
