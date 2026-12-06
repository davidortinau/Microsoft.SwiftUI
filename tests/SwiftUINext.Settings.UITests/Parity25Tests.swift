import XCTest

// R3-2 in the -NextScreen p25tabs sample: after a scroll minimizes the tab bar, the next page shows the
// expanded bar (as the released 0.1.x build does), in a collapsed SplitView and on a NavigationStack push.
final class Parity25Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { NextShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let end = Date().addingTimeInterval(timeout)
        while Date() < end {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func launch() -> XCUIApplication {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "p25tabs"])
        XCTAssertTrue(el(app, "native.p25.status").waitForExistence(timeout: 15))
        return app
    }

    private func tab(_ app: XCUIApplication, _ title: String) -> XCUIElement { app.tabBars.buttons[title].firstMatch }

    private func collapsed(_ app: XCUIApplication, _ title: String) -> Bool {
        (tab(app, title).value as? String ?? "").contains("Collapsed")
    }

    private func minimize(_ app: XCUIApplication, _ selected: String) -> Bool {
        for _ in 0..<4 {
            let start = app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.7))
            start.press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.35)))
            if waitFor(2, { collapsed(app, selected) }) { return true }
        }
        return false
    }

    func test1SplitPageAfterMinimizeShowsExpandedBar() {
        let app = launch()
        XCTAssertTrue(minimize(app, "Settings"), "the bar minimizes on scroll down")
        shot("p25-settings-minimized")
        let row = el(app, "native.p25.row.12")
        for _ in 0..<4 where !(row.exists && row.isHittable) { app.swipeUp() }
        XCTAssertTrue(collapsed(app, "Settings"), "the bar is collapsed before the page opens")
        row.tap()
        XCTAssertTrue(el(app, "native.p25.detail.status").waitForExistence(timeout: 5))
        let study = tab(app, "Study")
        let expanded = waitFor(3) { study.exists && study.isHittable && !collapsed(app, "Settings") }
        print("P25_TABS split page: study.exists=\(study.exists) settings.value=\(tab(app, "Settings").value as? String ?? "")")
        shot("p25-settings-page")
        XCTAssertTrue(expanded, "the opened page shows the expanded tab bar")

        // Back to the list, then another page: the bar is still expanded.
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(row.waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { study.exists && study.isHittable }, "the list after Back shows the expanded bar")
        shot("p25-settings-back")
    }

    func test2PushAfterMinimizeShowsExpandedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        XCTAssertTrue(minimize(app, "Study"), "the bar minimizes on scroll down")
        let open = el(app, "native.p25.study.open")
        for _ in 0..<6 where !(open.exists && open.isHittable) { app.swipeUp() }
        XCTAssertTrue(collapsed(app, "Study"), "the bar is collapsed before the push")
        open.tap()
        XCTAssertTrue(el(app, "native.p25.pushed.status").waitForExistence(timeout: 5))
        let settings = tab(app, "Settings")
        let expanded = waitFor(3) { settings.exists && settings.isHittable && !collapsed(app, "Study") }
        print("P25_TABS pushed page: settings.exists=\(settings.exists) study.value=\(tab(app, "Study").value as? String ?? "")")
        shot("p25-study-pushed")
        XCTAssertTrue(expanded, "the pushed page shows the expanded tab bar")
    }

    // R8-2: a pop does not expand the bar. The released build keeps a bar that was minimized on the
    // pushed page minimized after Back.
    func test3BackAfterMinimizeKeepsMinimizedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        let open = el(app, "native.p25.study.open")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        open.tap()
        XCTAssertTrue(el(app, "native.p25.pushed.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !collapsed(app, "Study") }, "the push shows the expanded bar")
        XCTAssertTrue(minimize(app, "Study"), "the bar minimizes on the pushed page")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.pushed.status").exists && el(app, "native.p25.study.p1").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS study back: study.value=\(tab(app, "Study").value as? String ?? "")")
        shot("p25-study-back")
        XCTAssertTrue(collapsed(app, "Study"), "Back keeps the minimized bar")
    }

    func test4SplitBackAfterMinimizeKeepsMinimizedBar() {
        let app = launch()
        el(app, "native.p25.row.2").tap()
        XCTAssertTrue(el(app, "native.p25.detail.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !collapsed(app, "Settings") }, "the page shows the expanded bar")
        XCTAssertTrue(minimize(app, "Settings"), "the bar minimizes on the detail page")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(el(app, "native.p25.row.2").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.detail.status").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS split back: settings.value=\(tab(app, "Settings").value as? String ?? "")")
        shot("p25-settings-back-minimized")
        XCTAssertTrue(collapsed(app, "Settings"), "Back to the list keeps the minimized bar")
    }

    /// R8-2 (app path): Library > Vocabulary > word > Back. The pushed editor hides the tab bar.
    func test5BackFromTabBarHiddenPageKeepsMinimizedBar() {
        let app = launch()
        tab(app, "Study").tap()
        XCTAssertTrue(el(app, "native.p25.study.p1").waitForExistence(timeout: 5))
        let open = el(app, "native.p25.study.openHidden")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        XCTAssertTrue(minimize(app, "Study") || collapsed(app, "Study"), "the bar minimizes on the list")
        XCTAssertTrue(open.isHittable)
        open.tap()
        XCTAssertTrue(el(app, "native.p25.hidden.status").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !app.tabBars.firstMatch.exists || !app.tabBars.firstMatch.isHittable }, "the editor hides the bar")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.hidden.status").exists && el(app, "native.p25.study.p1").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.0))
        print("P25_TABS hidden back: study.value=\(tab(app, "Study").value as? String ?? "") buttons=\(app.tabBars.firstMatch.buttons.count)")
        shot("p25-hidden-back")
        XCTAssertTrue(collapsed(app, "Study"), "Back from a page that hides the bar keeps the minimized bar")
    }

    /// R8-11: an outer Toolbar item (the app's Sam entry) follows the items of the page it wraps.
    func test6OuterToolbarItemFollowsPageItems() {
        let app = launch()
        tab(app, "Study").tap()
        let open = el(app, "native.p25.study.openHidden")
        for _ in 0..<8 where !(open.exists && open.isHittable) { app.swipeUp() }
        open.tap()
        XCTAssertTrue(el(app, "native.p25.hidden.status").waitForExistence(timeout: 5))
        let ask = el(app, "native.p25.hidden.ask"), delete = el(app, "native.p25.hidden.delete"), save = el(app, "native.p25.hidden.save")
        XCTAssertTrue(ask.waitForExistence(timeout: 3) && delete.exists && save.exists)
        RunLoop.current.run(until: Date().addingTimeInterval(0.5))
        print("R811 ask label=\(ask.label) value=\(ask.value as? String ?? "-")")
        print("R811 x: delete=\(delete.frame.minX) save=\(save.frame.minX) ask=\(ask.frame.minX)")
        shot("p25-r811-toolbar-order")
        XCTAssertLessThan(delete.frame.minX, save.frame.minX, "the page items keep their order")
        XCTAssertLessThan(save.frame.minX, ask.frame.minX, "the outer item follows the page items")
        XCTAssertTrue(ask.isHittable, "the overlay toolbar item still takes taps")
        XCTAssertEqual(ask.value as? String, "3 items", "ActionButton.BadgeCount shows a count badge")
    }

    /// R8-2, the app path as SentenceStudio has it on the phone: Library (a collapsed three-column
    /// SplitView) > Vocabulary (content column) > swipe up twice (the bar minimizes) > a word (the
    /// detail column, a Form that hides the tab bar) > Back. The released build keeps the bar
    /// minimized (2 tab-bar buttons, Settings not hittable); .31 expanded it.
    func test7LibraryVocabularyWordBackKeepsMinimizedBar() {
        let app = launch()
        tab(app, "Library").tap()
        let vocabulary = el(app, "native.p25.library.vocabulary")
        XCTAssertTrue(vocabulary.waitForExistence(timeout: 5))
        vocabulary.tap()
        XCTAssertTrue(el(app, "native.p25.vocab.word.1").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor(3) { !collapsed(app, "Library") }, "the Vocabulary push shows the expanded bar")
        let bar = app.tabBars.firstMatch
        print("P25_LIB v1 buttons=\(bar.buttons.count) settingsHittable=\(tab(app, "Settings").isHittable)")
        XCTAssertTrue(minimize(app, "Library"), "the bar minimizes on the Vocabulary list")
        app.swipeUp()
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        XCTAssertTrue(collapsed(app, "Library"))
        print("P25_LIB v2 buttons=\(bar.buttons.count) settingsHittable=\(tab(app, "Settings").isHittable)")
        shot("p25-lib-2-scrolled")
        let word = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'native.p25.vocab.word.'")).allElementsBoundByIndex.first { $0.isHittable && $0.frame.minY > 250 }
        XCTAssertNotNil(word, "a word row is on screen")
        word?.tap()
        let opened = el(app, "native.p25.word.status").waitForExistence(timeout: 5)
        print("P25_LIB after word tap trail=\(el(app, opened ? "native.p25.word.trail" : "native.p25.trail").label)")
        XCTAssertTrue(opened, "the word page opens")
        XCTAssertTrue(waitFor(3) { !bar.exists || !bar.isHittable }, "the word page hides the bar")
        RunLoop.current.run(until: Date().addingTimeInterval(0.8))
        print("P25_LIB v3 exists=\(bar.exists)")
        shot("p25-lib-3-word")
        app.navigationBars["Edit Vocabulary Word"].buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor(5) { !el(app, "native.p25.word.status").exists })
        RunLoop.current.run(until: Date().addingTimeInterval(1.5))
        let buttons = bar.buttons.count, settingsHittable = tab(app, "Settings").isHittable
        print("P25_LIB v4 buttons=\(buttons) settingsHittable=\(settingsHittable) library.value=\(tab(app, "Library").value as? String ?? "")")
        shot("p25-lib-4-back")
        XCTAssertTrue(collapsed(app, "Library"), "Back from the word keeps the minimized bar")
        XCTAssertFalse(settingsHittable, "the minimized bar does not show the other tabs")
    }
}
