import XCTest

// The .15 SentenceStudio items in the -SwiftUIScreen p15 sample.
final class Parity15Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p15"])
        XCTAssertTrue(el(app, "native.p15.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    /// A fixed-width bootstrap button with a symbol and a title is as wide as its icon, title, and
    /// padding, on one line, in a trailing row and alone in a Form row.
    func test1FixedWidthBootstrapButtonKeepsItsTitle() {
        let app = launch()
        for fixed in [true, false] {
            if !fixed {
                el(app, "native.p15.fixed").switches.firstMatch.tap()
                XCTAssertTrue(el(app, "native.p15.status").label.hasPrefix("fixed=0"))
            }
            // In a Form, a leaf element reports the row cell's frame; the VStack around the
            // standalone button reports the content frame.
            let retry = el(app, "native.p15.retry").frame
            let alone = el(app, "native.p15.aloneRow").frame
            print("P15_FRAME fixed=\(fixed) retry=\(retry) aloneRow=\(alone)")
            XCTAssertGreaterThan(retry.width, 60, "fixed=\(fixed): \(retry)")
            XCTAssertLessThan(retry.height, 40, "fixed=\(fixed): \(retry)")
            XCTAssertLessThan(alone.height, 40, "fixed=\(fixed): \(alone)")
            shot("p15-retry-fixed-\(fixed ? 1 : 0)")
        }
        el(app, "native.p15.retry").tap()
        XCTAssertTrue(el(app, "native.p15.status").label.hasSuffix("last=native.p15.retry"))
    }

    /// The LineLimit modifier on the caption text and on the button keep a long text on one line; a caption without
    /// a limit wraps.
    func test2LineLimits() {
        let app = launch()
        // The VStack around each control reports the content frame (see test1).
        let one = el(app, "native.p15.caption1Row").frame
        let all = el(app, "native.p15.captionAllRow").frame
        let row = el(app, "native.p15.button1Row").frame
        let button = el(app, "native.p15.button1")
        print("P15_LIMITS one=\(one) all=\(all) buttonRow=\(row)")
        XCTAssertLessThan(one.height, 20, "\(one)")
        XCTAssertGreaterThan(all.height, one.height * 1.8, "\(all)")
        XCTAssertLessThan(row.height, 40, "\(row)")
        shot("p15-line-limits")
        button.tap()
        XCTAssertTrue(el(app, "native.p15.status").label.hasSuffix("last=button1"))
    }

    /// frame(maxHeight: .infinity): the three board rows share the grid height, and the grid fills the
    /// page below the toggle. frame(maxWidth: 320): the grid is 320 points wide and centered; without the
    /// cap it is as wide as the page content.
    func test3BoardFlexibleHeightAndMaxWidth() {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p15board"])
        let grid = el(app, "native.p15.grid")
        XCTAssertTrue(grid.waitForExistence(timeout: 15))
        let window = app.windows.firstMatch.frame
        let rows = (0..<3).map { el(app, "native.p15.row\($0)").frame }
        print("P15_BOARD window=\(window) grid=\(grid.frame) rows=\(rows)")
        XCTAssertEqual(grid.frame.width, 320, accuracy: 1)
        XCTAssertEqual(grid.frame.midX, window.midX, accuracy: 1)
        XCTAssertGreaterThan(grid.frame.height, window.height * 0.5, "\(grid.frame)")
        for row in rows {
            XCTAssertEqual(row.height, rows[0].height, accuracy: 1)
            XCTAssertEqual(row.width, 320, accuracy: 1)
        }
        XCTAssertEqual(rows.map(\.height).reduce(0, +) + 16, grid.frame.height, accuracy: 2)
        let short = el(app, "native.p15.capShort").frame
        let long = el(app, "native.p15.capLong").frame
        print("P15_BOARD capShort=\(short) capLong=\(long)")
        // Measured in plain SwiftUI (PlainProbe test11FrameMaxWidthCap): frame(maxWidth: 200) gives both
        // boxes the cap width (capShort 200x22.3, capLong 200x54.3), because the parent proposes more than 200.
        XCTAssertEqual(short.width, 200, accuracy: 1, "plain SwiftUI frame(maxWidth:) takes the cap: \(short)")
        XCTAssertEqual(long.width, 200, accuracy: 1)
        XCTAssertGreaterThan(long.height, short.height * 1.5, "the long text wraps at the cap")
        shot("p15-board-capped")

        el(app, "native.p15.capped").switches.firstMatch.tap()
        let wide = el(app, "native.p15.grid").frame
        print("P15_BOARD uncapped grid=\(wide)")
        XCTAssertEqual(wide.width, window.width - 32, accuracy: 1)
        shot("p15-board-full")
    }
}
