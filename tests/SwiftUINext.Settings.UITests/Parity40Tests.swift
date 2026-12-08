import XCTest

// The BaristaNotes .40 gaps (-NextScreen p40). The plain SwiftUI reference is PlainProbeTests.test31NavTitle.
final class Parity40Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }
    private func titles(_ app: XCUIApplication) -> [String] {
        app.navigationBars.staticTexts.allElementsBoundByIndex.map(\.label)
    }

    // .navigationTitle on a stack root and on a pushed view shows with no Form.Title, as in plain SwiftUI.
    func test1NavigationTitle() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        Thread.sleep(forTimeInterval: 0.8)
        let root = titles(app)
        shot("next-p40-root")
        app.buttons["p40.push"].tap()
        XCTAssertTrue(app.staticTexts["p40.detailbody"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1.2)
        let detail = titles(app)
        shot("next-p40-detail")
        print("NEXT_NAVTITLE root=\(root) detail=\(detail)")
        XCTAssertEqual(root, ["Beans"])
        XCTAssertEqual(detail, ["Edit bean"])
    }

    // The tab bar items and the map pins are accessibility elements that a test can find and tap.
    func test2TabsAndPins() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        let tabs = app.tabBars.buttons.allElementsBoundByIndex.map(\.label)
        let all = app.buttons.allElementsBoundByIndex.map { "\($0.identifier)|\($0.label)" }
        print("NEXT_TABS tabBarButtons=\(tabs) buttons=\(all)")
        let mapTab = app.tabBars.buttons["Map"].exists ? app.tabBars.buttons["Map"] : app.buttons["Map"]
        XCTAssertTrue(mapTab.exists, "Map tab item is not an accessibility element")
        mapTab.tap()
        XCTAssertTrue(app.buttons["p40.pins"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 2)
        shot("next-p40-map")
        let pins = app.descendants(matching: .any).allElementsBoundByIndex
            .filter { $0.identifier.hasPrefix("p40.map") || ["Seattle", "Portland"].contains($0.label) }
            .map { "\($0.elementType.rawValue):\($0.identifier)|\($0.label)" }
        print("NEXT_PINS \(pins)")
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
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p40"])
        XCTAssertTrue(app.staticTexts["p40.body"].waitForExistence(timeout: 15))
        app.tabBars.buttons["Map"].tap()
        XCTAssertTrue(app.buttons["p40.pins"].waitForExistence(timeout: 10))
        var steps: [String] = []
        func step(_ name: String, _ action: () -> Void) -> String {
            let last = app.staticTexts["p40.cam"].label
            action()
            let c = cam(app, after: last)
            steps.append("\(name)=\(c)"); shot("next-p40-map-\(name)")
            return c
        }
        let start = cam(app, after: "none"); steps.append("start=\(start)"); shot("next-p40-map-start")
        let other = step("otherpins") { app.buttons["p40.pins"].tap() }
        let region = step("region") { app.buttons["p40.region"].tap() }
        let regionPins = step("regionpins") { app.buttons["p40.pins"].tap() }
        let auto = step("auto") { app.buttons["p40.auto"].tap() }
        let user = step("user") { app.otherElements["p40.map"].firstMatch.swipeLeft() }
        let userPins = step("userpins") { app.buttons["p40.pins"].tap() }
        print("NEXT_MAP \(steps)")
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
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p40"])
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
        print("NEXT_IGN start=\(start) user=\(user) later=\(later) pins=\(pins)")
        XCTAssertNotEqual(user.split(separator: " ")[0], start.split(separator: " ")[0], user)
        XCTAssertEqual(later.split(separator: " ")[0], user.split(separator: " ")[0], "snapped back: \(later)")
        XCTAssertTrue(later.hasSuffix("position=automatic"), later)
        XCTAssertTrue(pins.hasPrefix("5.0,39.2") || pins.hasPrefix("4."), "no refit: \(pins)")
    }

    // A Form.Title change keeps the Form's identity: the scroll position stays (plain test34: a background title).
    func test5TitleChangeKeepsScroll() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p40"])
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
        print("NEXT_TITLE before=\(before) after=\(after) bars=\(bars1) after2=\(after2) bars2=\(bars2)")
        shot("next-p40-title")
        XCTAssertEqual(bars1, ["Renamed"]); XCTAssertEqual(bars2, ["Beans"])
        XCTAssertTrue(button.isHittable, "scroll reset: \(after2)")
        XCTAssertEqual(after.minY, before.minY, accuracy: 60)
    }
}
