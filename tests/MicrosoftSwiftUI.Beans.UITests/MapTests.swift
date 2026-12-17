import XCTest

// Set TEST_RUNNER_BEANS_BUNDLE_ID for a device build with another bundle ID.
let beansBundleID = ProcessInfo.processInfo.environment["BEANS_BUNDLE_ID"] ?? "com.microsoft.microsoftswiftui.beans.slice"

final class MapTests: XCTestCase {
    func testManagedMapSelectionAndCamera() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: beansBundleID)
        app.terminate()
        app.launch()
        let open = app.buttons["beans.shops"]
        XCTAssertTrue(open.waitForExistence(timeout: 20), app.debugDescription)
        open.tap()
        let map = app.descendants(matching: .any)["shops.map"].firstMatch
        let selection = app.staticTexts["shops.selection"]
        let camera = app.staticTexts["shops.camera"]
        let market = app.buttons["shops.map.pin.market"]
        let annex = app.buttons["shops.map.pin.annex"]
        let mission = app.buttons["shops.map.pin.mission"]
        XCTAssertTrue(market.waitForExistence(timeout: 10), app.debugDescription)

        func expect(_ text: String, on element: XCUIElement) {
            let predicate = NSPredicate(format: "label == %@", text)
            XCTAssertEqual(XCTWaiter.wait(for: [
                XCTNSPredicateExpectation(predicate: predicate, object: element)
            ], timeout: 5), .completed, element.label)
        }
        func expectReason(_ reason: String) {
            let predicate = NSPredicate(format: "label BEGINSWITH %@", "Camera: \(reason);")
            XCTAssertEqual(XCTWaiter.wait(for: [
                XCTNSPredicateExpectation(predicate: predicate, object: camera)
            ], timeout: 5), .completed, camera.label)
        }
        func capture(_ name: String) {
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = name
            shot.lifetime = .keepAlways
            add(shot)
            print("MAP_TEST \(name) \(selection.label) \(camera.label)")
        }
        func at(_ point: CGPoint) -> XCUICoordinate {
            app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: point.x, dy: point.y))
        }
        func tapOffset(_ element: XCUIElement, _ x: CGFloat, _ y: CGFloat) {
            let frame = element.frame
            at(CGPoint(x: frame.midX + x, y: frame.midY + y)).tap()
        }

        // The entire 96 x 44 point pin is one button. No geometric approximation
        // of MapKit's undocumented annotation hit area is used.
        market.tap()
        expect("Selection: Market; events: 1", on: selection)
        XCTAssertEqual(market.value as? String, "Selected")
        capture("01-market-selected")
        market.tap()
        expect("Selection: None; events: 2", on: selection)
        tapOffset(market, 45, 0)
        expect("Selection: Market; events: 3", on: selection)
        tapOffset(market, -45, 0)
        expect("Selection: None; events: 4", on: selection)
        tapOffset(market, 0, -19)
        expect("Selection: Market; events: 5", on: selection)
        tapOffset(market, 0, 19)
        expect("Selection: None; events: 6", on: selection)
        market.tap()
        expect("Selection: Market; events: 7", on: selection)
        tapOffset(market, 55, 0)
        expect("Selection: None; events: 8", on: selection)
        capture("02-empty-near-edge-cleared")

        // Both sample pins have exactly the same coordinate. Last in the array
        // is on top, and a tap must emit only one event.
        annex.tap()
        expect("Selection: Annex; events: 9", on: selection)
        annex.tap()
        expect("Selection: None; events: 10", on: selection)
        annex.tap()
        expect("Selection: Annex; events: 11", on: selection)
        capture("03-overlap-annex-selected")
        let rect = map.frame
        at(CGPoint(x: rect.maxX - 20, y: rect.minY + 25)).tap()
        expect("Selection: None; events: 12", on: selection)

        app.buttons["shops.separate"].tap()
        mission.tap()
        expect("Selection: Mission; events: 13", on: selection)
        annex.tap()
        expect("Selection: Annex; events: 14", on: selection)
        capture("04-separated-pins")

        // A map pan must not clear the managed selection or scroll the list.
        let before = map.frame
        let start = at(CGPoint(x: before.midX, y: before.minY + 35))
        let end = at(CGPoint(x: before.midX + 60, y: before.minY + 65))
        start.press(forDuration: 0.1, thenDragTo: end)
        expectReason("user")
        expect("Selection: Annex; events: 14", on: selection)
        XCTAssertEqual(map.frame.minY, before.minY, accuracy: 1)
        capture("05-user-pan")
        let afterPan = camera.label
        sleep(2)
        XCTAssertEqual(camera.label, afterPan, "Idle must not produce camera moves")

        let rowStart = at(CGPoint(x: before.midX, y: before.maxY + 25))
        let rowEnd = at(CGPoint(x: before.midX, y: before.maxY - 55))
        rowStart.press(forDuration: 0.1, thenDragTo: rowEnd)
        XCTAssertLessThan(map.frame.minY, before.minY - 10, "Dragging a row must scroll the page")
        sleep(1)
        XCTAssertEqual(camera.label, afterPan, "Page scroll after pan is not a user camera move")
        capture("05b-page-scroll-after-pan")
        rowEnd.press(forDuration: 0.1, thenDragTo: rowStart)
        sleep(1)
        XCTAssertEqual(camera.label, afterPan, "Return scroll is not a user camera move")

        app.maps.firstMatch.pinch(withScale: 2, velocity: 1)
        expectReason("user")
        XCTAssertNotEqual(camera.label, afterPan, "Zoom must emit a new camera event")
        expect("Selection: Annex; events: 14", on: selection)
        capture("05c-user-zoom")

        app.buttons["shops.reset"].tap()
        expectReason("programmatic")
        capture("06-programmatic-reset")
        // On smaller screens the lazy page has not built the button yet.
        let resize = app.buttons["shops.resize"]
        for _ in 0..<4 where !resize.isHittable {
            let mapFrame = map.frame
            at(CGPoint(x: mapFrame.midX, y: mapFrame.maxY + 60))
                .press(forDuration: 0.1, thenDragTo: at(CGPoint(x: mapFrame.midX, y: mapFrame.maxY - 40)))
            sleep(1)
        }
        resize.tap()
        expectReason("layout")
        capture("07-layout-change")
        expect("Selection: Annex; events: 14", on: selection)

        // Verify a fresh projected hit target after pan, reset, and resize.
        market.tap()
        expect("Selection: Market; events: 15", on: selection)
        capture("08-market-after-camera-changes")
        goBack(app)
        XCTAssertTrue(open.waitForExistence(timeout: 5))
        let bean = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'beans.item.'")).firstMatch
        XCTAssertTrue(bean.exists)
        bean.tap()
        XCTAssertTrue(app.textFields["bean.name.input"].waitForExistence(timeout: 5))
        goBack(app)
        XCTAssertTrue(open.waitForExistence(timeout: 5))
    }

    // Gestures the simulator cannot do well: double-tap zoom and two-finger rotate.
    func testDoubleTapZoomAndRotate() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: beansBundleID)
        app.terminate()
        app.launch()
        let open = app.buttons["beans.shops"]
        XCTAssertTrue(open.waitForExistence(timeout: 20), app.debugDescription)
        open.tap()
        let map = app.maps.firstMatch
        let selection = app.staticTexts["shops.selection"]
        let camera = app.staticTexts["shops.camera"]
        let market = app.buttons["shops.map.pin.market"]
        XCTAssertTrue(market.waitForExistence(timeout: 10), app.debugDescription)
        market.tap()
        let selected = NSPredicate(format: "label BEGINSWITH %@", "Selection: Market;")
        XCTAssertEqual(XCTWaiter.wait(for: [XCTNSPredicateExpectation(predicate: selected, object: selection)], timeout: 5), .completed)
        let selectedLabel = selection.label

        func expectNewUserCamera(after previous: String, _ name: String) -> String {
            let predicate = NSPredicate(format: "label BEGINSWITH %@ AND label != %@", "Camera: user;", previous)
            XCTAssertEqual(XCTWaiter.wait(for: [XCTNSPredicateExpectation(predicate: predicate, object: camera)], timeout: 5), .completed, camera.label)
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = name
            shot.lifetime = .keepAlways
            add(shot)
            print("MAP_TEST \(name) \(selection.label) \(camera.label)")
            return camera.label
        }

        // Double-tap an empty corner, away from the pins.
        let start = camera.label
        map.coordinate(withNormalizedOffset: CGVector(dx: 0.15, dy: 0.2)).doubleTap()
        let afterDoubleTap = expectNewUserCamera(after: start, "09-double-tap-zoom")

        map.rotate(CGFloat.pi / 3, withVelocity: 1)
        _ = expectNewUserCamera(after: afterDoubleTap, "10-rotate")
        // A double-tap zoom is not an empty-map tap: the selection stays.
        XCTAssertEqual(selection.label, selectedLabel)
    }

    // onMapCameraChange(frequency:): .onEnd sends one event for a pan, .continuous sends events while it moves.
    func testCameraChangeFrequency() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: beansBundleID)
        app.terminate()
        app.launch()
        let open = app.buttons["beans.shops"]
        XCTAssertTrue(open.waitForExistence(timeout: 20), app.debugDescription)
        open.tap()
        let map = app.maps.firstMatch
        let camera = app.staticTexts["shops.camera"]
        let frequency = app.buttons["shops.frequency"]
        XCTAssertTrue(app.buttons["shops.map.pin.market"].waitForExistence(timeout: 10), app.debugDescription)

        func events() -> Int {
            Int(camera.label.components(separatedBy: "events: ").last ?? "") ?? -1
        }
        func settledEvents() -> Int {
            var last = events()
            for _ in 0..<10 {
                Thread.sleep(forTimeInterval: 0.5)
                let now = events()
                if now == last { return now }
                last = now
            }
            return last
        }
        func slowPan(_ name: String) -> Int {
            let before = settledEvents()
            map.coordinate(withNormalizedOffset: CGVector(dx: 0.2, dy: 0.5)).press(
                forDuration: 0.2, thenDragTo: map.coordinate(withNormalizedOffset: CGVector(dx: 0.8, dy: 0.5)),
                withVelocity: .slow, thenHoldForDuration: 0.2)
            let delta = settledEvents() - before
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = name
            shot.lifetime = .keepAlways
            add(shot)
            print("MAP_TEST \(name) delta=\(delta) \(camera.label)")
            return delta
        }

        // Plain SwiftUI sends 2 equal events at first layout (review-e2bbeba L3 probe).
        XCTAssertEqual(settledEvents(), 2, camera.label)
        let onEnd = slowPan("11-pan-on-end")
        XCTAssertEqual(onEnd, 1, camera.label)
        frequency.tap()
        XCTAssertTrue(frequency.label.contains("continuous"), frequency.label)
        let continuous = slowPan("12-pan-continuous")
        XCTAssertGreaterThan(continuous, 1, camera.label)
    }

    // iOS 27 on device shows the back button outside a navigation-bar element.
    private func goBack(_ app: XCUIApplication) {
        let barButton = app.navigationBars.buttons.firstMatch
        if barButton.exists { barButton.tap(); return }
        let back = app.descendants(matching: .any)["BackButton"].firstMatch
        XCTAssertTrue(back.waitForExistence(timeout: 5), app.debugDescription)
        back.tap()
    }
}
