import XCTest

// .35: container identifiers (the app's native.app.root and native.settings.split), the Scroll
// content identifier (F-15), and the text toolbar button color as plain SwiftUI draws it (R8-14). -SwiftUIScreen p28ids / p28split / p28toolbar.
final class Parity28Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    /// A VStack, an HStack and the Scroll content with Identifier show that ID as a container, and
    /// the children keep their own IDs. Control: a VStack without Identifier does not show its key
    /// (as before, so trees without Identifier do not change).
    func test1StackAndScrollContentIdentifiers() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p28ids"])
        XCTAssertTrue(el(app, "native.p28.item0").waitForExistence(timeout: 15))
        shot("p28-0-ids")
        let root = app.otherElements["native.p28.root"]
        let row = app.otherElements["native.p28.row"]
        let content = app.otherElements["native.p28.scroll.content"]
        print("P28_IDS root=\(root.exists) row=\(row.exists) content=\(content.exists) scroll=\(el(app, "native.p28.scroll").elementType.rawValue)")
        XCTAssertTrue(root.exists, "the VStack Identifier is in the tree")
        XCTAssertTrue(row.exists, "the HStack Identifier is in the tree")
        XCTAssertTrue(content.exists, "the Scroll ContentIdentifier is in the tree")
        XCTAssertTrue(row.staticTexts["native.p28.row.a"].exists, "a child of the row keeps its own ID")
        XCTAssertTrue(content.staticTexts["native.p28.item1"].exists, "a child of the content keeps its own ID")
        XCTAssertTrue(root.descendants(matching: .any)["native.p28.scroll.content"].exists, "the containers nest")
        XCTAssertTrue(el(app, "native.p28.scroll").exists, "the key still names the scroll view")
        XCTAssertTrue(el(app, "native.p28.plain.text").exists)
        XCTAssertFalse(el(app, "native.p28.plain").exists, "control: a VStack without Identifier adds no container")
        // The container modifiers keep the hit testing of the buttons inside them.
        el(app, "native.p28.row.button").tap()
        XCTAssertTrue(el(app, "native.p28.ids.last").waitForLabel(containing: "last=row"), el(app, "native.p28.ids.last").label)
        el(app, "native.p28.content.button").tap()
        XCTAssertTrue(el(app, "native.p28.ids.last").waitForLabel(containing: "last=content"), el(app, "native.p28.ids.last").label)
    }

    /// The SplitView Identifier is in the tree, and a sidebar row keeps its ID. On the phone the split
    /// view is compact and shows the sidebar column only.
    func test2SplitIdentifier() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p28split"])
        XCTAssertTrue(el(app, "native.p28.profile").waitForExistence(timeout: 15))
        shot("p28-1-split")
        let split = app.otherElements["native.p28.split"]
        print("P28_SPLIT split=\(split.exists) frame=\(split.frame)")
        XCTAssertTrue(split.exists, "the SplitView Identifier is in the tree")
        XCTAssertTrue(split.descendants(matching: .any)["native.p28.profile"].exists, "a sidebar row keeps its own ID")
    }

    /// The screen pixels in a frame (points).
    private func pixels(_ frame: CGRect) -> [(Int, Int, Int)] {
        let screen = XCUIScreen.main.screenshot()
        let cg = screen.image.cgImage!
        let scale = CGFloat(cg.width) / screen.image.size.width
        var buffer = [UInt8](repeating: 0, count: cg.width * cg.height * 4)
        CGContext(data: &buffer, width: cg.width, height: cg.height, bitsPerComponent: 8, bytesPerRow: cg.width * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: cg.width, height: cg.height))
        let xs = max(0, Int(frame.minX * scale))..<min(cg.width, Int(frame.maxX * scale))
        let ys = max(0, Int(frame.minY * scale))..<min(cg.height, Int(frame.maxY * scale))
        return xs.flatMap { x in ys.map { y in
            let i = (y * cg.width + x) * 4
            return (Int(buffer[i]), Int(buffer[i + 1]), Int(buffer[i + 2]))
        } }
    }

    /// R8-14: under a red theme tint in dark mode, Microsoft.SwiftUI draws the toolbar buttons as plain SwiftUI
    /// does (files/plainprobe, iOS 27.0: Save red=1157 white=0, + red=581, In page red=1693): the
    /// text bar button uses the tint. The 0.1.x bridge draws it white; that difference is reported,
    /// not copied. A text bar button with its own tint (green) keeps it.
    func test3ToolbarButtonsMatchPlainSwiftUI() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p28toolbar"])
        let save = app.buttons["native.p28.bar.save"], add = app.buttons["native.p28.bar.add"]
        let inPage = app.buttons["native.p28.bar.inpage"], tinted = app.buttons["native.p28.bar.tinted"]
        XCTAssertTrue(save.waitForExistence(timeout: 15))
        XCTAssertTrue(add.waitForExistence(timeout: 5))
        XCTAssertTrue(inPage.waitForExistence(timeout: 5))
        XCTAssertTrue(tinted.waitForExistence(timeout: 5))
        sleep(1)
        shot("p28-2-toolbar")
        func red(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 190 && $0.1 < 90 && $0.2 < 90 }.count }
        func green(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 < 90 && $0.1 > 190 && $0.2 < 90 }.count }
        func white(_ p: [(Int, Int, Int)]) -> Int { p.filter { $0.0 > 200 && $0.1 > 200 && $0.2 > 200 }.count }
        let s = pixels(save.frame), a = pixels(add.frame), b = pixels(inPage.frame), t = pixels(tinted.frame)
        print("P28_BAR save=\(save.frame) red=\(red(s)) white=\(white(s)) add=\(add.frame) red=\(red(a)) white=\(white(a)) inPage red=\(red(b)) tinted green=\(green(t)) white=\(white(t))")
        XCTAssertGreaterThan(red(s), 20, "the text toolbar button uses the tint, as in plain SwiftUI")
        XCTAssertEqual(white(s), 0, "the text toolbar button is not drawn in the label color")
        XCTAssertGreaterThan(red(a), 20, "the symbol toolbar button uses the tint")
        XCTAssertGreaterThan(red(b), 20, "a text button in the page uses the tint")
        XCTAssertGreaterThan(green(t), 20, "a text toolbar button with its own tint keeps it")
        save.tap()
        XCTAssertTrue(el(app, "native.p28.bar.last").waitForLabel(containing: "last=save"), el(app, "native.p28.bar.last").label)
    }
}
