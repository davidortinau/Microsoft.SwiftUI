import XCTest

// The .10 SentenceStudio parity items in the -SwiftUIScreen p10 sample.
final class Parity10Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p10"])
        XCTAssertTrue(el(app, "native.p10.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    func test1PlainListSwipeAndToast() {
        let app = launch()
        let status = el(app, "native.p10.status")
        let picker = el(app, "native.p10.mode")
        XCTAssertTrue(picker.waitForExistence(timeout: 5))
        let row = el(app, "native.p10.pair.p2")
        XCTAssertTrue(row.waitForExistence(timeout: 5))
        // R8-6: the Toast key does not replace the identifier of the page that it wraps.
        XCTAssertTrue(el(app, "native.p10.form").exists, "wrapped page keeps its identifier")
        XCTAssertFalse(el(app, "native.p10.toast").exists, "no element has the toast container key")
        // A plain list: the row starts at the screen edge, not in an inset card.
        XCTAssertLessThan(row.frame.minX, 4, "plain row frame \(row.frame)")
        shot("p10-plain-list")
        row.swipeLeft()
        let delete = el(app, "native.p10.pair.p2.delete")
        XCTAssertTrue(delete.waitForExistence(timeout: 5), "swipe id {id}.delete")
        XCTAssertEqual(delete.label, "Delete 달 vs 딸")
        shot("p10-swipe-circle")
        delete.tap()
        XCTAssertTrue(waitFor { status.label.contains("swipe:p2:delete") && status.label.contains("count=2") }, status.label)
        let toast = el(app, "native.p10.toast.toast")
        XCTAssertTrue(toast.waitForExistence(timeout: 3), "toast shows")
        let close = el(app, "native.p10.toast.close")
        XCTAssertTrue(close.exists, "close button")
        XCTAssertEqual(close.label, "Close")
        // The inset toast moves the content down: it does not cover the picker.
        XCTAssertTrue(waitFor { picker.frame.minY >= toast.frame.maxY - 1 }, "toast \(toast.frame) picker \(picker.frame)")
        shot("p10-toast-inset")
        close.tap()
        XCTAssertTrue(waitFor { status.label.contains("toast:tap") }, status.label)
        XCTAssertTrue(waitFor { !toast.exists })
    }

    func test2SearchStaysAtBottomAndKeepsNavBar() {
        let app = launch()
        let search = app.searchFields.firstMatch
        XCTAssertTrue(search.waitForExistence(timeout: 5))
        // At rest the tab bar covers most of the bottom search field (also in the released app):
        // tap its visible leading part.
        search.coordinate(withNormalizedOffset: CGVector(dx: 0.08, dy: 0.5)).tap()
        XCTAssertTrue(waitFor { (search.value(forKey: "hasKeyboardFocus") as? Bool) == true }, "search focused")
        search.typeText("달")
        let status = el(app, "native.p10.status")
        XCTAssertTrue(waitFor { status.label.contains("count=1") }, status.label)
        let nav = app.navigationBars.firstMatch
        XCTAssertTrue(nav.exists && nav.frame.height > 0, "navigation bar stays")
        XCTAssertTrue(app.staticTexts["Minimal Pairs"].exists, "title stays")
        XCTAssertGreaterThan(search.frame.minY, app.frame.midY, "search field at the bottom: \(search.frame)")
        shot("p10-search-bottom")
    }

    func test3ReturnDismissesAndEditorStaysAboveKeyboard() {
        let app = launch()
        SwiftUIShell.selectTab(app, "Account")
        let name = el(app, "native.p10.name")
        XCTAssertTrue(name.waitForExistence(timeout: 5))
        name.tap()
        XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5))
        print("P10_KB_NAME \(app.keyboards.firstMatch.frame)")
        name.typeText("Ana\n")
        let status = el(app, "native.p10.account.status")
        XCTAssertTrue(waitFor { status.label.contains("submit:name") }, status.label)
        XCTAssertTrue(waitFor(3) { !app.keyboards.firstMatch.exists }, "one Return dismisses the keyboard")

        let editor = el(app, "native.p10.story")
        var swipes = 0
        while !editor.isHittable && swipes < 6 { app.swipeUp(velocity: .slow); swipes += 1 }
        // Move the editor low on screen, where the keyboard will cover it.
        let top = app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.3))
        top.press(forDuration: 0.1, thenDragTo: top.withOffset(CGVector(dx: 0, dy: max(0, 680 - editor.frame.minY))))
        print("P10_EDITOR_START \(editor.frame)")
        XCTAssertGreaterThan(editor.frame.maxY, 600, "the editor starts where the keyboard will be")
        XCTAssertEqual(editor.label, "Mnemonic story", "own label, not a placeholder")
        XCTAssertEqual(editor.elementType, .textView, "the editor stays an editable text view")
        editor.tap()
        let keyboard = app.keyboards.firstMatch
        XCTAssertTrue(keyboard.waitForExistence(timeout: 5))
        print("P10_KB_EDITOR_TAP \(keyboard.frame) editor \(editor.frame) value \(String(describing: editor.value))")
        // typeText sends hardware key events, and iOS then hides the software keyboard.
        // Tap the software keys so the keyboard stays on screen, as for a user.
        for key in ["o", "n", "e", "\n", "t", "w", "o", "\n", "x"] {
            let button = key == "\n" ? keyboard.buttons["return"]
                : (keyboard.keys[key].exists ? keyboard.keys[key] : keyboard.keys[key.uppercased()])
            XCTAssertTrue(button.waitForExistence(timeout: 3), "key \(key.debugDescription)")
            button.tap()
        }
        XCTAssertTrue(waitFor { (editor.value as? String)?.lowercased().contains("one\ntwo\nx") == true },
                      String(describing: editor.value))
        print("P10_KEYBOARD \(keyboard.frame) window \(app.frame) editor \(editor.frame)")
        XCTAssertLessThan(keyboard.frame.minY, app.frame.maxY - 200, "a software keyboard is on screen")
        XCTAssertTrue(waitFor(3) { editor.frame.maxY <= keyboard.frame.minY + 1 },
                      "editor \(editor.frame) above keyboard \(keyboard.frame)")
        shot("p10-editor-keyboard")
    }

    func test4RowInsetsSpacingAndAlignment() {
        let app = launch()
        let text = el(app, "native.p10.pair.text.p1")
        XCTAssertTrue(text.waitForExistence(timeout: 5))
        // RowInsetLeading = 32: the row content starts at 32, not at the system 16/20.
        XCTAssertEqual(text.frame.minX, 32, accuracy: 2, "row text \(text.frame)")
        let status = el(app, "native.p10.status")
        let first = el(app, "native.p10.pair.p1")
        let gap = first.frame.minY - status.frame.maxY
        print("P10_INSETS text=\(text.frame) status=\(status.frame) row=\(first.frame) gap=\(gap)")
        XCTAssertLessThan(gap, 30, "SectionSpacing = 4 keeps the sections close")
        shot("p10-row-insets")
        SwiftUIShell.selectTab(app, "Account")
        let name = el(app, "native.p10.name")
        XCTAssertTrue(name.waitForExistence(timeout: 5))
        shot("p10-trailing-fields")
    }

    func test5ReadingScrollToUnderlineDoubleTap() {
        let app = launch()
        SwiftUIShell.selectTab(app, "Reading")
        let status = el(app, "native.p10.reading.status")
        XCTAssertTrue(status.waitForExistence(timeout: 5))
        XCTAssertTrue(el(app, "native.p10.reading.divider").exists, "divider")
        let p30 = el(app, "native.p10.reading.p30")
        let screen = app.windows.firstMatch.frame
        XCTAssertFalse(p30.exists && p30.isHittable, "p30 starts off screen \(p30.frame)")
        shot("p10-reading-top")
        // A double tap on the underlined word runs the double-tap action, not the tap action.
        let word = el(app, "native.p10.reading.word")
        word.doubleTap()
        XCTAssertTrue(waitFor { status.label.contains("word=사과") }, status.label)
        el(app, "native.p10.reading.jump").tap()
        XCTAssertTrue(waitFor { p30.exists && p30.isHittable }, "p30 after jump \(p30.frame)")
        // Anchor center: the target paragraph is near the middle of the screen.
        XCTAssertEqual(p30.frame.midY, screen.midY, accuracy: 120, "center anchor \(p30.frame) screen \(screen)")
        shot("p10-reading-jumped")
        let top = el(app, "native.p10.reading.top")
        XCTAssertTrue(waitFor { top.isHittable } || { app.swipeUp(); return top.waitForExistence(timeout: 3) }())
        top.tap()
        XCTAssertTrue(waitFor { status.isHittable && status.frame.minY > 0 }, "back to top \(status.frame)")
        print("P10_READING status=\(status.label)")
    }

    func test6PushedPageTabBarSpinnerShapeAndKeyboard() {
        let app = launch()
        SwiftUIShell.selectTab(app, "Reading")
        let open = el(app, "native.p10.reading.open")
        XCTAssertTrue(open.waitForExistence(timeout: 5))
        let library = app.tabBars.buttons["Library"].firstMatch
        XCTAssertTrue(library.isHittable, "tab bar before the push")
        open.tap()
        let status = el(app, "native.p10.detail.status")
        XCTAssertTrue(status.waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { !(library.exists && library.isHittable) }, "TabBarHidden hides the tab bar")
        // A Progress with no title has no empty label line: the spinner is centered on the row text.
        let spinner = el(app, "native.p10.detail.spinner")
        let grading = el(app, "native.p10.detail.grade.text")
        XCTAssertTrue(spinner.waitForExistence(timeout: 3))
        print("P10_SPINNER spinner=\(spinner.frame) text=\(grading.frame)")
        XCTAssertEqual(spinner.frame.midY, grading.frame.midY, accuracy: 2, "spinner \(spinner.frame) text \(grading.frame)")
        XCTAssertLessThan(spinner.frame.height, 30, "no empty label line under the spinner")
        XCTAssertTrue(el(app, "native.p10.detail.photo").exists)
        shot("p10-detail-spinner-photo")

        // A tap on text outside the field keeps the keyboard, as in plain SwiftUI (PLAIN_KB).
        let answer = el(app, "native.p10.detail.answer")
        answer.tap()
        let keyboard = app.keyboards.firstMatch
        XCTAssertTrue(keyboard.waitForExistence(timeout: 5))
        el(app, "native.p10.detail.line.2").tap()
        Thread.sleep(forTimeInterval: 1)
        print("P10_KB_OUTSIDE keyboard=\(keyboard.exists)")
        XCTAssertTrue(keyboard.exists, "no added recognizer: a tap outside the field keeps the keyboard")
        // Return runs Submitted (the source grades on Return).
        for key in ["h", "i", "\n"] {
            let button = key == "\n" ? keyboard.buttons["return"]
                : (keyboard.keys[key].exists ? keyboard.keys[key] : keyboard.keys[key.uppercased()])
            XCTAssertTrue(button.waitForExistence(timeout: 3), "key \(key.debugDescription)")
            button.tap()
        }
        XCTAssertTrue(waitFor { status.label.lowercased().contains("grade:hi") }, status.label)
        XCTAssertTrue(waitFor(3) { !keyboard.exists })

        // Back restores the tab bar.
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(open.waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { library.exists && library.isHittable }, "the tab bar returns after Back")
        shot("p10-detail-back-tabbar")
        // A second push and pop keeps the same result.
        open.tap()
        XCTAssertTrue(status.waitForExistence(timeout: 5))
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(waitFor { library.exists && library.isHittable }, "the tab bar returns after a second Back")
    }

    private func tab(_ app: XCUIApplication, _ title: String) -> XCUIElement { app.tabBars.buttons[title].firstMatch }

    private func minimize(_ app: XCUIApplication) -> Bool {
        let collapsed = tab(app, "Reading")
        for _ in 0..<3 {
            let start = app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.7))
            start.press(forDuration: 0.05, thenDragTo: app.coordinate(withNormalizedOffset: CGVector(dx: 0.5, dy: 0.35)))
            if waitFor(2, { (collapsed.value as? String ?? "").contains("Collapsed") }) { return true }
        }
        return false
    }

    // .8 bug: a tab tap can miss when the tab bar is minimized. Shell as in SentenceStudio
    // (tabBarOnly, controlled selection, three tabs, minimize on scroll down). StylingTests.test7 covers a search-role tab.
    func test7MinimizedTabBarTaps() {
        let app = launch()
        SwiftUIShell.selectTab(app, "Reading")
        XCTAssertTrue(el(app, "native.p10.reading.status").waitForExistence(timeout: 5))
        let library = tab(app, "Library")
        let libraryPoint = library.frame
        print("P10_TABS expanded library=\(libraryPoint) reading=\(tab(app, "Reading").frame)")
        XCTAssertTrue(minimize(app), "the bar minimizes on scroll down")
        print("P10_TABS minimized reading=\(tab(app, "Reading").frame) library.exists=\(library.exists)")
        shot("p10-tabs-minimized")

        // A tap where Library was before the bar minimized.
        app.coordinate(withNormalizedOffset: .zero)
            .withOffset(CGVector(dx: libraryPoint.midX, dy: libraryPoint.midY)).tap()
        RunLoop.current.run(until: Date().addingTimeInterval(1))
        let pairsShown = library.exists && library.isSelected
        print("P10_TABS old-position tap: library selected=\(pairsShown) library.exists=\(library.exists) expanded=\(library.exists && library.isHittable)")
        shot("p10-tabs-old-position-tap")
        if !pairsShown {
            // Expand, then one tap on Library selects it.
            SwiftUIShell.selectTab(app, "Library")
        }
        XCTAssertTrue(waitFor { library.isSelected }, "Library is selected")

        // Back to Reading from the expanded bar: one tap selects it.
        SwiftUIShell.selectTab(app, "Reading")
        XCTAssertTrue(waitFor { tab(app, "Reading").isSelected }, "Reading is selected")

        // Minimize again, and tap the collapsed button: it expands the bar, and the next tap selects.
        XCTAssertTrue(minimize(app))
        let collapsed = app.tabBars.buttons.matching(NSPredicate(format: "value CONTAINS 'Collapsed'")).firstMatch
        collapsed.tap()
        XCTAssertTrue(waitFor { library.exists && library.isHittable }, "one tap on the collapsed button expands the bar")
        shot("p10-tabs-expanded-after-tap")
        library.tap()
        XCTAssertTrue(waitFor { library.isSelected }, "one tap after expand selects Library")
    }

    // SentenceStudio pushes activity pages through ComponentHost with TabBarHidden. Back must show
    // the bar again, also when the bar was minimized before the push.
    func test8HostedPageTabBarAfterBack() {
        let app = launch()
        SwiftUIShell.selectTab(app, "Reading")
        let hosted = el(app, "native.p10.reading.hosted")
        XCTAssertTrue(hosted.waitForExistence(timeout: 5))
        let library = tab(app, "Library")
        for round in 1...2 {
            hosted.tap()
            XCTAssertTrue(el(app, "native.p10.hosted.line.1").waitForExistence(timeout: 5))
            XCTAssertTrue(waitFor { !(library.exists && library.isHittable) && !tab(app, "Reading").exists }, "TabBarHidden in a ComponentHost hides the bar (\(round))")
            app.navigationBars.buttons.element(boundBy: 0).tap()
            XCTAssertTrue(hosted.waitForExistence(timeout: 5))
            XCTAssertTrue(waitFor { library.exists && library.isHittable }, "the bar returns after Back (\(round))")
        }
        // Minimized before the push: scroll down to the bottom button, so the bar stays collapsed.
        XCTAssertTrue(minimize(app))
        let bottom = el(app, "native.p10.reading.hostedBottom")
        for _ in 0..<6 where !(bottom.exists && bottom.isHittable) { app.swipeUp() }
        XCTAssertTrue(waitFor { bottom.exists && bottom.isHittable })
        let reading = tab(app, "Reading")
        XCTAssertTrue((reading.value as? String ?? "").contains("Collapsed"), "the bar is collapsed before the push")
        shot("p10-hosted-before-push-collapsed")
        bottom.tap()
        XCTAssertTrue(el(app, "native.p10.hosted.line.1").waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { !reading.exists }, "TabBarHidden hides the collapsed bar")
        app.navigationBars.buttons.element(boundBy: 0).tap()
        XCTAssertTrue(bottom.waitForExistence(timeout: 5))
        XCTAssertTrue(waitFor { reading.exists && reading.isHittable }, "the bar returns after Back from a minimized start")
        print("P10_TABS after Back from minimized: value=\(reading.value as? String ?? "")")
        shot("p10-hosted-back-tabbar")
    }
}
