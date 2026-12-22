import XCTest

// The .23 SentenceStudio report in the -SwiftUIScreen p23toolbar sample.
final class Parity23Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func status(_ app: XCUIApplication, _ tab: String) -> String { el(app, "native.p23.\(tab).status").label }

    /// Taps the tab button (iPhone: the bottom tab bar; iPad: the top tab bar).
    private func selectTab(_ app: XCUIApplication, _ name: String) {
        let buttons = app.buttons.matching(NSPredicate(format: "label == %@", name))
        let hit = (0..<buttons.count).map { buttons.element(boundBy: $0) }.first { $0.isHittable }
        XCTAssertNotNil(hit, "tab \(name)")
        hit?.tap()
    }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    /// Removes and adds again the wand ToolbarItem (same key) from the given tab, forces a GC, and
    /// then taps the wand on the Study tab. SentenceStudio iPad Library > Vocabulary > Study > wand
    /// failed 3/3.
    private func readd(from tab: String, label: String) {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p23toolbar"])
        XCTAssertTrue(el(app, "native.p23.study.status").waitForExistence(timeout: 15))
        let wand = app.buttons["native.p23.wand"]
        XCTAssertTrue(wand.waitForExistence(timeout: 5))
        wand.tap()
        XCTAssertTrue(el(app, "native.p23.study.status").waitForLabel(containing: "taps=1"), status(app, "study"))
        for round in 1...3 {
            if tab == "other" { selectTab(app, "Other") }
            XCTAssertTrue(el(app, "native.p23.\(tab).toggle").waitForExistence(timeout: 5))
            el(app, "native.p23.\(tab).toggle").tap()
            XCTAssertTrue(el(app, "native.p23.\(tab).status").waitForLabel(containing: "wand=hidden"), status(app, tab))
            el(app, "native.p23.\(tab).toggle").tap()
            XCTAssertTrue(el(app, "native.p23.\(tab).status").waitForLabel(containing: "wand=shown"), status(app, tab))
            el(app, "native.p23.\(tab).collect").tap()
            XCTAssertTrue(el(app, "native.p23.\(tab).status").waitForLabel(containing: "gc=\(round)"), status(app, tab))
            if tab == "other" { selectTab(app, "Study") }
            XCTAssertTrue(app.buttons["native.p23.wand"].waitForExistence(timeout: 5))
            app.buttons["native.p23.wand"].tap()
            let ok = el(app, "native.p23.study.status").waitForLabel(containing: "taps=\(round + 1) gc=\(round) gen=\(round) tapped=\(round)")
            print("P23_TOOLBAR from=\(tab) round=\(round) status=\(status(app, "study"))")
            XCTAssertTrue(ok, "round \(round): \(status(app, "study"))")
        }
        shot(label)
    }

    func test1ReaddedToolbarItemRunsActionAfterGC() { readd(from: "study", label: "p23-toolbar-same-tab") }

    func test2ReaddedOffscreenToolbarItemRunsActionAfterGC() { readd(from: "other", label: "p23-toolbar-other-tab") }
}

extension XCUIElement {
    func waitForLabel(containing text: String, timeout: TimeInterval = 5) -> Bool {
        let predicate = NSPredicate(format: "label CONTAINS %@", text)
        return XCTWaiter().wait(for: [XCTNSPredicateExpectation(predicate: predicate, object: self)], timeout: timeout) == .completed
    }
}
