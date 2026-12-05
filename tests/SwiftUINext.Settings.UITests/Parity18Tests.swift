import XCTest

// The iPad size-class needs in the -NextScreen p18split sample. The same tests run on an iPhone
// (compact) and an iPad (regular) destination: the reported size class selects the expectations.
final class Parity18Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

    /// The "Other" tab can be hit (iPhone: the bottom tab bar; iPad: the top tab bar).
    private func tabBarShown(_ app: XCUIApplication) -> Bool {
        let others = app.descendants(matching: .any).matching(NSPredicate(format: "label == 'Other'"))
        let count = others.count
        let hits = (0..<count).map { others.element(boundBy: $0).isHittable }
        return hits.contains(true)
    }

    private func status(_ app: XCUIApplication) -> String {
        let status = el(app, "native.p18.status")
        XCTAssertTrue(status.waitForExistence(timeout: 15))
        let text = status.label.isEmpty ? (status.value as? String ?? "") : status.label
        print("P18_STATUS \(text)")
        return text
    }

    /// The split view reports the size class once; a compact width hides the tab bar and leaves out
    /// the HiddenInCompactWidth toolbar item and row; a regular width keeps all three.
    func test1SizeClassRules() { sizeClassRules([]) }

    /// The same rules with TabBarHiddenOnlyInCompactWidth on the SplitView and only TabBarHidden on
    /// the page (the released bridge's split-column rule).
    func test3SplitViewKeepsTabBarInRegularWidth() { sizeClassRules(["-NextSplitKeepsTabBar", "1"]) }

    private func sizeClassRules(_ extra: [String]) {
        continueAfterFailure = true
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p18split"] + extra)
        let text = status(app)
        let compact = text.contains("sizeClass=compact")
        XCTAssertTrue(compact || text.contains("sizeClass=regular"), text)
        XCTAssertTrue(text.contains("reports=1"), text)
        let fullScreen = el(app, "native.p18.fullScreen")
        let regularOnly = el(app, "native.p18.regularOnly")
        print("P18_RULES compact=\(compact) fullScreen=\(fullScreen.exists) regularOnly=\(regularOnly.exists)")
        XCTAssertEqual(fullScreen.exists, !compact)
        XCTAssertEqual(regularOnly.exists, !compact)
        // The iPad top tab bar can show a moment after the page; wait for it in a regular width.
        var shown = tabBarShown(app)
        let deadline = Date().addingTimeInterval(5)
        while !compact && !shown && Date() < deadline { Thread.sleep(forTimeInterval: 0.5); shown = tabBarShown(app) }
        XCTAssertEqual(shown, !compact)
        if !compact {
            // The content column takes its ideal width (380), beside the 2-column detail.
            let content = el(app, "native.p18.item")
            print("P18_CONTENT frame=\(content.frame)")
        }
        shot((compact ? "p18-compact" : "p18-regular") + (extra.isEmpty ? "" : "-split"))
    }

    /// Without TabBarHiddenOnlyInCompactWidth, TabBarHidden hides the tab bar in every width (no change).
    func test2TabBarHiddenInEveryWidthByDefault() {
        continueAfterFailure = true
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p18split", "-NextTabBarAlways", "1"])
        _ = status(app)
        XCTAssertFalse(tabBarShown(app))
        shot("p18-tabbar-always-hidden")
    }
}
