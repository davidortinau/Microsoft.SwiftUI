import XCTest

// The Matching board in the -SwiftUIScreen p16 sample (titled VStack page) and p16scroll (Scroll and VGrid).
final class Parity16Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func tiles(_ app: XCUIApplication) -> [CGRect] {
        (0..<4).flatMap { row in (0..<2).map { el(app, "native.p16.tile\(row)\($0)").frame } }
    }

    /// navigationTitle: the board is a titled page that does not scroll. The four tile rows share the
    /// height below the status row, so each tile is much taller than its 44-point minimum.
    func test1TitledSurfaceTilesFillHeight() {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p16"])
        let grid = el(app, "native.p16.grid")
        XCTAssertTrue(grid.waitForExistence(timeout: 15))
        XCTAssertTrue(app.navigationBars["Matching"].exists, "the page title is the navigation title")
        XCTAssertTrue(el(app, "native.p16.newGame").exists)
        XCTAssertEqual(app.scrollViews.count, 0, "the titled VStack page does not scroll")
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

    /// The RGB of the screenshot at a point (in points), 0-255.
    private func rgb(_ shot: XCUIScreenshot, _ point: CGPoint) -> (Int, Int, Int) {
        let image = shot.image
        guard let cg = image.cgImage else { return (-1, -1, -1) }
        let scale = CGFloat(cg.width) / image.size.width
        var pixel = [UInt8](repeating: 0, count: 4)
        let space = CGColorSpaceCreateDeviceRGB()
        let context = CGContext(data: &pixel, width: 1, height: 1, bitsPerComponent: 8, bytesPerRow: 4,
                                space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        context.draw(cg, in: CGRect(x: -point.x * scale, y: -(CGFloat(cg.height) - point.y * scale),
                                    width: CGFloat(cg.width), height: CGFloat(cg.height)))
        return (Int(pixel[0]), Int(pixel[1]), Int(pixel[2]))
    }

    /// Asserts the page fill #14213D (20, 33, 61) under the navigation bar and at the home indicator.
    private func assertPageFillUnderSafeArea(_ app: XCUIApplication, _ label: String) {
        let window = app.windows.firstMatch.frame
        let bar = app.navigationBars["Matching"].frame
        let screenshot = XCUIScreen.main.screenshot()
        let points = [CGPoint(x: 12, y: bar.minY + 4), CGPoint(x: 12, y: (bar.minY + bar.maxY) / 2),
                      CGPoint(x: 12, y: 4), CGPoint(x: 12, y: window.maxY - 6),
                      CGPoint(x: window.midX - 60, y: window.maxY - 20)]
        for point in points {
            let (r, g, b) = rgb(screenshot, point)
            print("\(label) point=\(point) rgb=(\(r),\(g),\(b)) bar=\(bar) window=\(window)")
            XCTAssertEqual(r, 20, accuracy: 10, "\(label) \(point)")
            XCTAssertEqual(g, 33, accuracy: 10, "\(label) \(point)")
            XCTAssertEqual(b, 61, accuracy: 10, "\(label) \(point)")
        }
    }

    /// .17: the background(Color) of a titled VStack page goes under the navigation bar, the status bar, and
    /// the home indicator, as a Scroll background does. The tile layout does not change.
    func test3TitledSurfaceFillUnderSafeArea() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p16"])
        XCTAssertTrue(el(app, "native.p16.grid").waitForExistence(timeout: 15))
        assertPageFillUnderSafeArea(app, "P16_FILL")
        shot("p16-fill-titled-surface")
    }

    /// The reference: a Scroll background already goes under the safe area.
    func test4ScrollBackgroundUnderSafeArea() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p16scroll"])
        XCTAssertTrue(el(app, "native.p16.grid").waitForExistence(timeout: 15))
        assertPageFillUnderSafeArea(app, "P16SCROLL_FILL")
        shot("p16-fill-scroll")
    }

    /// The current port shape: in a Scroll, FlexibleHeight has no bounded height to fill, and a
    /// VGrid row takes the tile's own height, so the tiles stay at the minimum.
    func test2ScrollAndVGridKeepTileHeight() {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p16scroll"])
        XCTAssertTrue(el(app, "native.p16.grid").waitForExistence(timeout: 15))
        let frames = tiles(app)
        print("P16_SCROLL tiles=\(frames)")
        for tile in frames { XCTAssertLessThan(tile.height, 60, "\(tile)") }
        shot("p16-board-scroll-vgrid")
    }
}
