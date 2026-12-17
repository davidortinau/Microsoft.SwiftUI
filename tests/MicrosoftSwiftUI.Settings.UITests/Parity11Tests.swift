import XCTest

// The .11 SentenceStudio parity items in the -SwiftUIScreen p11 sample: FileImporter and a Form whose
// drag closes the keyboard. The system document picker runs in the app process, so the test drives it.
final class Parity11Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p11"])
        XCTAssertTrue(el(app, "native.p11.status").waitForExistence(timeout: 15))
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

    private func fileCell(_ app: XCUIApplication, _ name: String) -> XCUIElement {
        app.cells.matching(NSPredicate(format: "label BEGINSWITH %@", name)).firstMatch
    }

    /// Opens the importer from a button label and goes to On My iPhone > Quiz Settings.
    private func openPicker(_ app: XCUIApplication, _ button: String, first file: String) {
        // The label text is the hit target: an automatic Form button with a custom label only takes taps on its content.
        el(app, button + ".title").tap()
        let cancel = app.navigationBars.buttons["Cancel"]
        XCTAssertTrue(cancel.waitForExistence(timeout: 10), "document picker opens")
        if fileCell(app, file).waitForExistence(timeout: 2) { return }
        let browse = app.tabBars["Tab Bar"].buttons["Browse"]
        if browse.exists { browse.tap() }
        let folder = app.cells.matching(NSPredicate(format: "label BEGINSWITH %@", "Quiz Settings")).firstMatch
        if !fileCell(app, file).waitForExistence(timeout: 2) {
            if !folder.exists, browse.exists { browse.tap() } // a second tap goes to the browse root
            XCTAssertTrue(folder.waitForExistence(timeout: 5), "Quiz Settings folder: \(app.debugDescription)")
            folder.tap()
        }
        XCTAssertTrue(fileCell(app, file).waitForExistence(timeout: 5), "file \(file): \(app.debugDescription)")
    }

    func test1PickOneCsvSendsBytes() {
        let app = launch()
        let status = el(app, "native.p11.status")
        shot("p11-before-import")
        openPicker(app, "native.p11.choose", first: "p11-words")
        shot("p11-picker-folder")
        fileCell(app, "p11-words").tap()
        XCTAssertTrue(waitFor(10) { status.label.contains("last=imported:p11-words.csv") && status.label.contains("imported=1") }, status.label)
        XCTAssertTrue(status.label.contains("dismissed=1"), status.label)
        // Each Hangul syllable is 3 bytes in UTF-8: 13 + 13 + 11 + 11 = 48 bytes.
        XCTAssertEqual(el(app, "native.p11.file").label, "p11-words.csv 48B text/csv")
        XCTAssertEqual(el(app, "native.p11.preview").label, "word,meaning")
        shot("p11-after-import")
    }

    func test2CancelSendsCancelledNotBytes() {
        let app = launch()
        let status = el(app, "native.p11.status")
        openPicker(app, "native.p11.choose", first: "p11-words")
        app.navigationBars.buttons["Cancel"].firstMatch.tap()
        XCTAssertTrue(waitFor(10) { status.label.contains("last=cancelled") }, status.label)
        XCTAssertTrue(status.label.contains("imported=0") && status.label.contains("dismissed=1"), status.label)
        XCTAssertEqual(el(app, "native.p11.file").label, "none")
        // The C# Dismissed handler sets IsPresented false, so the picker does not open again.
        XCTAssertFalse(app.navigationBars.buttons["Cancel"].waitForExistence(timeout: 2))
        shot("p11-after-cancel")
    }

    func test3OverLimitFailsTooLarge() {
        let app = launch()
        let status = el(app, "native.p11.status")
        openPicker(app, "native.p11.choose", first: "p11-large")
        fileCell(app, "p11-large").tap()
        XCTAssertTrue(waitFor(10) { status.label.contains("last=failed:tooLarge") }, status.label)
        XCTAssertTrue(status.label.contains("imported=0"), status.label)
        shot("p11-too-large")
    }

    func test4MultipleSendsOneEventPerFile() {
        let app = launch()
        let status = el(app, "native.p11.status")
        openPicker(app, "native.p11.chooseMany", first: "p11-words")
        fileCell(app, "p11-words").tap()
        fileCell(app, "p11-notes").tap()
        shot("p11-picker-multiple")
        let open = app.navigationBars.buttons["Open"]
        XCTAssertTrue(open.waitForExistence(timeout: 5), "Open: \(app.debugDescription)")
        open.tap()
        XCTAssertTrue(waitFor(10) { status.label.contains("imported=2") }, status.label)
        XCTAssertTrue(el(app, "native.p11.file").label.hasPrefix("p11-"), el(app, "native.p11.file").label)
        shot("p11-after-multiple")
    }

    private func dragFormDown(_ app: XCUIApplication) {
        let form = el(app, "native.p11.form")
        form.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.35))
            .press(forDuration: 0.05, thenDragTo: form.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.98)),
                   withVelocity: .slow, thenHoldForDuration: 0.2)
    }

    /// typeText sends hardware key events, and iOS then hides the software keyboard.
    /// Tap the software keys so the keyboard stays on screen, as for a user.
    private func showKeyboard(_ app: XCUIApplication, typing text: String) -> XCUIElement {
        el(app, "native.p11.name").tap()
        let keyboard = app.keyboards.firstMatch
        XCTAssertTrue(keyboard.waitForExistence(timeout: 5), "keyboard shows")
        for key in text.map(String.init) {
            let button = keyboard.keys[key].exists ? keyboard.keys[key] : keyboard.keys[key.uppercased()]
            if button.exists { button.tap() }
        }
        XCTAssertTrue(waitFor(3) { keyboard.exists && keyboard.frame.minY < app.frame.maxY - 200 }, "software keyboard on screen: \(keyboard.frame)")
        return keyboard
    }

    private func keyboardOnScreen(_ app: XCUIApplication) -> Bool {
        let keyboard = app.keyboards.firstMatch
        return keyboard.exists && keyboard.frame.minY < app.frame.maxY - 200
    }

    func test5ScrollDragClosesKeyboardOnlyWhenInteractive() {
        let app = launch()
        _ = showKeyboard(app, typing: "week")
        shot("p11-keyboard-open")
        dragFormDown(app)
        XCTAssertTrue(waitFor(5) { !keyboardOnScreen(app) }, "interactively: a drag closes the keyboard")
        shot("p11-interactive-closed")

        app.buttons["Never"].tap()
        XCTAssertTrue(waitFor { el(app, "native.p11.status").label.contains("keyboard:never") })
        _ = showKeyboard(app, typing: "w")
        dragFormDown(app)
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        XCTAssertTrue(keyboardOnScreen(app), "never: the keyboard stays")
        shot("p11-never-stays")
    }
}
