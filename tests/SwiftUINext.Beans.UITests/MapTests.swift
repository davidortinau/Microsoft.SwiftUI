import XCTest

final class MapTests: XCTestCase {
    func testManagedMapSelectionAndCamera() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: "com.microsoft.swiftuinext.beans.slice")
        app.activate()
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
        app.buttons["shops.resize"].tap()
        expectReason("layout")
        capture("07-layout-change")
        expect("Selection: Annex; events: 14", on: selection)

        // Verify a fresh projected hit target after pan, reset, and resize.
        market.tap()
        expect("Selection: Market; events: 15", on: selection)
        capture("08-market-after-camera-changes")
        app.navigationBars.buttons.firstMatch.tap()
        XCTAssertTrue(open.waitForExistence(timeout: 5))
        let bean = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'beans.item.'")).firstMatch
        XCTAssertTrue(bean.exists)
        bean.tap()
        XCTAssertTrue(app.textFields["bean.name.input"].waitForExistence(timeout: 5))
        app.navigationBars.buttons.firstMatch.tap()
        XCTAssertTrue(open.waitForExistence(timeout: 5))
    }
}
