import XCTest

// The .12 SentenceStudio item in the -SwiftUIScreen p12 sample: Sheet.Dismissed has the SwiftUI onDismiss
// semantics. It runs after the sheet is gone, for a user dismiss and for a C# close, so the source order
// "close the sheet, then open the file chooser in the dismiss handler" works.
final class Parity12Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p12"])
        XCTAssertTrue(el(app, "native.p12.status").waitForExistence(timeout: 15))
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

    private func openSheet(_ app: XCUIApplication) -> XCUIElement {
        SwiftUIShell.tap(el(app, "native.p12.open"))
        let text = el(app, "native.p12.sheet.text")
        XCTAssertTrue(text.waitForExistence(timeout: 5))
        return text
    }

    func test1CloseSheetThenOpenImporterInDismissed() {
        let app = launch()
        let status = el(app, "native.p12.status")
        let text = openSheet(app)
        shot("p12-sheet-open")
        SwiftUIShell.tap(el(app, "native.p12.sheet.choose"))
        XCTAssertTrue(text.waitForNonExistence(timeout: 5))
        // Dismissed ran for the C# close, and its handler opened the file chooser.
        XCTAssertTrue(waitFor { status.label.contains("sheetDismissed=1") }, status.label)
        XCTAssertTrue(app.navigationBars.buttons["Cancel"].waitForExistence(timeout: 20), "document picker opens after the sheet")
        shot("p12-picker-after-sheet")
        let browse = app.tabBars["Tab Bar"].buttons["Browse"]
        if !fileCell(app, "p11-words").waitForExistence(timeout: 2) {
            if browse.exists { browse.tap() }
            let folder = app.cells.matching(NSPredicate(format: "label BEGINSWITH %@", "Quiz Settings")).firstMatch
            if !fileCell(app, "p11-words").waitForExistence(timeout: 2) {
                if !folder.exists, browse.exists { browse.tap() }
                XCTAssertTrue(folder.waitForExistence(timeout: 5))
                folder.tap()
            }
        }
        XCTAssertTrue(fileCell(app, "p11-words").waitForExistence(timeout: 5))
        fileCell(app, "p11-words").tap()
        XCTAssertTrue(waitFor(10) { status.label.contains("last=imported:p11-words.csv") }, status.label)
        XCTAssertEqual(el(app, "native.p12.file").label, "p11-words.csv 48B")
        shot("p12-after-import")
    }

    func test2DismissedReasonForCSharpCloseAndUserSwipe() {
        let app = launch()
        let status = el(app, "native.p12.status")
        var text = openSheet(app)
        SwiftUIShell.tap(el(app, "native.p12.sheet.close"))
        XCTAssertTrue(text.waitForNonExistence(timeout: 5))
        XCTAssertTrue(waitFor { status.label == "last=sheet:programmatic sheetDismissed=1" }, status.label)
        shot("p12-after-csharp-close")
        text = openSheet(app)
        app.swipeDown(velocity: .fast)
        if text.exists { app.swipeDown(velocity: .fast) }
        XCTAssertTrue(text.waitForNonExistence(timeout: 5))
        XCTAssertTrue(waitFor { status.label == "last=sheet:dismissed sheetDismissed=2" }, status.label)
        shot("p12-after-user-swipe")
    }

    /// Measures how long the system document picker takes to appear (first and second open).
    func test3PickerOpenTime() {
        let app = launch()
        let cancel = app.navigationBars.buttons["Cancel"]
        for run in 1...2 {
            let start = Date()
            SwiftUIShell.tap(el(app, "native.p12.direct"))
            XCTAssertTrue(cancel.waitForExistence(timeout: 30))
            print("P12_PICKER_MS run=\(run) ms=\(Int(Date().timeIntervalSince(start) * 1000))")
            cancel.tap()
            XCTAssertTrue(cancel.waitForNonExistence(timeout: 10))
            XCTAssertTrue(waitFor { self.el(app, "native.p12.status").label.contains("importer:cancelled") })
        }
    }
}
