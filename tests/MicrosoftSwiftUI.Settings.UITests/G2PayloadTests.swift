import XCTest

// G2 bounded interop work (-SwiftUIScreen g2payload). The screen runs its own steps (mount, leaf value,
// record, modifier, child insert) and asserts the exact expected record, modifier, modifier-handle,
// child, and environment-report payload counters for each step (see G2PayloadScreen.cs). This test
// waits for the result and requires "ok" for each step and PASS for the result.
final class G2PayloadTests: XCTestCase {
    func test1PayloadBytesBounded() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "g2payload"])
        let result = app.staticTexts["g2.result"]
        XCTAssertTrue(result.waitForExistence(timeout: 15))
        let done = NSPredicate { _, _ in result.label != "running" }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: done, evaluatedWith: nil)], timeout: 20), .completed)
        print("MSUI_G2 ui result=\(result.label)")
        for step in ["mount", "leaf", "record", "modifier", "child"] {
            let check = app.staticTexts["g2.check." + step]
            XCTAssertTrue(check.exists, "g2.check.\(step) missing")
            print("MSUI_G2 ui step=\(step) check=\(check.label)")
            XCTAssertEqual(check.label, "ok", "step \(step)")
        }
        XCTAssertEqual(result.label, "PASS")
    }
}
