import XCTest
import UIKit

// R8-18: a page's main button in its own Form row (-NextScreen p27rowtap), as the SentenceStudio
// sign-in submit row. An element tap on the button (accessibility frame = the cell) triggers it.
final class Parity27Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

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
    /// to the row. On .32 the row Surface had a full-width box contentShape that took the tap and the
    /// test failed (0 taps). The 0.1.x bridge triggers the button.
    func test1ElementTapTriggersTheButton() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        _ = row(app)
        shot("p27-0-row")
        el(app, "native.p27.submit").tap()
        XCTAssertTrue(taps(app, 1), "an element tap on the button triggers it")
        shot("p27-1-row-tapped")
    }

    /// Control: a tap on the visible pill triggers the button on every runtime.
    func test2TapOnThePillTriggersTheButton() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        _ = row(app)
        // The pill starts at the leading edge of the row Surface (x 32-106 in the app).
        let surface = el(app, "native.p27.submit.row").frame
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: surface.minX + 24, dy: surface.midY)).tap()
        XCTAssertTrue(taps(app, 1), "a tap on the pill triggers the button")
    }

    /// R8-18 (user decision): a finger tap anywhere in a Form row that holds only one button presses
    /// that button, as in the 0.1.x bridge. The taps are on the empty part of the cell: the centre
    /// (the button's own frame on a wide row is only the pill, so x 0.5 can miss it), the trailing
    /// side, and the cell margin outside the row Surface. On .33 (742e70d) these taps gave 0 taps.
    func test3TapOnEmptyRowAreaTriggersTheButton() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        let cell = row(app)
        let surface = el(app, "native.p27.submit.row").frame
        XCTAssertEqual(cell.buttons.count, 1, "the row tap layer adds no accessibility element")
        tapRow(app, cell, x: 0.85)
        XCTAssertTrue(taps(app, 1), "a tap on the trailing empty area presses the button")
        tapRow(app, cell, x: 0.5)
        XCTAssertTrue(taps(app, 2), "a tap at the row centre presses the button")
        let origin = app.coordinate(withNormalizedOffset: .zero)
        origin.withOffset(CGVector(dx: cell.frame.maxX - 4, dy: cell.frame.minY + 4)).tap()
        XCTAssertTrue(taps(app, 3), "a tap in the cell margin, outside the row Surface \(surface), presses the button")
        shot("p27-3-empty-area-tapped")
    }

    /// Scope control: a row with two buttons has no single row action, so a tap on the empty area
    /// beside the buttons presses neither. Each button still works on its own.
    func test4RowWithTwoButtonsKeepsEmptyAreaInert() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        let pair = el(app, "native.p27.pair.row")
        XCTAssertTrue(pair.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.pair.a").firstMatch
        XCTAssertTrue(cell.exists)
        tapRow(app, cell, x: 0.92)
        XCTAssertTrue(taps(app, 0), "a tap beside two buttons presses neither")
        el(app, "native.p27.pair.b").tap()
        XCTAssertTrue(taps(app, 10), "the second button works on its own")
    }

    /// A narrow single-button row (not flexible width): a tap on the far empty side of the cell
    /// presses the button. Its second child is hidden in compact width, so on a phone the row has one
    /// button. Leak control first: taps in the cells around the button rows press nothing.
    func test5NarrowRowAndNoLeakIntoOtherCells() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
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
        XCTAssertTrue(taps(app, 100), "a tap on the far empty side of a narrow row presses its button")
        shot("p27-5-narrow-row-tapped")
    }

    /// A row with a text label beside its only button: a tap on the empty area and a tap on the label
    /// press the button, as a default iOS Form row with one button does.
    func test6LabelAndOneButtonRow() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        let button = el(app, "native.p27.labeled")
        XCTAssertTrue(button.waitForExistence(timeout: 15))
        let cell = app.cells.containing(.button, identifier: "native.p27.labeled").firstMatch
        if !cell.isHittable { app.swipeUp() }
        let label = el(app, "native.p27.labeled.label")
        print("P27_LABELED cell=\(cell.frame) label=\(label.frame) button=\(button.frame)")
        tapRow(app, cell, x: 0.9)
        XCTAssertTrue(taps(app, 1000), "a tap on the empty area of a label-and-button row presses the button")
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: label.frame.midX, dy: label.frame.midY)).tap()
        XCTAssertTrue(taps(app, 2000), "a tap on the label presses the button")
        shot("p27-6-labeled-row-tapped")
    }

    /// Scope control: the same label-and-button row in a plain List. A List row does not press its
    /// button: a tap on the label or the empty area does nothing, and a tap on the button presses it.
    func test7ListRowKeepsLabelAndEmptyAreaInert() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27list"])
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
