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

    /// A finger tap on the empty part of the row does not trigger a borderedProminent button. This is
    /// the same in the 0.1.x bridge (preview.76 and .78) and in plain SwiftUI on iOS 26 (a Form row
    /// forwards taps only to a default-style button), so Next keeps this default iOS behavior.
    func test3EmptyRowAreaMatchesTheReference() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p27rowtap"])
        let cell = row(app)
        tapRow(app, cell, x: 0.85)
        XCTAssertTrue(taps(app, 0), "a tap on the empty row area does not trigger the button")
        el(app, "native.p27.submit").tap()
        XCTAssertTrue(taps(app, 1), "the button still works after the empty-area tap")
    }
}
