import XCTest

// The Matching board in the -NextScreen p16 sample (titled Surface) and p16scroll (Scroll and VGrid).
final class Parity16Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

    private func tiles(_ app: XCUIApplication) -> [CGRect] {
        (0..<4).flatMap { row in (0..<2).map { el(app, "native.p16.tile\(row)\($0)").frame } }
    }

    /// Surface.Title: the board is a titled page that does not scroll. The four tile rows share the
    /// height below the status row, so each tile is much taller than its 44-point minimum.
    func test1TitledSurfaceTilesFillHeight() {
        continueAfterFailure = false
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p16"])
        let grid = el(app, "native.p16.grid")
        XCTAssertTrue(grid.waitForExistence(timeout: 15))
        XCTAssertTrue(app.navigationBars["Matching"].exists, "the Surface title is the navigation title")
        XCTAssertTrue(el(app, "native.p16.newGame").exists)
        XCTAssertEqual(app.scrollViews.count, 0, "the titled Surface does not scroll")
        let window = app.windows.firstMatch.frame
        let frames = tiles(app)
        print("P16_BOARD window=\(window) grid=\(grid.frame) tiles=\(frames)")
        for tile in frames {
            XCTAssertEqual(tile.height, frames[0].height, accuracy: 1)
            XCTAssertGreaterThan(tile.height, 100, "\(tile)")
        }
        XCTAssertGreaterThan(grid.frame.height, window.height * 0.5, "\(grid.frame)")
        XCTAssertEqual(frames.last!.maxY, grid.frame.maxY, accuracy: 1)
        shot("p16-board-titled-surface")
        el(app, "native.p16.tile31").tap()
        XCTAssertEqual(el(app, "native.p16.status").label, "taps=1")
    }

    /// The current port shape: in a Scroll, FlexibleHeight has no bounded height to fill, and a
    /// VGrid row takes the tile's own height, so the tiles stay at the minimum.
    func test2ScrollAndVGridKeepTileHeight() {
        continueAfterFailure = false
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p16scroll"])
        XCTAssertTrue(el(app, "native.p16.grid").waitForExistence(timeout: 15))
        let frames = tiles(app)
        print("P16_SCROLL tiles=\(frames)")
        for tile in frames { XCTAssertLessThan(tile.height, 60, "\(tile)") }
        shot("p16-board-scroll-vgrid")
    }
}
