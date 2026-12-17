import XCTest

// G1/G2 update scope and interop cost (-SwiftUIScreen p39counters). One leaf state change must evaluate
// only the leaf body and send only the leaf value; nothing is created or restructured. A modifier-only
// change must evaluate only the leaf modifier chain. Bodies are "view/common/chain" per node key; "unlisted"
// is every other counted body (other keys and runtime helper views).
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
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p39counters"])
        XCTAssertTrue(app.staticTexts["c.readout"].waitForExistence(timeout: 15))
        let first = read(app)
        print("MSUI_COUNTERS mount+first \(first)")
        // Mount: the VStack, its 7 views, and the nested component's Text. The component host reuses that
        // Text's node, so it is not counted again.
        XCTAssertTrue(first.hasPrefix("renders=2 nodes=9 "), first)
        app.buttons["c.bump"].tap()
        XCTAssertTrue(app.staticTexts["count 1"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1)
        let second = read(app)
        print("MSUI_COUNTERS leaf \(second)")
        // Between the two reads: the first read's render (the readout value) and the bump render (the
        // leaf value). Bytes are 2 for each UTF-16 unit of the two strings that were sent.
        let bytes = 2 * first.utf16.count + 2 * "count 1".utf16.count
        // One native read per render: the controlled TextField value.
        XCTAssertEqual(second,
            "renders=2 nodes=0 sets=2 bytes=\(bytes) modifiers=0 objects=0 structure=0 reads=2 " +
            "bodies native.p39.counters=0/0/0 c.leaf=1/0/0 c.sibling=0/0/0 c.field=0/0/0 c.bump=0/0/0 " +
            "c.dim=0/0/0 c.read=0/0/0 c.readout=1/0/0 c.inner=0/0/0 unlisted=0")
        app.buttons["c.dim"].tap()
        Thread.sleep(forTimeInterval: 1)
        let third = read(app)
        print("MSUI_COUNTERS modifier \(third)")
        // Bytes are only the readout string: PropertyBytes does not count modifier payloads (shallow).
        XCTAssertEqual(third,
            "renders=2 nodes=0 sets=1 bytes=\(2 * second.utf16.count) modifiers=1 objects=1 structure=0 reads=2 " +
            "bodies native.p39.counters=0/0/0 c.leaf=0/0/1 c.sibling=0/0/0 c.field=0/0/0 c.bump=0/0/0 " +
            "c.dim=0/0/0 c.read=0/0/0 c.readout=1/0/0 c.inner=0/0/0 unlisted=0")
    }
}
