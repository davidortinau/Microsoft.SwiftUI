import XCTest

// SentenceStudio .7 controls in the -SwiftUIScreen controls sample: confirmation dialog, alert, menu,
// IsEnabled on Slider and Picker, the SecureField reveal without "Save Password?", focus, and
// PhotosPicker pick and cancel.
final class ControlsTests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "controls"])
        XCTAssertTrue(el(app, "native.controls.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func label(_ app: XCUIApplication, _ id: String) -> String {
        let element = el(app, id)
        _ = element.waitForExistence(timeout: 5)
        return element.label
    }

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
        while (!element.exists || !element.isHittable) && swipes < 12 {
            if swipes < 6 { app.swipeUp(velocity: .slow) } else { app.swipeDown(velocity: .slow) }
            swipes += 1
        }
        XCTAssertTrue(element.exists, id)
        return element
    }

    private func status(_ app: XCUIApplication) -> String { label(app, "native.controls.status") }

    /// SwiftUI ignores a new presentation while the previous one is still closing.
    private func settle(_ gone: XCUIElement) {
        XCTAssertTrue(waitFor { !gone.exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1))
    }

    /// Taps `opener` until `shown` appears. A tap during a dismissal animation is ignored.
    private func open(_ opener: XCUIElement, until shown: XCUIElement, attempts: Int = 4) -> Bool {
        for _ in 0..<attempts {
            opener.tap()
            if shown.waitForExistence(timeout: 3) { return true }
        }
        return shown.exists
    }

    func test1ConfirmationDialogSelectAndCancel() {
        let app = launch()
        el(app, "native.controls.confirm.open").tap()
        let delete = el(app, "native.controls.confirm.delete")
        XCTAssertTrue(delete.waitForExistence(timeout: 5))
        shot("controls-confirm-shown")
        delete.tap()
        XCTAssertTrue(waitFor { self.status(app) == "last=confirm:delete" }, status(app))
        settle(delete)

        // iOS 26 shows the dialog as a popover with no Cancel button. A tap outside it runs the
        // cancel-role action.
        XCTAssertTrue(open(el(app, "native.controls.confirm.open"), until: delete))
        app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.85)).tap()
        XCTAssertTrue(waitFor { self.status(app) == "last=confirm:cancel" }, status(app))
        settle(delete)

        XCTAssertTrue(open(el(app, "native.controls.confirm.open"), until: delete))
        shot("controls-confirm-reopened")
        app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.85)).tap()
        settle(delete)
    }

    func test2AlertAndMenu() {
        let app = launch()
        el(app, "native.controls.alert.open").tap()
        let reset = el(app, "native.controls.alert.reset")
        XCTAssertTrue(reset.waitForExistence(timeout: 5))
        shot("controls-alert-shown")
        reset.tap()
        XCTAssertTrue(waitFor { self.status(app) == "last=alert:reset" }, status(app))
        settle(reset)

        // Menu items are UIKit menu elements; they keep their label but not the SwiftUI identifier.
        let share = app.descendants(matching: .any).matching(NSPredicate(format: "label == 'Share'")).firstMatch
        let menu = el(app, "native.controls.menu")
        var opened = false
        for _ in 0..<4 where !opened {
            // A synthesized quick tap does not always open a SwiftUI Menu; a short press does.
            menu.coordinate(withNormalizedOffset: CGVector(dx: 0.2, dy: 0.5)).press(forDuration: 0.15)
            opened = share.waitForExistence(timeout: 3)
        }
        XCTAssertTrue(opened)
        shot("controls-menu-open")
        share.tap()
        XCTAssertTrue(waitFor { self.status(app) == "last=menu:share" }, status(app))
    }

    func test3SliderAndPickerFollowIsEnabled() {
        let app = launch()
        let slider = el(app, "native.controls.slider")
        let picker = el(app, "native.controls.picker")
        XCTAssertTrue(slider.waitForExistence(timeout: 5))
        XCTAssertFalse(slider.isEnabled)
        XCTAssertFalse(picker.isEnabled)
        slider.adjust(toNormalizedSliderPosition: 0.9)
        XCTAssertTrue(label(app, "native.controls.enabled.state").contains("volume=0.50"))
        shot("controls-disabled")

        el(app, "native.controls.enabled.toggle").switches.firstMatch.tap()
        XCTAssertTrue(waitFor { slider.isEnabled && picker.isEnabled })
        slider.adjust(toNormalizedSliderPosition: 0.9)
        XCTAssertTrue(waitFor { !self.label(app, "native.controls.enabled.state").contains("volume=0.50") }, label(app, "native.controls.enabled.state"))
        shot("controls-enabled")
    }

    func test4SecureFieldRevealKeepsOneNodeAndNoSavePrompt() {
        let app = launch()
        let field = scrollTo(app, "native.controls.password")
        field.tap()
        field.typeText("secret1")
        let reveal = el(app, "native.controls.password.reveal")
        reveal.tap()
        XCTAssertTrue(waitFor { self.label(app, "native.controls.text.state").contains("revealed=True") })
        XCTAssertEqual(el(app, "native.controls.password").value as? String, "secret1")
        // R4-2: the shown password is one text field; no hidden password field stays in the tree.
        XCTAssertTrue(waitFor { app.secureTextFields.count == 0 }, "secure fields while revealed: \(app.secureTextFields.count)")
        // Removing the SecureField must not start "Save Password?".
        let springboard = XCUIApplication(bundleIdentifier: "com.apple.springboard")
        XCTAssertFalse(springboard.buttons["Not Now"].waitForExistence(timeout: 3) || app.buttons["Not Now"].exists, "save password prompt after reveal")
        shot("controls-password-revealed")
        reveal.tap()
        reveal.tap()
        reveal.tap()
        XCTAssertTrue(waitFor { self.label(app, "native.controls.text.state").contains("revealed=False") })
        // Hiding must not refocus the SecureField: a new secure editing session clears the text on the next key.
        XCTAssertTrue(waitFor { (field.value(forKey: "hasKeyboardFocus") as? Bool) != true }, "secure field refocused")
        // The next tap must reach the app, not a "Save Password?" prompt.
        el(app, "native.controls.focus.clear").tap()
        XCTAssertFalse(springboard.buttons["Not Now"].exists)
        XCTAssertFalse(app.buttons["Not Now"].exists)
        reveal.tap()
        XCTAssertTrue(waitFor { self.label(app, "native.controls.text.state").contains("revealed=True") }, label(app, "native.controls.text.state"))
        XCTAssertTrue(label(app, "native.controls.text.state").contains("chars=7"))
        shot("controls-password-no-prompt")
    }

    func test5FocusSetAndClear() {
        let app = launch()
        let name = scrollTo(app, "native.controls.name")
        el(app, "native.controls.focus.set").tap()
        XCTAssertTrue(waitFor { (name.value(forKey: "hasKeyboardFocus") as? Bool) == true }, "focus not set")
        name.typeText("Ada")
        XCTAssertEqual(name.value as? String, "Ada")
        shot("controls-focus-set")
        el(app, "native.controls.focus.clear").tap()
        XCTAssertTrue(waitFor { (name.value(forKey: "hasKeyboardFocus") as? Bool) == false }, "focus not cleared")
        // A user tap into the field reports focus back to C#.
        name.tap()
        XCTAssertTrue(waitFor { self.label(app, "native.controls.text.state").contains("focus=True") }, label(app, "native.controls.text.state"))
    }

    func test6PhotosPickerCancelThenPick() {
        let app = launch()
        let pick = scrollTo(app, "native.controls.photo.pick")
        pick.tap()
        let cancel = app.buttons["Cancel"]
        XCTAssertTrue(cancel.waitForExistence(timeout: 10))
        shot("controls-photos-picker")
        cancel.tap()
        XCTAssertTrue(waitFor { self.label(app, "native.controls.photo.state") == "cancelled" }, label(app, "native.controls.photo.state"))
        settle(cancel)

        XCTAssertTrue(open(pick, until: cancel))
        // The photo grid runs out of process and has no accessibility tree here. Wait for it to load,
        // then tap the first cell (below the "Private Access to Photos" card).
        RunLoop.current.run(until: Date().addingTimeInterval(6))
        shot("controls-photos-grid")
        app.coordinate(withNormalizedOffset: CGVector(dx: 0.16, dy: 0.42)).tap()
        XCTAssertTrue(waitFor(15) { self.label(app, "native.controls.photo.state").hasPrefix("picked bytes=") }, label(app, "native.controls.photo.state"))
        let state = label(app, "native.controls.photo.state")
        let bytes = Int(state.split(separator: " ")[1].dropFirst("bytes=".count)) ?? 0
        XCTAssertGreaterThan(bytes, 1000, state)
        _ = scrollTo(app, "native.controls.photo.image")
        shot("controls-photo-picked")
    }
}
