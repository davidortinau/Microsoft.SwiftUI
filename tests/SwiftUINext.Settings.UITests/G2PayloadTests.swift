import XCTest

// G2 bounded interop work (-NextScreen g2payload). The screen runs its own steps (mount, leaf value,
// record, modifier, child insert) and asserts a bound for the record, modifier, and child payload bytes
// of each step (see G2PayloadScreen.cs). This test waits for its result text and requires PASS.
final class G2PayloadTests: XCTestCase {
    func test1PayloadBytesBounded() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "g2payload"])
        let result = app.staticTexts["g2.result"]
        XCTAssertTrue(result.waitForExistence(timeout: 15))
        let done = NSPredicate { _, _ in result.label != "running" }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: done, evaluatedWith: nil)], timeout: 20), .completed)
        print("NEXT_G2 ui result=\(result.label)")
        XCTAssertEqual(result.label, "PASS")
    }
}
