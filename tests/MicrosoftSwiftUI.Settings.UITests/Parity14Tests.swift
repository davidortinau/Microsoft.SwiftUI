import XCTest

// The .14 SentenceStudio items in the -SwiftUIScreen p14 sample: a Form Button with Style "automatic" takes a tap on all of
// its row, Tab.BadgeCount, and a BlockingOverlay with an optional Cancel around the tab shell.
final class Parity14Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p14"])
        XCTAssertTrue(el(app, "native.p14.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func status(_ app: XCUIApplication) -> String { el(app, "native.p14.status").label }

    /// Taps a point of the screen: x is a fraction of the screen width, y is in points.
    private func tap(_ app: XCUIApplication, x: CGFloat, y: CGFloat) {
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: app.frame.width * x, dy: y)).tap()
    }

    private func reset(_ app: XCUIApplication) {
        el(app, "native.p14.reset").tap()
        XCTAssertTrue(waitFor { self.status(app).hasPrefix("last=none") }, status(app))
        // The row highlight of the tapped Reset row ends before the next tap.
        RunLoop.current.run(until: Date().addingTimeInterval(0.6))
    }

    func test1FormButtonTakesTapOnAllOfItsRow() {
        let app = launch()
        // Style "automatic" (the SwiftUI default): all of the row. 0.1 is on the leading inset (on the
        // symbol for the icon row), 0.95 is near the trailing edge.
        for (id, expected) in [("native.p14.textButton", "text"), ("native.p14.iconButton", "icon")] {
            let y = el(app, id).frame.midY
            for x in [0.1, 0.5, 0.8, 0.95] as [CGFloat] {
                reset(app)
                tap(app, x: x, y: y)
                XCTAssertTrue(waitFor(2) { self.status(app).hasPrefix("last=\(expected) ") }, "\(id) at x=\(x): \(status(app))")
            }
        }
        // Style "plain" (set on the button): the label only, as SwiftUI .plain in a Form.
        let y = el(app, "native.p14.plainButton").frame.midY
        reset(app)
        tap(app, x: 0.1, y: y)
        XCTAssertTrue(waitFor(2) { self.status(app).hasPrefix("last=plain ") }, status(app))
        reset(app)
        tap(app, x: 0.8, y: y)
        RunLoop.current.run(until: Date().addingTimeInterval(1))
        XCTAssertTrue(status(app).hasPrefix("last=none"), status(app))
        shot("p14-hit-area")
    }

    private func samTab(_ app: XCUIApplication) -> XCUIElement { app.tabBars.buttons.element(boundBy: 0) }

    func test2TabBadgeCountShowsAndHidesAtZero() {
        let app = launch()
        let tab = samTab(app)
        XCTAssertTrue(tab.waitForExistence(timeout: 5))
        print("P14_BADGE start label=\(tab.label) value=\(String(describing: tab.value))")
        // A UITabBarItem badge is the value of the tab button.
        XCTAssertEqual(tab.value as? String, "3 items", "\(String(describing: tab.value))")
        shot("p14-badge-3")

        el(app, "native.p14.unreadAdd").tap()
        XCTAssertTrue(waitFor { (tab.value as? String) == "4 items" }, "\(String(describing: tab.value))")

        el(app, "native.p14.unreadClear").tap()
        XCTAssertTrue(waitFor { self.status(app).contains("unread=0") })
        XCTAssertTrue(waitFor { ((tab.value as? String) ?? "").isEmpty }, "\(String(describing: tab.value))")
        print("P14_BADGE zero value=\(String(describing: tab.value))")
        shot("p14-badge-0")
    }

    func test3OverlayBlocksContentAndCancelEndsIt() {
        let app = launch()
        let overlay = el(app, "native.p14.overlay")
        XCTAssertFalse(overlay.exists)
        el(app, "native.p14.check").tap()
        XCTAssertTrue(overlay.waitForExistence(timeout: 5))
        XCTAssertTrue(el(app, "native.p14.overlay.status").exists)
        XCTAssertEqual(el(app, "native.p14.overlay.status").label, "Checking for a free slot…")
        XCTAssertTrue(el(app, "native.p14.overlay.spinner").exists)
        XCTAssertTrue(el(app, "native.p14.overlay.cancelButton").exists)
        // Taps on the content (the scrim) do nothing. The content gets .accessibilityHidden, but
        // XCUITest still lists the hosted Form rows, so VoiceOver exclusion is not asserted here.
        shot("p14-overlay-cancellable")
        tap(app, x: 0.5, y: 150)
        tap(app, x: 0.25, y: app.frame.height - 40)
        XCTAssertTrue(overlay.exists, "a tap on the scrim does not end the wait")

        el(app, "native.p14.overlay.cancelButton").tap()
        XCTAssertTrue(waitFor { !overlay.exists })
        XCTAssertTrue(waitFor { self.status(app).contains("last=check:cancel ") }, status(app))
        // The scrim taps did not reach the tab bar or the rows.
        XCTAssertTrue(status(app).contains("taps=0"), status(app))
        XCTAssertTrue(el(app, "native.p14.status").exists)
        shot("p14-overlay-cancelled")
    }

    func test4OverlayWithoutCancelEndsFromCSharp() {
        let app = launch()
        let overlay = el(app, "native.p14.overlay")
        el(app, "native.p14.cancellable").coordinate(withNormalizedOffset: CGVector(dx: 0.93, dy: 0.5)).tap()
        XCTAssertTrue(waitFor { self.status(app).contains("last=cancellable:False") }, status(app))
        el(app, "native.p14.check").tap()
        XCTAssertTrue(overlay.waitForExistence(timeout: 5))
        XCTAssertFalse(el(app, "native.p14.overlay.cancelButton").exists, "no Cancel when the check cannot be cancelled")
        shot("p14-overlay-no-cancel")
        // A tap on the place of the second tab does not change the tab.
        tap(app, x: 0.75, y: app.frame.height - 40)
        XCTAssertTrue(waitFor(8) { !overlay.exists })
        XCTAssertTrue(waitFor { self.status(app).contains("last=check:done ") }, status(app))
        shot("p14-overlay-ended")
    }
}
