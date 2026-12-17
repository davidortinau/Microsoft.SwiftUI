import XCTest

// G1 update scope inside containers (-SwiftUIScreen g1list/g1form/g1stack) and G3 identity
// (-SwiftUIScreen g3identity, g3selection). Bodies are "view/common/chain" per node key, as in Parity39Tests.
final class ScopeIdentityTests: XCTestCase {
    private func label(_ app: XCUIApplication, _ id: String) -> String { app.staticTexts[id].label }

    private func read(_ app: XCUIApplication) -> String {
        let before = label(app, "g.readout")
        app.buttons["g.read"].tap()
        let changed = NSPredicate { _, _ in self.label(app, "g.readout") != before }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: changed, evaluatedWith: nil)], timeout: 10), .completed)
        Thread.sleep(forTimeInterval: 1)
        return label(app, "g.readout")
    }

    private func body(_ readout: String, _ key: String) -> String? {
        readout.split(separator: " ").first { $0.hasPrefix(key + "=") }.map { String($0.dropFirst(key.count + 1)) }
    }

    // One leaf change in a keyed row: the changed row body is evaluated once, no sibling row or container is.
    @discardableResult
    private func leafScope(_ screen: String, containers: [String]) -> String {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", screen])
        XCTAssertTrue(app.staticTexts["g.readout"].waitForExistence(timeout: 15))
        XCTAssertTrue(app.staticTexts["g.row.b"].waitForExistence(timeout: 10))
        let first = read(app)
        print("MSUI_COUNTERS \(screen) mount+first \(first)")
        app.buttons["g.bump"].tap()
        XCTAssertTrue(app.staticTexts["row b 1"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1)
        let second = read(app)
        print("MSUI_COUNTERS \(screen) leaf \(second)")
        XCTAssertEqual(body(second, "g.row.b"), "1/0/0", second)
        for sibling in ["g.row.a", "g.row.c", "g.row.d", "g.bump", "g.read"] + containers {
            XCTAssertEqual(body(second, sibling), "0/0/0", "\(sibling): \(second)")
        }
        // The previous read's render changed the readout once.
        XCTAssertEqual(body(second, "g.readout"), "1/0/0", second)
        XCTAssertTrue(second.contains(" nodes=0 "), second)
        return second
    }

    func test1ListForEachLeafScope() {
        let second = leafScope("g1list", containers: ["g.root", "g.list"])
        XCTAssertTrue(second.contains(" structure=0 "), second)
    }

    func test2FormLeafScope() {
        let second = leafScope("g1form", containers: ["g.root", "g.form", "g.section"])
        XCTAssertTrue(second.contains(" structure=0 "), second)
    }

    func test3NavigationStackLeafScope() {
        let second = leafScope("g1stack", containers: ["g.root", "g.nav", "g.navbody"])
        // The reconciler sends the NavigationStack path on every render (one structure call per render;
        // the native side skips an unchanged path), so the two renders between reads send 2.
        XCTAssertTrue(second.contains(" structure=2 "), second)
    }

    private func hasFocus(_ element: XCUIElement) -> Bool {
        (element.value(forKey: "hasKeyboardFocus") as? Bool) ?? false
    }

    // Row-local state, text focus, and scroll position stay across a parent update and a keyed move.
    func test4IdentityAcrossParentUpdateAndKeyedMove() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "g3identity"])
        XCTAssertTrue(app.staticTexts["i.gen"].waitForExistence(timeout: 15))
        let inc = app.buttons["i.inc.20"]
        for _ in 0..<12 where !(inc.exists && inc.isHittable) {
            app.scrollViews.firstMatch.swipeUp(velocity: .slow)
        }
        XCTAssertTrue(inc.isHittable, "row 20 is not visible")
        inc.tap()
        inc.tap()
        XCTAssertTrue(app.staticTexts["20 count 2"].waitForExistence(timeout: 10))
        let field = app.textFields["i.field.20"]
        field.tap()
        field.typeText("abc")
        // The controlled value comes back from C# after each key, so wait for the last key.
        let typed = NSPredicate { _, _ in field.value as? String == "abc" }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: typed, evaluatedWith: nil)], timeout: 10), .completed,
                       "typed value is \(String(describing: field.value))")
        XCTAssertTrue(hasFocus(field), "field 20 has no focus after typing")
        Thread.sleep(forTimeInterval: 1)
        let row19 = app.staticTexts["i.count.19"]
        let y19 = row19.frame.minY
        let y20 = app.staticTexts["i.count.20"].frame.minY
        let y21 = app.staticTexts["i.count.21"].frame.minY
        print("MSUI_IDENTITY before y19=\(y19) y20=\(y20) y21=\(y21)")

        app.buttons["i.parent"].tap()
        XCTAssertTrue(app.staticTexts["gen 1"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1)
        print("MSUI_IDENTITY parent y19=\(row19.frame.minY) value=\(String(describing: field.value)) focus=\(hasFocus(field))")
        XCTAssertEqual(row19.frame.minY, y19, accuracy: 1, "scroll position changed after parent update")
        XCTAssertTrue(app.staticTexts["20 count 2"].exists, "row 20 count lost after parent update")
        XCTAssertEqual(field.value as? String, "abc", "row 20 draft lost after parent update")
        XCTAssertTrue(hasFocus(field), "field 20 lost focus after parent update")

        app.buttons["i.move"].tap()
        let moved = NSPredicate { _, _ in app.staticTexts["i.count.20"].frame.minY > y20 + 1 }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: moved, evaluatedWith: nil)], timeout: 10), .completed)
        Thread.sleep(forTimeInterval: 1)
        let after20 = app.staticTexts["i.count.20"].frame.minY
        let after21 = app.staticTexts["i.count.21"].frame.minY
        print("MSUI_IDENTITY move y19=\(row19.frame.minY) y20=\(after20) y21=\(after21) value=\(String(describing: field.value)) focus=\(hasFocus(field))")
        XCTAssertEqual(row19.frame.minY, y19, accuracy: 1, "scroll position changed after keyed move")
        XCTAssertEqual(after20, y21, accuracy: 1, "row 20 did not move to row 21's place")
        XCTAssertEqual(after21, y20, accuracy: 1, "row 21 did not move to row 20's place")
        XCTAssertTrue(app.staticTexts["20 count 2"].exists, "row 20 count lost after keyed move")
        XCTAssertTrue(app.staticTexts["21 count 0"].exists, "row 21 count changed after keyed move")
        XCTAssertEqual(field.value as? String, "abc", "row 20 draft lost after keyed move")
        XCTAssertTrue(hasFocus(field), "field 20 lost focus after keyed move")
    }

    // A selected List row stays selected (by key) across a parent update and a keyed move; the
    // scroll position stays. The selection is app-owned C# state shown with the .isSelected trait.
    func test5SelectionAcrossParentUpdateAndKeyedMove() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "g3selection"])
        XCTAssertTrue(app.staticTexts["s.gen"].waitForExistence(timeout: 15))
        let row20 = app.buttons["s.row.20"]
        let row21 = app.buttons["s.row.21"]
        let row19 = app.buttons["s.row.19"]
        let list = app.collectionViews.firstMatch.exists ? app.collectionViews.firstMatch : app.scrollViews.firstMatch
        for _ in 0..<12 where !(row21.exists && row21.isHittable && row19.exists && row19.isHittable) {
            list.swipeUp(velocity: .slow)
        }
        XCTAssertTrue(row20.isHittable, "row 20 is not visible")
        row20.tap()
        XCTAssertTrue(app.staticTexts["gen 0 selected 20"].waitForExistence(timeout: 10))
        let selected = NSPredicate { _, _ in row20.isSelected }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: selected, evaluatedWith: nil)], timeout: 10), .completed,
                       "row 20 is not selected after the tap")
        Thread.sleep(forTimeInterval: 1)
        let y19 = row19.frame.minY
        let y20 = row20.frame.minY
        let y21 = row21.frame.minY
        print("MSUI_SELECTION before y19=\(y19) y20=\(y20) y21=\(y21) sel20=\(row20.isSelected) sel21=\(row21.isSelected) label20=\(row20.label)")

        app.buttons["s.parent"].tap()
        XCTAssertTrue(app.staticTexts["gen 1 selected 20"].waitForExistence(timeout: 10))
        Thread.sleep(forTimeInterval: 1)
        print("MSUI_SELECTION parent y19=\(row19.frame.minY) sel20=\(row20.isSelected) sel21=\(row21.isSelected) label20=\(row20.label)")
        XCTAssertEqual(row19.frame.minY, y19, accuracy: 1, "scroll position changed after parent update")
        XCTAssertTrue(row20.isSelected, "row 20 lost selection after parent update")
        XCTAssertFalse(row21.isSelected, "row 21 is selected after parent update")
        XCTAssertEqual(row20.label, "row 20 ✓")

        app.buttons["s.move"].tap()
        let moved = NSPredicate { _, _ in row20.frame.minY > y20 + 1 }
        XCTAssertEqual(XCTWaiter.wait(for: [expectation(for: moved, evaluatedWith: nil)], timeout: 10), .completed)
        Thread.sleep(forTimeInterval: 1)
        let after20 = row20.frame.minY
        let after21 = row21.frame.minY
        print("MSUI_SELECTION move y19=\(row19.frame.minY) y20=\(after20) y21=\(after21) sel20=\(row20.isSelected) sel21=\(row21.isSelected) label20=\(row20.label) label21=\(row21.label)")
        XCTAssertEqual(row19.frame.minY, y19, accuracy: 1, "scroll position changed after keyed move")
        XCTAssertEqual(after20, y21, accuracy: 1, "row 20 did not move to row 21's place")
        XCTAssertEqual(after21, y20, accuracy: 1, "row 21 did not move to row 20's place")
        XCTAssertTrue(row20.isSelected, "row 20 lost selection after keyed move")
        XCTAssertFalse(row21.isSelected, "row 21 took the selection after keyed move")
        XCTAssertEqual(row20.label, "row 20 ✓")
        XCTAssertEqual(row21.label, "row 21")
        let selectedRows = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 's.row.' AND selected == true")).count
        XCTAssertEqual(selectedRows, 1, "more than one row is selected")
    }
}
