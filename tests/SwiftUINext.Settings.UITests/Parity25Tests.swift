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

    // R8-2: a pop does not expand the bar. The released build keeps a bar that was minimized on the
    // pushed page minimized after Back.
    func test3BackAfterMinimizeKeepsMinimizedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        let open = el(app, "native.p25.study.open")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        open.tap()
        XCTAssertTrue(el(app, "native.p25.pushed.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !collapsed(app, "Study") }, "the push shows the expanded bar")
        XCTAssertTrue(minimize(app, "Study"), "the bar minimizes on the pushed page")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.pushed.status").exists && el(app, "native.p25.study.p1").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS study back: study.value=\(tab(app, "Study").value as? String ?? "")")
        shot("p25-study-back")
        XCTAssertTrue(collapsed(app, "Study"), "Back keeps the minimized bar")
    }

    func test4SplitBackAfterMinimizeKeepsMinimizedBar() {
        let app = launch()
        el(app, "native.p25.row.2").tap()
        XCTAssertTrue(el(app, "native.p25.detail.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !collapsed(app, "Settings") }, "the page shows the expanded bar")
        XCTAssertTrue(minimize(app, "Settings"), "the bar minimizes on the detail page")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(el(app, "native.p25.row.2").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.detail.status").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS split back: settings.value=\(tab(app, "Settings").value as? String ?? "")")
        shot("p25-settings-back-minimized")
        XCTAssertTrue(collapsed(app, "Settings"), "Back to the list keeps the minimized bar")
    }

    /// R8-2 (app path): Library > Vocabulary > word > Back. The pushed editor hides the tab bar.
    func test5BackFromTabBarHiddenPageKeepsMinimizedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        let open = el(app, "native.p25.study.openHidden")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        XCTAssertTrue(minimize(app, "Study") || collapsed(app, "Study"), "the bar minimizes on the list")
        XCTAssertTrue(open.isHittable)
        open.tap()
        XCTAssertTrue(el(app, "native.p25.hidden.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !app.tabBars.firstMatch.exists || !app.tabBars.firstMatch.isHittable }, "the editor hides the bar")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.hidden.status").exists && el(app, "native.p25.study.p1").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS hidden back: study.value=\(tab(app, "Study").value as? String ?? "") buttons=\(app.tabBars.firstMatch.buttons.count)")
        shot("p25-hidden-back")
        XCTAssertTrue(collapsed(app, "Study"), "Back from a page that hides the bar keeps the minimized bar")
    }

    /// R8-11: an outer Toolbar item (the app's Sam entry) follows the items of the page it wraps.
    func test6OuterToolbarItemFollowsPageItems() {
        let app = launch()
        tab(app, "Study").tap()
        let open = el(app, "native.p25.study.openHidden")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        open.tap()
        XCTAssertTrue(el(app, "native.p25.hidden.status").waitForExistence(timeout: 5))
        let ask = el(app, "native.p25.hidden.ask"), delete = el(app, "native.p25.hidden.delete"), save = el(app, "native.p25.hidden.save")
        XCTAssertTrue(ask.waitForExistence(timeout: 3) && delete.exists && save.exists)
        RunLoop.current.run(until: Date().addingTimeInterval(0.5))
        print("R811 ask label=\(ask.label) value=\(ask.value as? String ?? "-")")
        print("R811 x: delete=\(delete.frame.minX) save=\(save.frame.minX) ask=\(ask.frame.minX)")
        shot("p25-r811-toolbar-order")
        XCTAssertLessThan(delete.frame.minX, save.frame.minX, "the page items keep their order")
        XCTAssertLessThan(save.frame.minX, ask.frame.minX, "the outer item follows the page items")
        XCTAssertTrue(ask.isHittable, "the overlay toolbar item still takes taps")
        XCTAssertEqual(ask.value as? String, "3 items", "ActionButton.BadgeCount shows a count badge")
    }
}
