import XCTest

// R3-2 in the -NextScreen p25tabs sample: after a scroll minimizes the tab bar, the next page shows the
// expanded bar (as the released 0.1.x build does), in a collapsed SplitView and on a NavigationStack push.
final class Parity25Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let end = Date().addingTimeInterval(timeout)
        while Date() < end {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func launch() -> XCUIApplication {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p25tabs"])
        XCTAssertTrue(el(app, "native.p25.status").waitForExistence(timeout: 15))
        return app
    }

    private func tab(_ app: XCUIApplication, _ title: String) -> XCUIElement { app.tabBars.buttons[title].firstMatch }

    private func collapsed(_ app: XCUIApplication, _ title: String) -> Bool {
        (tab(app, title).value as? String ?? "").contains("Collapsed")
    }

    private func minimize(_ app: XCUIApplication, _ selected: String) -> Bool {
        for _ in 0..<4 {
            let start = app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.7))
            start.press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.35)))
            if waitFor(2, { collapsed(app, selected) }) { return true }
        }
        return false
    }

    func test1SplitPageAfterMinimizeShowsExpandedBar() {
        let app = launch()
        XCTAssertTrue(minimize(app, "Settings"), "the bar minimizes on scroll down")
        shot("p25-settings-minimized")
        let row = el(app, "native.p25.row.12")
        for _ in 0..<4 where !(row.exists && row.isHittable) { app.swipeUp() }
        XCTAssertTrue(collapsed(app, "Settings"), "the bar is collapsed before the page opens")
        row.tap()
        XCTAssertTrue(el(app, "native.p25.detail.status").waitForExistence(timeout: 5))
        let study = tab(app, "Study")
        let expanded = waitFor(3) { study.exists && study.isHittable && !collapsed(app, "Settings") }
        print("P25_TABS split page: study.exists=\(study.exists) settings.value=\(tab(app, "Settings").value as? String ?? "")")
        shot("p25-settings-page")
        XCTAssertTrue(expanded, "the opened page shows the expanded tab bar")

        // Back to the list, then another page: the bar is still expanded.
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(row.waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { study.exists && study.isHittable }, "the list after Back shows the expanded bar")
        shot("p25-settings-back")
    }

    func test2PushAfterMinimizeShowsExpandedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        XCTAssertTrue(minimize(app, "Study"), "the bar minimizes on scroll down")
        let open = el(app, "native.p25.study.open")
        for _ in 0..<6 where !(open.exists && open.isHittable) { app.swipeUp() }
        XCTAssertTrue(collapsed(app, "Study"), "the bar is collapsed before the push")
        open.tap()
        XCTAssertTrue(el(app, "native.p25.pushed.status").waitForExistence(timeout: 5))
        let settings = tab(app, "Settings")
        let expanded = waitFor(3) { settings.exists && settings.isHittable && !collapsed(app, "Study") }
        print("P25_TABS pushed page: settings.exists=\(settings.exists) study.value=\(tab(app, "Study").value as? String ?? "")")
        shot("p25-study-pushed")
        XCTAssertTrue(expanded, "the pushed page shows the expanded tab bar")
    }
}
