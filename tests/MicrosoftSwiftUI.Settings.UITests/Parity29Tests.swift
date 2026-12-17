import XCTest

// .35 purity batch: Microsoft.SwiftUI adds no hit shapes that plain SwiftUI does not have. The expected values
// are the measured results of the plain SwiftUI probe (PlainProbe -Probe hit, at the same spots).
// The plain "Clear" box is a padded VStack with no background (what a Swift user writes for a box
// with no fill), not a copy of the Microsoft.SwiftUI box: PLAIN_HIT fill +1, clear +10, clear text +10,
// gap automatic +100, gap plain 0. The probe app is tests/SwiftUIPlainProbe.
final class Parity29Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func taps(_ app: XCUIApplication) -> String {
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        return el(app, "native.p29.taps").label
    }

    private func point(_ app: XCUIApplication, _ x: CGFloat, _ y: CGFloat) -> XCUICoordinate {
        app.coordinate(withNormalizedOffset: .zero).withOffset(CGVector(dx: x, dy: y))
    }

    func test1HitSpotsMatchPlainSwiftUI() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p29hit"])
        let fill = el(app, "native.p29.surf.fill.text"), clear = el(app, "native.p29.surf.clear.text")
        XCTAssertTrue(fill.waitForExistence(timeout: 15))
        shot("p29-0-hit")
        point(app, fill.frame.midX, fill.frame.minY - 12).doubleTap()
        let afterFill = taps(app)
        point(app, clear.frame.midX, clear.frame.minY - 12).doubleTap()
        let afterClear = taps(app)
        point(app, clear.frame.midX, clear.frame.midY).doubleTap()
        let afterClearText = taps(app)
        let gap = el(app, "native.p29.gap"), gapPlain = el(app, "native.p29.gapplain")
        point(app, gap.frame.midX, gap.frame.midY).tap()
        let afterGap = taps(app)
        point(app, gapPlain.frame.midX, gapPlain.frame.midY).tap()
        let afterGapPlain = taps(app)
        print("P29_HIT fill=\(afterFill) clear=\(afterClear) clearText=\(afterClearText) gap=\(gap.frame) \(afterGap) gapPlain=\(gapPlain.frame) \(afterGapPlain)")
        XCTAssertEqual(afterFill, "Taps: 1", "a double tap on the filled padding counts, as in plain SwiftUI")
        XCTAssertEqual(afterClear, "Taps: 11", "a double tap on the padding with no fill counts, as in plain SwiftUI")
        XCTAssertEqual(afterClearText, "Taps: 21")
        XCTAssertEqual(afterGap, "Taps: 121", "an automatic-style Button takes a tap in its label gap, as in plain SwiftUI")
        XCTAssertEqual(afterGapPlain, "Taps: 121", "a plain-style Button does not take a tap in its label gap, as in plain SwiftUI")
    }

    // Slice 1 #11: the split of two full-width bootstrap buttons in an HStack with spacing
    // 0. The probe prints the frames; PlainProbe test5SegmentSplit prints the plain SwiftUI frames.
    func test2SegmentSplitMatchesPlainSwiftUI() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p29seg"])
        let today = el(app, "native.p29.mode.today"), own = el(app, "native.p29.mode.chooseown")
        XCTAssertTrue(today.waitForExistence(timeout: 15))
        shot("p29-seg-today")
        print("P29_SEG today-selected today=\(today.frame) own=\(own.frame)")
        let first = (today.frame.width, own.frame.width)
        own.tap()
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        shot("p29-seg-own")
        print("P29_SEG own-selected today=\(today.frame) own=\(own.frame)")
        // Plain SwiftUI (measured): the two flexible buttons split the row evenly in both states.
        XCTAssertEqual(first.0, first.1, accuracy: 1)
        XCTAssertEqual(today.frame.width, own.frame.width, accuracy: 1)
    }

    // Slice 1 #5: the spell-check underline in an email field after Return and after Sign In.
    func test3SpellUnderlineMatchesPlainSwiftUI() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p29spell"])
        let field = el(app, "native.p29.spell.email")
        XCTAssertTrue(field.waitForExistence(timeout: 15))
        field.tap()
        field.typeText("teh wrng speling ")
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        let typed = SpellPixels.red(in: field.frame)
        shot("p29-spell-typed")
        el(app, "native.p29.spell.submit").tap()
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        let unfocused = SpellPixels.red(in: field.frame)
        shot("p29-spell-unfocused")
        print("P29_SPELL type=\(field.elementType.rawValue) frame=\(field.frame) typed=\(typed) afterSignIn=\(unfocused) value=\(String(describing: field.value))")
        // Plain SwiftUI (PLAIN_SPELL, measured): the underline shows after typing and stays after the
        // focus moves (1608 red pixels before and after). The released app clears it; Microsoft.SwiftUI matches SwiftUI.
        XCTAssertGreaterThan(typed, 0, "the spell-check underline shows after typing")
        XCTAssertGreaterThan(unfocused, typed / 2, "the underline stays after Sign In, as in plain SwiftUI")
    }
}

enum SpellPixels {
    /// Pixels that are strong red (the spell-check underline) inside a frame in points.
    static func red(in frame: CGRect) -> Int {
        let image = XCUIScreen.main.screenshot().image
        guard let cg = image.cgImage else { return -1 }
        let scale = CGFloat(cg.width) / image.size.width
        let w = cg.width, h = cg.height
        var data = [UInt8](repeating: 0, count: w * h * 4)
        let ctx = CGContext(data: &data, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4,
                            space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        ctx.draw(cg, in: CGRect(x: 0, y: 0, width: w, height: h))
        let r = frame.insetBy(dx: -2, dy: -4)
        var count = 0
        for y in max(0, Int(r.minY * scale))..<min(h, Int(r.maxY * scale)) {
            for x in max(0, Int(r.minX * scale))..<min(w, Int(r.maxX * scale)) {
                let i = (y * w + x) * 4
                if data[i] > 180 && data[i + 1] < 110 && data[i + 2] < 110 { count += 1 }
            }
        }
        return count
    }
}
