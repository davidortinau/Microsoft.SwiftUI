import XCTest
import UIKit

// LineHeight on Button, TextField, SecureField and TextEditor in the -SwiftUIScreen
// p26lineheight sample, at a large Dynamic Type size (the 44 pt minimum height hides the
// difference at the default size). Each control is shown without and with LineHeight 1.5.
final class Parity26Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        let app = SwiftUIShell.launch(signedOut: false, extra: [
            "-SwiftUIScreen", "p26lineheight",
            "-UIPreferredContentSizeCategoryName", "UICTContentSizeCategoryAccessibilityXL",
        ])
        XCTAssertTrue(el(app, "native.p26.button.tall").waitForExistence(timeout: 15))
        return app
    }

    private func pair(_ app: XCUIApplication, _ name: String) -> (CGRect, CGRect) {
        let normal = el(app, "native.p26.\(name).normal"), tall = el(app, "native.p26.\(name).tall")
        for _ in 0..<4 where !(tall.exists && tall.isHittable) { app.swipeUp() }
        XCTAssertTrue(tall.waitForExistence(timeout: 5), name)
        print("P26_LINES \(name) normal=\(normal.frame) tall=\(tall.frame)")
        return (normal.frame, tall.frame)
    }

    /// The height from the first to the last row of an element's screenshot that has text pixels.
    private func inkHeight(_ element: XCUIElement) -> CGFloat {
        guard let cg = UIImage(data: element.screenshot().pngRepresentation)?.cgImage,
              let data = cg.dataProvider?.data, let bytes = CFDataGetBytePtr(data) else { return 0 }
        let bpr = cg.bytesPerRow, bpp = cg.bitsPerPixel / 8
        func pixel(_ x: Int, _ y: Int) -> (Int, Int, Int) {
            let o = y * bpr + x * bpp
            return (Int(bytes[o]), Int(bytes[o + 1]), Int(bytes[o + 2]))
        }
        let bg = pixel(cg.width - 4, cg.height - 4)
        var first = -1, last = -1
        for y in 0..<cg.height {
            var ink = false
            for x in stride(from: 0, to: cg.width * 2 / 3, by: 2) {
                let p = pixel(x, y)
                if abs(p.0 - bg.0) + abs(p.1 - bg.1) + abs(p.2 - bg.2) > 180 { ink = true; break }
            }
            if ink { if first < 0 { first = y }; last = y }
        }
        return first < 0 ? 0 : CGFloat(last - first + 1) * element.frame.height / CGFloat(cg.height)
    }

    func test1LineHeightOnButtonAndSingleLineFields() {
        let app = launch()
        shot("p26-line-height-top")
        for name in ["button", "field", "secure"] {
            let (normal, tall) = pair(app, name)
            XCTAssertGreaterThan(normal.height, 44, "\(name): the large size is past the 44 pt minimum")
            XCTAssertGreaterThan(tall.height, normal.height + 8, "\(name): LineHeight 1.5 makes the line taller")
        }
    }

    func test2LineHeightOnMultilineFieldAndEditor() {
        let app = launch()
        let (normal, tall) = pair(app, "multiline")
        // At AccessibilityXL the body font is 40 pt: each line is 60 pt at 1.5 instead of about 48 pt.
        XCTAssertGreaterThan(tall.height, normal.height + 30, "multiline: each of the three lines is taller")
        let editorNormal = el(app, "native.p26.editor.normal"), editorTall = el(app, "native.p26.editor.tall")
        for _ in 0..<6 where !(editorTall.exists && editorTall.isHittable && editorTall.frame.maxY < app.frame.maxY - 40) { app.swipeUp() }
        let inkNormal = inkHeight(editorNormal), inkTall = inkHeight(editorTall)
        print("P26_LINES editor inkNormal=\(inkNormal) inkTall=\(inkTall) frames=\(editorNormal.frame) \(editorTall.frame)")
        shot("p26-line-height-editor")
        XCTAssertGreaterThan(inkNormal, 60, "the editor shows its three lines")
        XCTAssertGreaterThan(inkTall, inkNormal + 18, "editor: the two line gaps are taller")
    }
}
