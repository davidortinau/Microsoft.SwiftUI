import XCTest

// The .17 SentenceStudio reports in the -SwiftUIScreen p17* samples.
final class Parity17Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func rgb(_ shot: XCUIScreenshot, _ point: CGPoint) -> (Int, Int, Int) {
        let image = shot.image
        guard let cg = image.cgImage else { return (-1, -1, -1) }
        let scale = CGFloat(cg.width) / image.size.width
        var pixel = [UInt8](repeating: 0, count: 4)
        let context = CGContext(data: &pixel, width: 1, height: 1, bitsPerComponent: 8, bytesPerRow: 4,
                                space: CGColorSpaceCreateDeviceRGB(),
                                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        context.draw(cg, in: CGRect(x: -point.x * scale, y: -(CGFloat(cg.height) - point.y * scale),
                                    width: CGFloat(cg.width), height: CGFloat(cg.height)))
        return (Int(pixel[0]), Int(pixel[1]), Int(pixel[2]))
    }

    private func isFill(_ c: (Int, Int, Int)) -> Bool {
        abs(c.0 - 20) <= 10 && abs(c.1 - 33) <= 10 && abs(c.2 - 61) <= 10
    }

    private func edgePoints(_ app: XCUIApplication) -> [CGPoint] {
        let w = app.windows.firstMatch.frame
        return [CGPoint(x: 12, y: 4), CGPoint(x: w.midX, y: 30), CGPoint(x: 12, y: w.maxY - 6)]
    }

