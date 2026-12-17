import XCTest

// G8a: NativeView shows an app-made UIView as a UIViewRepresentable does. The expected values are
// from PlainProbeTests.test35NativeView (plain SwiftUI, the same views).
final class Parity41Tests: XCTestCase {
    override func setUp() { continueAfterFailure = false }

    func test1NativeViewSizeUpdateRelease() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p41"])
        XCTAssertTrue(app.otherElements["n.fixed"].waitForExistence(timeout: 15))
        Thread.sleep(forTimeInterval: 1)
        func size(_ id: String) -> CGSize { app.otherElements[id].firstMatch.frame.size }
        let width = app.windows.firstMatch.frame.width
        let start = (size("n.fixed"), size("n.framed"), size("n.none"), size("n.hug"))
        print("MSUI_NV start \(start)")
        // Default hugging: the representable fills the proposed width. Required hugging: intrinsic size.
        XCTAssertEqual(start.0.width, width, accuracy: 1)
        XCTAssertEqual(start.2.width, width, accuracy: 1)
        XCTAssertGreaterThan(start.0.height, 100)
        XCTAssertEqual(start.0.height, start.2.height, accuracy: 1)
        XCTAssertEqual(start.1, CGSize(width: 200, height: 60))
        XCTAssertEqual(start.3, CGSize(width: 120, height: 40))
        app.buttons["n.grow"].tap(); Thread.sleep(forTimeInterval: 1)
        print("MSUI_NV grow hug=\(size("n.hug")) fixed=\(size("n.fixed"))")
        XCTAssertEqual(size("n.hug"), CGSize(width: 160, height: 50))
        app.buttons["n.swap"].tap(); Thread.sleep(forTimeInterval: 1)
        // The replacement is shown (new instance, default hugging: fills the width).
        XCTAssertTrue(app.otherElements["n.fixed"].exists)
        XCTAssertEqual(size("n.fixed").width, width, accuracy: 1)
        app.buttons["n.check"].tap(); Thread.sleep(forTimeInterval: 0.5)
        let afterSwap = app.staticTexts["n.status"].label
        app.buttons["n.remove"].tap(); Thread.sleep(forTimeInterval: 1)
        app.buttons["n.check"].tap(); Thread.sleep(forTimeInterval: 1)
        app.buttons["n.check"].tap(); Thread.sleep(forTimeInterval: 0.5)
        let afterRemove = app.staticTexts["n.status"].label
        print("MSUI_NV afterswap=\(afterSwap) afterremove=\(afterRemove) exists=\(app.otherElements["n.fixed"].exists)")
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = "dotnet-p41"; a.lifetime = .keepAlways; add(a)
        XCTAssertEqual(afterSwap, "first=false second=true")
        XCTAssertFalse(app.otherElements["n.fixed"].exists)
        XCTAssertEqual(afterRemove, "first=false second=false")
    }
}
