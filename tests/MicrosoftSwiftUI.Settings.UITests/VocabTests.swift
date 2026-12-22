import XCTest

// SentenceStudio slice 6 in the -SwiftUIScreen vocab sample: navigation subtitle, Searchable with
// tokens, swipe actions, toast, accessibility label/selected/hidden, the stacking tile row, the
// sideways badge row, and TextEditor.
final class VocabTests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "vocab"])
        XCTAssertTrue(el(app, "native.vocab.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func status(_ app: XCUIApplication) -> String { el(app, "native.vocab.status").label }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func scrollTo(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        let element = el(app, id)
        var swipes = 0
        while (!element.exists || !element.isHittable) && swipes < 8 {
            app.swipeUp(velocity: .slow)
            swipes += 1
        }
        XCTAssertTrue(element.exists, id)
        return element
    }

    func test1SubtitleSearchAndTokens() {
        let app = launch()
        XCTAssertTrue(app.staticTexts["4 word(s)"].waitForExistence(timeout: 5), "navigation subtitle")
        let search = app.searchFields.firstMatch
        XCTAssertTrue(search.waitForExistence(timeout: 5))
        search.tap()
        // Suggested tokens show while the search field is active.
        let known = app.buttons["Known"].firstMatch.exists ? app.buttons["Known"].firstMatch : app.staticTexts["Known"].firstMatch
        XCTAssertTrue(known.waitForExistence(timeout: 5), "suggested token")
        known.tap()
        // Selecting a token also clears the typed text, so the last log line can be "search:".
        XCTAssertTrue(waitFor { self.status(app).contains("count=2") }, status(app))
        search.typeText("sch")
        XCTAssertTrue(waitFor { self.status(app).contains("count=1") }, status(app))
        XCTAssertTrue(app.staticTexts["1 word(s)"].exists || el(app, "native.vocab.word.w3").exists)
        shot("vocab-search-token")
    }

    func test2SwipeActionsAndToast() {
        let app = launch()
        let row = el(app, "native.vocab.row.w2")
        XCTAssertTrue(row.waitForExistence(timeout: 5))
        row.swipeLeft()
        let delete = el(app, "native.vocab.row.w2.swipe.delete")
        XCTAssertTrue(delete.waitForExistence(timeout: 5), "trailing swipe action")
        shot("vocab-swipe-delete")
        delete.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("swipe:w2:delete") && self.status(app).contains("count=3") }, status(app))
        let toast = el(app, "native.vocab.toast.toast")
        XCTAssertTrue(toast.waitForExistence(timeout: 3), "toast shows")
        XCTAssertTrue(toast.label.contains("Deleted sea"), toast.label)
        shot("vocab-toast")
        XCTAssertTrue(waitFor(6) { !toast.exists }, "toast times out")
        XCTAssertTrue(waitFor { self.status(app).contains("toast-dismissed:timeout") }, status(app))

        let first = el(app, "native.vocab.row.w1")
        first.swipeRight()
        let study = el(app, "native.vocab.row.w1.swipe.study")
        XCTAssertTrue(study.waitForExistence(timeout: 5), "leading swipe action")
        study.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("swipe:w1:study") }, status(app))
        XCTAssertTrue(toast.waitForExistence(timeout: 3))
        toast.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("toast-dismissed:tap") }, status(app))
    }

    func test3AccessibilityLabelSelectedHidden() {
        let app = launch()
        let row = el(app, "native.vocab.row.w1")
        XCTAssertTrue(row.waitForExistence(timeout: 5))
        XCTAssertEqual(row.label, "사과, apple, known")
        let tile = scrollTo(app, "native.vocab.tile.a")
        XCTAssertEqual(tile.label, "달")
        XCTAssertFalse(tile.isSelected)
        XCTAssertFalse(el(app, "native.vocab.tile.check.a").exists, "hidden symbol is not in the tree")
        tile.tap()
        XCTAssertTrue(waitFor { tile.isSelected }, "selected trait")
        XCTAssertEqual(tile.label, "달, selected")
        XCTAssertFalse(el(app, "native.vocab.tile.b").isSelected)
        let announce = scrollTo(app, "native.vocab.announce")
        announce.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("announce:1") }, status(app))
        shot("vocab-a11y")
    }

    func test4TileRowStacksWhenNarrow() {
        let app = launch()
        let a = scrollTo(app, "native.vocab.tile.a")
        let b = el(app, "native.vocab.tile.b")
        XCTAssertEqual(a.frame.minY, b.frame.minY, accuracy: 2, "short tiles share one row")
        let toggle = el(app, "native.vocab.wide")
        toggle.switches.firstMatch.exists ? toggle.switches.firstMatch.tap() : toggle.tap()
        XCTAssertTrue(waitFor { b.frame.minY >= a.frame.maxY - 1 }, "long tiles stack: a=\(a.frame) b=\(b.frame)")
        shot("vocab-tiles-stacked")
        let badges = scrollTo(app, "native.vocab.badges")
        XCTAssertTrue(el(app, "native.vocab.badge.text.0").exists)
        let last = el(app, "native.vocab.badge.text.7")
        XCTAssertTrue(last.exists && last.frame.minX > app.frame.maxX - 1 || !last.isHittable, "badge row scrolls sideways")
        badges.swipeLeft()
        XCTAssertTrue(waitFor { last.isHittable }, "last badge after a sideways swipe")
    }

    func test5TextEditor() {
        let app = launch()
        let editor = scrollTo(app, "native.vocab.story")
        editor.tap()
        editor.typeText("one\ntwo")
        XCTAssertTrue(waitFor { self.el(app, "native.vocab.story.state").label == "story chars=7 lines=2" },
                      el(app, "native.vocab.story.state").label)
        shot("vocab-editor")
    }
}
