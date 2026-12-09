import XCTest

final class BeansListTests: XCTestCase {
    let app = XCUIApplication(bundleIdentifier: beansBundleID)

    func testSortAddEditSaveRestartDelete() {
        continueAfterFailure = false
        app.terminate()
        app.launch()
        // A new install starts empty; seed the sample beans through the UI.
        let samples = app.buttons["beans.add-samples"]
        if samples.waitForExistence(timeout: 10) { samples.tap() }
        let sort = app.buttons["beans.sort"]
        XCTAssertTrue(sort.waitForExistence(timeout: 20), app.debugDescription)

        // Sort changes the order of the keyed rows.
        let ascending = rowNames()
        XCTAssertEqual(ascending, ascending.sorted { $0.localizedCaseInsensitiveCompare($1) == .orderedAscending })
        sort.tap()
        expectLabel(app.buttons["beans.sort"], "Sort: Z to A")
        let descending = rowNames()
        XCTAssertEqual(descending, ascending.reversed(), "descending=\(descending)")
        capture("01-sorted-descending")
        app.buttons["beans.sort"].tap()
        expectLabel(app.buttons["beans.sort"], "Sort: A to Z")
        XCTAssertEqual(rowNames(), ascending)

        // Add a bean: it is inserted between the existing keyed rows.
        let name = "Kenya Test \(Int(Date().timeIntervalSince1970) % 100000)"
        app.buttons["beans.add"].tap()
        let nameField = app.textFields["bean.name.input"]
        XCTAssertTrue(nameField.waitForExistence(timeout: 10), app.debugDescription)
        app.buttons["bean.save"].tap()
        expectLabel(app.staticTexts["bean.save.status"], "Bean name is required")
        nameField.tap()
        nameField.typeText(name + "\n")
        capture("02-new-bean-draft")
        app.buttons["bean.save"].tap()
        waitForList()
        let row = self.row(named: name)
        XCTAssertTrue(row.waitForExistence(timeout: 10), app.debugDescription)
        XCTAssertEqual(rowNames(), (ascending + [name]).sorted { $0.localizedCaseInsensitiveCompare($1) == .orderedAscending })
        capture("03-bean-added")

        // Open, edit, and save the new bean.
        row.tap()
        let roaster = app.textFields["bean.roaster.input"]
        XCTAssertTrue(roaster.waitForExistence(timeout: 10), app.debugDescription)
        XCTAssertEqual(app.textFields["bean.name.input"].value as? String, name)
        roaster.tap()
        roaster.typeText("Test Roaster\n")
        capture("04-edit-roaster")
        app.buttons["bean.save"].tap()
        waitForList()
        XCTAssertTrue(self.row(named: name).waitForExistence(timeout: 10))
        expectLabel(self.row(named: name), "\(name), TEST ROASTER")

        // Cold restart: the edit is read back from SQLite.
        app.terminate()
        app.launch()
        let restored = self.row(named: name)
        XCTAssertTrue(restored.waitForExistence(timeout: 20), app.debugDescription)
        expectLabel(restored, "\(name), TEST ROASTER")
        capture("05-after-cold-restart")

        // Delete the test bean: the other rows stay.
        restored.tap()
        let delete = app.buttons["bean.delete"]
        XCTAssertTrue(delete.waitForExistence(timeout: 10), app.debugDescription)
        delete.tap()
        waitForList()
        let gone = XCTNSPredicateExpectation(predicate: NSPredicate(format: "exists == false"), object: self.row(named: name))
        XCTAssertEqual(XCTWaiter.wait(for: [gone], timeout: 10), .completed)
        XCTAssertEqual(rowNames(), ascending)
        capture("06-bean-deleted")
    }

    // Wait until the detail page is gone and the list is back.
    private func waitForList() {
        let gone = XCTNSPredicateExpectation(predicate: NSPredicate(format: "exists == false"), object: app.buttons["bean.save"])
        XCTAssertEqual(XCTWaiter.wait(for: [gone], timeout: 10), .completed)
        XCTAssertTrue(app.buttons["beans.sort"].waitForExistence(timeout: 10))
        XCTAssertTrue(app.navigationBars["Beans"].waitForExistence(timeout: 10))
    }

    private func rowNames() -> [String] {
        let rows = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'beans.item.'")).allElementsBoundByIndex
        return rows.sorted { $0.frame.minY < $1.frame.minY }
            .map { String($0.label.split(separator: ",").first ?? "").trimmingCharacters(in: .whitespaces) }
    }

    private func row(named name: String) -> XCUIElement {
        app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'beans.item.' AND label BEGINSWITH %@", name)).firstMatch
    }

    private func expectLabel(_ element: XCUIElement, _ text: String) {
        let predicate = NSPredicate(format: "label == %@", text)
        XCTAssertEqual(XCTWaiter.wait(for: [XCTNSPredicateExpectation(predicate: predicate, object: element)], timeout: 10),
                       .completed, "\(element.label) != \(text)")
    }

    private func capture(_ name: String) {
        let shot = XCTAttachment(screenshot: app.screenshot())
        shot.name = name
        shot.lifetime = .keepAlways
        add(shot)
        print("BEANS_TEST \(name) rows=\(rowNames())")
    }
}
