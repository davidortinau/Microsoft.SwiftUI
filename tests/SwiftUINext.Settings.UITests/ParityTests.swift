import XCTest

// SentenceStudio .9 parity items in the -NextScreen parity sample: inline and themed titles, a
// ToolbarItem id, an icon-only button label, strikethrough and opacity, a crowded-row label, a
// waveform, a flow layout, a centered row, a bottom inset, and a disabled alert action.
final class ParityTests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "parity"])
        XCTAssertTrue(el(app, "native.parity.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

    private func status(_ app: XCUIApplication) -> String { el(app, "native.parity.status").label }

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
        while (!element.exists || !element.isHittable) && swipes < 10 {
            app.swipeUp(velocity: .slow)
            swipes += 1
        }
        XCTAssertTrue(element.exists, id)
        return element
    }

    private func lastLog(_ app: XCUIApplication) -> String {
        // The status caption scrolls away, so read it at the top of the form.
        var swipes = 0
        while !el(app, "native.parity.status").isHittable && swipes < 10 {
            app.swipeDown(velocity: .fast)
            swipes += 1
        }
        return status(app)
    }

    func test1TitlesToolbarAndIconLabel() {
        let app = launch()
        let bar = app.navigationBars.firstMatch
        XCTAssertTrue(bar.waitForExistence(timeout: 5))
        XCTAssertTrue(bar.staticTexts["Parity"].exists || app.staticTexts["Parity"].exists, "themed inline title")
        XCTAssertTrue(el(app, "native.parity.toolbar.add").exists, "a single-child ToolbarItem exposes the child id")
        let add = app.buttons["Add item"].firstMatch
        if !add.exists { print("PARITY_TREE \(app.navigationBars.firstMatch.debugDescription)") }
        XCTAssertTrue(add.exists, "icon-only button label")
        add.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("last=toolbar-add") }, status(app))
        shot("parity-inline-themed")

        app.buttons["Large"].firstMatch.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("mode=large") }, status(app))
        XCTAssertTrue(app.staticTexts["Parity"].waitForExistence(timeout: 3), "themed large title")
        shot("parity-large-themed")

        el(app, "native.parity.themed").switches.firstMatch.exists
            ? el(app, "native.parity.themed").switches.firstMatch.tap() : el(app, "native.parity.themed").tap()
        XCTAssertTrue(waitFor { self.status(app).contains("themed=False") }, status(app))
        XCTAssertTrue(app.staticTexts["Parity"].waitForExistence(timeout: 3), "system large title")
        shot("parity-large-system")
        XCTAssertTrue(app.buttons["Play"].firstMatch.exists, "icon-only inset button label")
    }

    func test2TextCrowdedRowAndBottomInset() {
        let app = launch()
        let done = scrollTo(app, "native.parity.done")
        (done.switches.firstMatch.exists ? done.switches.firstMatch : done).tap()
        let label = scrollTo(app, "native.parity.crowded.title")
        XCTAssertEqual(label.label, "Streak 12")
        let text = el(app, "native.parity.crowded.text")
        XCTAssertLessThan(label.frame.height, 30, "the label stays on one line")
        XCTAssertLessThanOrEqual(label.frame.maxX, text.frame.minX + 1, "the label and the text do not overlap")
        let play = el(app, "native.parity.inset.play")
        XCTAssertTrue(play.isHittable, "bottom inset stays visible")
        XCTAssertGreaterThan(play.frame.minY, app.frame.height * 0.8, "bottom inset is at the bottom")
        // R8-6: the BottomInset identifier names the content and the pinned bar together; the key names the bar.
        let screen = el(app, "native.parity.screen")
        let bar = el(app, "native.parity.inset")
        XCTAssertTrue(screen.exists && bar.exists, "screen \(screen.exists) bar \(bar.exists)")
        XCTAssertTrue(screen.frame.contains(bar.frame), "screen \(screen.frame) bar \(bar.frame)")
        XCTAssertTrue(screen.frame.contains(label.frame), "screen \(screen.frame) content \(label.frame)")
        XCTAssertTrue(el(app, "native.parity.form").exists, "content keeps its identifier")
        // R8-8: the large image scale makes the same symbol bigger.
        let large = el(app, "native.parity.inset.playLarge")
        XCTAssertGreaterThan(large.frame.height, play.frame.height + 1, "large \(large.frame) default \(play.frame)")
        print("R88 default=\(play.frame.size) large=\(large.frame.size)")
        shot("parity-strike-crowded")
        XCTAssertTrue(lastLog(app).contains("last=done:True"))
    }

    func test3Waveform() {
        let app = launch()
        let wave = scrollTo(app, "native.parity.wave")
        XCTAssertEqual(wave.value as? String, "25 percent")
        wave.coordinate(withNormalizedOffset: CGVector(dx: 0.75, dy: 0.5)).tap()
        XCTAssertTrue(waitFor { (wave.value as? String).map { $0.hasPrefix("7") } ?? false }, "\(wave.value ?? "")")
        wave.coordinate(withNormalizedOffset: CGVector(dx: 0.85, dy: 0.5)).tap()
        XCTAssertTrue(waitFor { (wave.value as? String).map { $0.hasPrefix("8") } ?? false }, "\(wave.value ?? "")")
        shot("parity-waveform")
        XCTAssertTrue(lastLog(app).contains("seek:0.8"), status(app))
        // The adjustable action (VoiceOver swipe up/down) seeks by the 0.1 step.
        wave.increment()
        XCTAssertTrue(waitFor { (wave.value as? String).map { $0.hasPrefix("9") } ?? false }, "\(wave.value ?? "")")
        XCTAssertTrue(lastLog(app).contains("seek:0.9"), status(app))
        wave.decrement()
        XCTAssertTrue(waitFor { (wave.value as? String).map { $0.hasPrefix("8") } ?? false }, "\(wave.value ?? "")")
        XCTAssertTrue(lastLog(app).contains("seek:0.8"), status(app))
    }

    func test4FlowAndCenteredRow() {
        let app = launch()
        let last = scrollTo(app, "native.parity.flow.word.7")
        let first = el(app, "native.parity.flow.word.0")
        XCTAssertGreaterThan(last.frame.minY, first.frame.maxY - 1, "the flow wraps to a new line")
        for i in 0..<8 {
            let word = el(app, "native.parity.flow.word.\(i)")
            XCTAssertLessThanOrEqual(word.frame.maxX, app.frame.width, "word \(i) fits")
        }
        let delete = scrollTo(app, "native.parity.delete")
        XCTAssertEqual(delete.frame.midX, app.frame.midX, accuracy: 4, "the row is centered")
        shot("parity-flow-centered")
    }

    func test5DisabledAlertAction() {
        let app = launch()
        scrollTo(app, "native.parity.delete").tap()
        let alert = app.alerts.firstMatch
        XCTAssertTrue(alert.waitForExistence(timeout: 5))
        XCTAssertFalse(alert.buttons["Delete"].firstMatch.isEnabled, "Delete is disabled before the condition")
        shot("parity-alert-disabled")
        alert.buttons["Cancel"].firstMatch.tap()
        XCTAssertTrue(waitFor { !alert.exists })

        let container = scrollTo(app, "native.parity.confirm")
        let field = container.textFields.firstMatch.exists ? container.textFields.firstMatch : container
        field.tap()
        field.typeText("DELETE\n")
        XCTAssertTrue(waitFor { self.lastLog(app).contains("last=confirm:DELETE") }, status(app))
        scrollTo(app, "native.parity.delete").tap()
        XCTAssertTrue(alert.waitForExistence(timeout: 5))
        XCTAssertTrue(alert.buttons["Delete"].firstMatch.isEnabled, "Delete is enabled after the condition")
        shot("parity-alert-enabled")
        alert.buttons["Delete"].firstMatch.tap()
        XCTAssertTrue(waitFor { self.lastLog(app).contains("last=alert:delete") }, status(app))
    }
}
