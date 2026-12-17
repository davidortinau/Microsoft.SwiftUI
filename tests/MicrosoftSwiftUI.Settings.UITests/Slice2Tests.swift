import XCTest

// SentenceStudio slice 2 runtime features in the -SwiftUIScreen slice2 sample: determinate progress, a
// C#-driven countdown ring, button styles and disabled state, an image from bytes, a sheet, a
// full-screen cover with zoom, and a toolbar item.
final class Slice2Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "slice2"])
        XCTAssertTrue(SwiftUIShell.element(app, "native.slice2.progress").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func label(_ app: XCUIApplication, _ id: String) -> String {
        let element = el(app, id)
        _ = element.waitForExistence(timeout: 5)
        return element.label
    }

    /// The principal toolbar caption: "last=<button> dismissed=<presentation:reason>".
    private func status(_ app: XCUIApplication) -> String { label(app, "native.slice2.status") }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func scrollTo(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        let element = el(app, id)
        var swipes = 0
        // Search down first, then back up: a List drops cells that are off screen.
        while (!element.exists || !element.isHittable) && swipes < 12 {
            if swipes < 6 { app.swipeUp(velocity: .slow) } else { app.swipeDown(velocity: .slow) }
            swipes += 1
        }
        XCTAssertTrue(element.exists, id)
        return element
    }

    func test1DeterminateProgressSteps() {
        let app = launch()
        let progress = el(app, "native.slice2.progress")
        XCTAssertEqual(progress.value as? String, "0%")
        SwiftUIShell.tap(el(app, "native.slice2.progress.next"))
        XCTAssertTrue(waitFor { progress.value as? String == "25%" }, "\(String(describing: progress.value))")
        for _ in 0..<3 { SwiftUIShell.tap(el(app, "native.slice2.progress.next")) }
        XCTAssertTrue(waitFor { progress.value as? String == "100%" }, "\(String(describing: progress.value))")
        // At the end the C# state disables the button.
        XCTAssertTrue(waitFor { !self.el(app, "native.slice2.progress.next").isEnabled })
        shot("slice2-progress-complete")
        SwiftUIShell.tap(el(app, "native.slice2.progress.reset"))
        XCTAssertTrue(waitFor { progress.value as? String == "0%" })
        XCTAssertTrue(el(app, "native.slice2.progress.next").isEnabled)
    }

    func test2CountdownRingIsDrivenByCSharp() {
        let app = launch()
        let gauge = el(app, "native.slice2.timer")
        XCTAssertEqual(gauge.value as? String, "5s")
        SwiftUIShell.tap(el(app, "native.slice2.timer.start"))
        XCTAssertTrue(waitFor { self.el(app, "native.slice2.timer.state").label == "running" })
        XCTAssertFalse(el(app, "native.slice2.timer.start").isEnabled)
        XCTAssertTrue(waitFor(4) { gauge.value as? String == "3s" }, "\(String(describing: gauge.value))")
        shot("slice2-countdown-running")
        XCTAssertTrue(waitFor(6) { gauge.value as? String == "0s" }, "\(String(describing: gauge.value))")
        XCTAssertTrue(waitFor { self.el(app, "native.slice2.timer.state").label == "expired" })
        XCTAssertTrue(el(app, "native.slice2.timer.start").isEnabled)
        shot("slice2-countdown-expired")
    }

    func test3ButtonStylesTapAndDisable() {
        let app = launch()
        let destructive = scrollTo(app, "native.slice2.button.bordered.destructive")
        destructive.tap()
        XCTAssertTrue(waitFor { self.status(app).hasPrefix("last=bordered.destructive ") })
        let wide = scrollTo(app, "native.slice2.button.wide")
        wide.tap()
        XCTAssertTrue(waitFor { self.status(app).hasPrefix("last=wide ") })
        // The wide button fills the row.
        XCTAssertGreaterThan(wide.frame.width, app.windows.firstMatch.frame.width * 0.7)
        shot("slice2-buttons-enabled")

        let toggle = scrollTo(app, "native.slice2.enabled")
        let toggleSwitch = toggle.switches.firstMatch.exists ? toggle.switches.firstMatch : toggle
        toggleSwitch.tap()
        XCTAssertTrue(waitFor { !self.el(app, "native.slice2.button.wide").isEnabled })
        for id in ["automatic", "bordered", "borderedProminent", "borderless", "plain", "bordered.destructive"] {
            XCTAssertFalse(el(app, "native.slice2.button.\(id)").isEnabled, id)
        }
        _ = scrollTo(app, "native.slice2.button.automatic")
        shot("slice2-buttons-disabled")
        toggleSwitch.tap()
        XCTAssertTrue(waitFor { self.el(app, "native.slice2.button.wide").isEnabled })
    }

    func test4ToolbarOpensSheetAndDismissReportsToCSharp() {
        let app = launch()
        SwiftUIShell.tap(el(app, "native.slice2.sheet.open"))
        let text = el(app, "native.slice2.sheet.text")
        XCTAssertTrue(text.waitForExistence(timeout: 5))
        shot("slice2-sheet-medium")
        // Swipe the sheet down: native code reports the dismissal, and C# clears its state.
        app.swipeDown(velocity: .fast)
        if text.exists { app.swipeDown(velocity: .fast) }
        XCTAssertTrue(text.waitForNonExistence(timeout: 5))
        XCTAssertTrue(waitFor { self.status(app).hasSuffix(" dismissed=sheet:dismissed") })
        // Open again (the state was cleared). C# rejects the next swipe-dismiss, so the sheet comes back.
        SwiftUIShell.tap(el(app, "native.slice2.sheet.open"))
        XCTAssertTrue(text.waitForExistence(timeout: 5))
        let keep = el(app, "native.slice2.sheet.keep")
        (keep.switches.firstMatch.exists ? keep.switches.firstMatch : keep).tap()
        app.swipeDown(velocity: .fast)
        if text.exists { app.swipeDown(velocity: .fast) }
        XCTAssertTrue(waitFor { self.status(app).hasSuffix(" dismissed=sheet:rejected:dismissed") })
        XCTAssertTrue(text.waitForExistence(timeout: 5), "A rejected dismiss must show the sheet again")
        shot("slice2-sheet-rejected-dismiss")
        // Done closes the sheet from C# (Destination = null). Dismissed still runs, as SwiftUI onDismiss does.
        SwiftUIShell.tap(el(app, "native.slice2.sheet.done"))
        XCTAssertTrue(text.waitForNonExistence(timeout: 5))
        XCTAssertTrue(waitFor { self.status(app).hasSuffix(" dismissed=sheet:programmatic") })
    }

    func test5ImageFromBytesOpensZoomableCover() {
        let app = launch()
        let image = scrollTo(app, "native.slice2.image")
        XCTAssertEqual(image.label, "Sample photo")
        XCTAssertGreaterThan(image.frame.height, 100)
        XCTAssertTrue(scrollTo(app, "native.slice2.image.empty").exists)
        _ = scrollTo(app, "native.slice2.image")
        shot("slice2-image-inline")
        scrollTo(app, "native.slice2.image.open").tap()
        let cover = el(app, "native.slice2.cover.image")
        XCTAssertTrue(cover.waitForExistence(timeout: 5))
        XCTAssertEqual(cover.value as? String, "zoom 1.0")
        cover.pinch(withScale: 2.5, velocity: 2)
        XCTAssertTrue(waitFor {
            let zoom = Double((cover.value as? String ?? "").replacingOccurrences(of: "zoom ", with: "")) ?? 0
            return zoom > 1.4
        }, "\(String(describing: cover.value))")
        shot("slice2-cover-zoomed")
        cover.doubleTap()
        XCTAssertTrue(waitFor { cover.value as? String == "zoom 1.0" }, "\(String(describing: cover.value))")
        SwiftUIShell.tap(el(app, "native.slice2.cover.close"))
        XCTAssertTrue(cover.waitForNonExistence(timeout: 5))
        XCTAssertTrue(waitFor { self.status(app).hasSuffix(" dismissed=cover:programmatic") })
    }
}
