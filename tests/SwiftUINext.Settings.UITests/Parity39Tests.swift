import XCTest

// G1/G2 update scope and interop cost (-NextScreen p39counters). One leaf state change must evaluate
// only the leaf body and send only the leaf value; nothing is created or restructured.
final class Parity39Tests: XCTestCase {
    private func label(_ app: XCUIApplication, _ id: String) -> String { app.staticTexts[id].label }

    private func read(_ app: XCUIApplication) -> String {
        let before = label(app, "c.readout")
        app.buttons["c.read"].tap()
        let changed = NSPredicate { _, _ in self.label(app, "c.readout") != before }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: changed, evaluatedWith: nil)], timeout: 10), .completed)
        // The SwiftUI body evaluations after this render are counted before the next read.
        Thread.sleep(forTimeInterval: 1)
        return label(app, "c.readout")
    }

    func test1LeafChangeScope() {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p39counters"])
        XCTAssertTrue(app.staticTexts["c.readout"].waitForExistence(timeout: 15))
        let first = read(app)
        print("NEXT_COUNTERS mount+first \(first)")
        app.buttons["c.bump"].tap()
        XCTAssertTrue(app.staticTexts["count 1"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1)
        let second = read(app)
        print("NEXT_COUNTERS leaf \(second)")
        // Between the two reads: the first read's render (the readout value) and the bump render (the
        // leaf value). Bytes are 2 for each UTF-16 unit of the two strings that were sent.
        let bytes = 2 * first.utf16.count + 2 * "count 1".utf16.count
        XCTAssertEqual(second,
            "renders=2 nodes=0 sets=2 bytes=\(bytes) modifiers=0 structure=0 " +
            "bodies c.leaf=1 c.sibling=0 c.bump=0 c.readout=1")
    }
}