    /// An untitled VStack with a square `background(Color)` goes under the safe area, as plain SwiftUI
    /// `background(_:ignoresSafeAreaEdges:)` does (the iPad Library column placeholder).
    func test1SquareSurfaceFillUnderSafeArea() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17fill"])
        XCTAssertTrue(el(app, "native.p17.page.text").waitForExistence(timeout: 15))
        let screenshot = XCUIScreen.main.screenshot()
        for p in edgePoints(app) {
            let c = rgb(screenshot, p)
            print("P17_FILL point=\(p) rgb=\(c)")
            XCTAssertTrue(isFill(c), "\(p) \(c)")
        }
        shot("p17-fill-square")
    }

    /// A VStack with `background(RoundedRectangle.fill)` is a card: its fill keeps the shape in the safe area (no change).
    func test2RoundedSurfaceFillStaysInSafeArea() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17round"])
        XCTAssertTrue(el(app, "native.p17.page.text").waitForExistence(timeout: 15))
        let screenshot = XCUIScreen.main.screenshot()
        for p in edgePoints(app) {
            let c = rgb(screenshot, p)
            print("P17_ROUND point=\(p) rgb=\(c)")
            XCTAssertFalse(isFill(c), "\(p) \(c)")
        }
        shot("p17-fill-rounded")
    }

    /// The split placeholders: on iPad the content and detail columns are filled to the top and
    /// the bottom. On iPhone (compact) only the screenshot is kept.
    func test3SplitPlaceholders() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17split"])
        XCTAssertTrue(el(app, "native.p17.split").waitForExistence(timeout: 15) || el(app, "native.p17.row").waitForExistence(timeout: 5))
        sleep(1)
        let content = el(app, "native.p17.content.text")
        let detail = el(app, "native.p17.detail.text")
        if content.exists && detail.exists && detail.frame.minX > content.frame.maxX {
            let w = app.windows.firstMatch.frame
            let screenshot = XCUIScreen.main.screenshot()
            for x in [content.frame.midX, detail.frame.midX] {
                for p in [CGPoint(x: x, y: 40), CGPoint(x: x, y: w.maxY - 6)] {
                    let c = rgb(screenshot, p)
                    print("P17_SPLIT point=\(p) rgb=\(c)")
                    XCTAssertTrue(isFill(c), "\(p) \(c)")
                }
            }
        } else {
            print("P17_SPLIT compact: columns not side by side")
        }
        shot("p17-split")
    }

    /// The Matching row: a Button and an empty VStack with AccessibilityHidden, both flexible.
    /// Up to .32, XCUI reported the whole row as the Button frame when its sibling had
    /// AccessibilityHidden (rows tile0, b, c, d), and the frame stayed after the cell became a Button.
    /// Since .33 a box without a double tap has no full-box hit shape, and .35 removed the last
    /// added hit shapes. Each Button reports its own half, as row a does. VoiceOver is not verified.
    func test4ButtonFrameBesideHiddenSurface() {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17a11y"])
        let tile = el(app, "native.p17.tile0")
        XCTAssertTrue(tile.waitForExistence(timeout: 15))
        let half = app.windows.firstMatch.frame.width * 0.6
        let control = el(app, "native.p17.a.tile")
        XCTAssertLessThan(control.frame.width, half, "row a (not hidden): \(control.frame)")
        for id in ["native.p17.tile0", "native.p17.b.tile", "native.p17.c.tile", "native.p17.d.tile"] {
            let frame = el(app, id).frame
            print("P17_A11Y \(id)=\(frame)")
            XCTAssertLessThan(frame.width, half, "\(id): \(frame)")
        }
        shot("p17-a11y-before")
        el(app, "native.p17.reveal").tap()
        let tile1 = el(app, "native.p17.tile1")
        XCTAssertTrue(tile1.waitForExistence(timeout: 5))
        print("P17_A11Y after tile0=\(tile.frame) tile1=\(tile1.frame)")
        XCTAssertLessThan(tile1.frame.width, half, "tile1: \(tile1.frame)")
        XCTAssertLessThan(tile.frame.width, half, "after: \(tile.frame)")
        // .35: the box has no added hit shape, so the empty center of this clear tile does not
        // press it. Plain SwiftUI (PlainProbe test7TileCenterTap, the same ButtonStyle composition)
        // also gives taps=0 at the center (measured). Tap the leading label text instead.
        tile1.tap()
        XCTAssertEqual(el(app, "native.p17.status").label, "taps=0", "the empty center does not press the tile, as in plain SwiftUI")
        tile1.coordinate(withNormalizedOffset: CGVector(dx: 0, dy: 0.5)).withOffset(CGVector(dx: 16, dy: 0)).tap()
        XCTAssertEqual(el(app, "native.p17.status").label, "taps=1", "a tap on the tile1 label hits tile1")
        shot("p17-a11y-after")
    }

    /// HStack.Spacing (.22): 12 and 0 are the gaps between the children; unset keeps the SwiftUI default.
    func test5HStackSpacing() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17hstack"])
        XCTAssertTrue(el(app, "native.p17.hstack.s12.a").waitForExistence(timeout: 15))
        func gap(_ name: String) -> CGFloat {
            let a = el(app, "native.p17.hstack.\(name).a").frame, b = el(app, "native.p17.hstack.\(name).b").frame
            print("P17_HSTACK \(name) a=\(a) b=\(b) gap=\(b.minX - a.maxX)")
            return b.minX - a.maxX
        }
        XCTAssertEqual(gap("s12"), 12, accuracy: 0.5)
        XCTAssertEqual(gap("s0"), 0, accuracy: 0.5)
        let standard = gap("default")
        XCTAssertGreaterThan(standard, 0.5, "unset spacing keeps the SwiftUI default")
        XCTAssertNotEqual(standard, 12, accuracy: 0.5)
        shot("p17-hstack-spacing")
    }

    /// A Section header with no HeaderColor keeps the native header color, as the old bridge
    /// Text(node.text) does (SwiftUINode.swift:2591-2598); HeaderColorLight/Dark still sets the color.
    func test6SectionHeaderColor() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p17header"])
        let plain = app.staticTexts["Default header"], colored = app.staticTexts["Colored header"]
        XCTAssertTrue(plain.waitForExistence(timeout: 15))
        XCTAssertTrue(colored.exists)
        let screen = XCUIScreen.main.screenshot()
        let cg = screen.image.cgImage!
        let scale = CGFloat(cg.width) / screen.image.size.width
        var buffer = [UInt8](repeating: 0, count: cg.width * cg.height * 4)
        CGContext(data: &buffer, width: cg.width, height: cg.height, bitsPerComponent: 8, bytesPerRow: cg.width * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: cg.width, height: cg.height))
        func at(_ x: Int, _ y: Int) -> (Int, Int, Int) {
            let i = (y * cg.width + x) * 4
            return (Int(buffer[i]), Int(buffer[i + 1]), Int(buffer[i + 2]))
        }
        func pixels(_ frame: CGRect) -> [(Int, Int, Int)] {
            (Int(frame.minX * scale)..<Int(frame.maxX * scale)).flatMap { x in
                (Int(frame.minY * scale)..<Int(frame.maxY * scale)).map { y in at(x, y) }
            }
        }
        let background = at(4, Int(plain.frame.midY * scale))
        let dark = background.0 < 128
        let plainPixels = pixels(plain.frame)
        // The strongest text pixel: darkest on a light background, lightest on a dark one.
        let strongest = dark ? plainPixels.map { max($0.0, $0.1, $0.2) }.max()! : plainPixels.map { min($0.0, $0.1, $0.2) }.min()!
        print("P17_HEADER bg=\(background) dark=\(dark) frame=\(plain.frame) strongest=\(strongest)")
        // Native header color: UIColor.secondaryLabel, rgba(60,60,67,0.6) light / rgba(235,235,245,0.6) dark,
        // over the grouped background (242,242,247 light / 0,0,0 dark): darkest channel 133 light, lightest 147 dark.
        // The forced .secondary before this fix drew a lighter header (187 in light mode).
        XCTAssertEqual(Double(strongest), dark ? 147 : 133, accuracy: 10, "the default header keeps the native color")
        let red = pixels(colored.frame).contains { $0.0 > 200 && $0.1 < 80 && $0.2 < 80 }
        XCTAssertTrue(red, "HeaderColorLight/Dark sets the header color")
        shot("p17-section-header")
    }
}
