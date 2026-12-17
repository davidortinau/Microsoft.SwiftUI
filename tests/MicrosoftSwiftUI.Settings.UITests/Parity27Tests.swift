import XCTest
import UIKit

// R8-18: a page's main button in its own Form row (-SwiftUIScreen p27rowtap), as the SentenceStudio
// sign-in submit row. An element tap on the button (accessibility frame = the cell) triggers it.
final class Parity27Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func taps(_ app: XCUIApplication, _ count: Int) -> Bool {
        let label = el(app, "native.p27.taps")
        let deadline = Date().addingTimeInterval(3)
        while Date() < deadline {
            if label.label == "Taps: \(count)" { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        print("P27_TAPS expected=\(count) actual=\(label.label)")
        return false
    }

    /// The Form cell that hosts the submit row. The taps use this cell's frame, not the button's,
    /// so the test checks the hit area of the row itself.
    private func row(_ app: XCUIApplication) -> XCUIElement {
        let button = el(app, "native.p27.submit")
        XCTAssertTrue(button.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.submit").firstMatch
        XCTAssertTrue(cell.exists, "the submit button is in a Form cell")
        print("P27_ROW cell=\(cell.frame) button=\(button.frame) surface=\(el(app, "native.p27.submit.row").frame)")
        return cell
    }

    private func tapRow(_ app: XCUIApplication, _ cell: XCUIElement, x: CGFloat) {
        let origin = app.coordinate(withNormalizedOffset: .zero)
        origin.withOffset(CGVector(dx: cell.frame.minX + cell.frame.width * x, dy: cell.frame.midY)).tap()
    }

    /// R8-18: XCUIElement.tap() on the button (the app's testRSubmitHitArea tap, and the point that
    /// VoiceOver activates). The button's accessibility frame is the whole Form cell, so the tap goes
    /// to the row. On .32 the row Surface (removed in .36) had a full-width box contentShape that took the tap and the
    /// test failed (0 taps). The 0.1.x bridge triggers the button.
    func test1ElementTapTriggersTheButton() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        let cell = row(app)
        // R8-18 (.35): the button's accessibility frame is the row cell, as in .33 and the released
        // app (native.auth.submit 16,419 370x64). On .34 it was only the button (32,434 338x44).
        let frame = el(app, "native.p27.submit").frame
        XCTAssertEqual(frame.minX, cell.frame.minX, accuracy: 1)
        XCTAssertEqual(frame.width, cell.frame.width, accuracy: 1)
        XCTAssertEqual(frame.height, cell.frame.height, accuracy: 1)
        shot("p27-0-row")
        el(app, "native.p27.submit").tap()
        XCTAssertTrue(taps(app, 1), "an element tap on the button triggers it")
        shot("p27-1-row-tapped")
    }

    /// Control: a tap on the visible pill triggers the button on every runtime.
    func test2TapOnThePillTriggersTheButton() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        _ = row(app)
        // The pill starts at the leading edge of the row VStack (measured: x 32, width 76).
        let surface = el(app, "native.p27.submit.row").frame
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: surface.minX + 24, dy: surface.midY)).tap()
        XCTAssertTrue(taps(app, 1), "a tap on the pill triggers the button")
    }

    /// R8-18 (.35): a finger tap on the empty part of a Form row does not press the row's button.
    /// The app probe testRSubmitEmptyRow measured this on the released 0.1.x app (refiso stays on
    /// Sign In after a tap at x=378, outside the buttons). Negative control: .34 (eae6e64) had a
    /// row-level tap layer and these taps pressed the button (taps 1, 2 and 3).
    func test3EmptyRowAreaDoesNotPressTheButton() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        let cell = row(app)
        let button = el(app, "native.p27.submit")
        XCTAssertEqual(cell.buttons.count, 1)
        let origin = app.coordinate(withNormalizedOffset: .zero)
        // The app's x=378 tap: right of the button, on the button's mid line, inside the cell.
        origin.withOffset(CGVector(dx: cell.frame.maxX - 8, dy: cell.frame.midY)).tap()
        tapRow(app, cell, x: 0.85)
        origin.withOffset(CGVector(dx: cell.frame.maxX - 4, dy: cell.frame.minY + 4)).tap()
        XCTAssertTrue(taps(app, 0), "taps on the empty row area do not press the button")
        shot("p27-3-empty-area-inert")
        button.tap()
        XCTAssertTrue(taps(app, 1), "positive control: the button works after the empty-area taps")
    }

    /// A row with two buttons: a tap on the empty area beside the buttons presses neither, as in a
    /// plain SwiftUI Form. Each button still works on its own.
    func test4RowWithTwoButtonsKeepsEmptyAreaInert() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        let pair = el(app, "native.p27.pair.row")
        XCTAssertTrue(pair.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.pair.a").firstMatch
        XCTAssertTrue(cell.exists)
        tapRow(app, cell, x: 0.92)
        XCTAssertTrue(taps(app, 0), "a tap beside two buttons presses neither")
        el(app, "native.p27.pair.b").tap()
        XCTAssertTrue(taps(app, 10), "the second button works on its own")
    }

    /// A narrow single-button row (not flexible width): a tap on the far empty side of the cell does
    /// not press the button (R8-18 .35; .34 pressed it). Its second child is hidden in compact width, so on a phone the row has one
    /// button. Leak control first: taps in the cells around the button rows press nothing.
    func test5NarrowRowAndNoLeakIntoOtherCells() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        let narrow = el(app, "native.p27.narrow")
        XCTAssertTrue(narrow.waitForExistence(timeout: 15))
        XCTAssertFalse(el(app, "native.p27.narrow.note").exists, "the wide-only note is hidden on a phone")
        let label = app.cells.containing(.staticText, identifier: "native.p27.taps").firstMatch
        tapRow(app, label, x: 0.5)
        let pair = app.cells.containing(.button, identifier: "native.p27.pair.a").firstMatch
        tapRow(app, pair, x: 0.92)
        XCTAssertTrue(taps(app, 0), "taps in other cells do not reach a single-button row")
        let cell = app.cells.containing(.button, identifier: "native.p27.narrow").firstMatch
        XCTAssertTrue(cell.exists)
        print("P27_NARROW cell=\(cell.frame) button=\(narrow.frame)")
        tapRow(app, cell, x: 0.9)
        XCTAssertTrue(taps(app, 0), "a tap on the far empty side of a narrow row does not press its button")
        narrow.tap()
        XCTAssertTrue(taps(app, 100), "positive control: a tap on the narrow button presses it")
        shot("p27-5-narrow-row")
    }

    /// A row with a text label beside its only button: a tap on the empty area or on the label does
    /// not press the button (R8-18 .35; .34 pressed it). A tap on the button presses it.
    func test6LabelAndOneButtonRow() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27rowtap"])
        let button = el(app, "native.p27.labeled")
        XCTAssertTrue(button.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.labeled").firstMatch
        if !cell.isHittable { app.swipeUp() }
        let label = el(app, "native.p27.labeled.label")
        print("P27_LABELED cell=\(cell.frame) label=\(label.frame) button=\(button.frame)")
        tapRow(app, cell, x: 0.9)
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: label.frame.midX, dy: label.frame.midY)).tap()
        XCTAssertTrue(taps(app, 0), "a tap on the empty area or the label does not press the button")
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: button.frame.midX, dy: button.frame.midY)).tap()
        XCTAssertTrue(taps(app, 1000), "positive control: a tap on the button presses it")
        shot("p27-6-labeled-row")
    }

    /// Scope control: the same label-and-button row in a plain List. A List row does not press its
    /// button: a tap on the label or the empty area does nothing, and a tap on the button presses it.
    func test7ListRowKeepsLabelAndEmptyAreaInert() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p27list"])
        let button = el(app, "native.p27.labeled")
        XCTAssertTrue(button.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.labeled").firstMatch
        let label = el(app, "native.p27.labeled.label")
        print("P27_LIST cell=\(cell.frame) label=\(label.frame) button=\(button.frame)")
        tapRow(app, cell, x: 0.9)
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: label.frame.midX, dy: label.frame.midY)).tap()
        XCTAssertTrue(taps(app, 0), "a List row does not press its button")
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: button.frame.midX, dy: button.frame.midY)).tap()
        XCTAssertTrue(taps(app, 1000), "positive control: a tap on the button presses it")
        shot("p27-7-list-row")
    }
}
