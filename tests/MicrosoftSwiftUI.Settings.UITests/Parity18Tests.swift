import XCTest

// The iPad size-class needs in the -SwiftUIScreen p18split sample. The same tests run on an iPhone
// (compact) and an iPad (regular) destination: the reported size class selects the expectations.
final class Parity18Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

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
    func test3SplitViewKeepsTabBarInRegularWidth() { sizeClassRules(["-SwiftUISplitKeepsTabBar", "1"]) }

    private func sizeClassRules(_ extra: [String]) {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p18split"] + extra)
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
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p18split", "-SwiftUITabBarAlways", "1"])
        _ = status(app)
        XCTAssertFalse(tabBarShown(app))
        shot("p18-tabbar-always-hidden")
    }

    /// The split rule applies to column roots. A TabBarHidden page pushed on a column's stack is not
    /// a column root and hides the tab bar in every width, as the released 0.1.x bridge does
    /// (msuInSplitColumn is set on the column view only; SentenceStudio p20tb-ipad-ytchannel pair).
    func test4PushedPageInSplitColumnHidesTabBar() { pushedPage(onlyCompact: false) }

    /// A pushed page that sets TabBarHiddenOnlyInCompactWidth itself keeps the tab bar in regular width.
    func test5PushedPageWithOwnFlagKeepsTabBar() { pushedPage(onlyCompact: true) }

    private func pushedPage(onlyCompact: Bool) {
        continueAfterFailure = true
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p18split", "-SwiftUISplitKeepsTabBar", "1",
                                                             "-SwiftUIPushedOnlyCompact", onlyCompact ? "1" : "0"])
        let text = status(app)
        let compact = text.contains("sizeClass=compact")
        if !compact {
            var shown = tabBarShown(app)
            let deadline = Date().addingTimeInterval(5)
            while !shown && Date() < deadline { Thread.sleep(forTimeInterval: 0.5); shown = tabBarShown(app) }
            XCTAssertTrue(shown, "column root keeps the tab bar in regular width")
        }
        let push = el(app, "native.p18.push")
        XCTAssertTrue(push.waitForExistence(timeout: 10))
        push.tap()
        XCTAssertTrue(el(app, "native.p18.pushed.caption").waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 2)
        let shownAfter = tabBarShown(app)
        print("P18_PUSH compact=\(compact) ownFlag=\(onlyCompact) tabBarShown=\(shownAfter)")
        XCTAssertEqual(shownAfter, onlyCompact && !compact)
        shot((compact ? "p18-push-compact" : "p18-push-regular") + (onlyCompact ? "-ownflag" : ""))
    }
}
