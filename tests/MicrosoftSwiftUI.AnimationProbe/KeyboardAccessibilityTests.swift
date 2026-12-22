import XCTest

final class KeyboardAccessibilityTests: XCTestCase {
    func testTrailingButtonNameStateAndAction() {
        continueAfterFailure = true
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "trailing"
            app.launch()
            guard app.textFields["input"].waitForExistence(timeout: 20) else {
                XCTFail("\(kind): missing input")
                app.terminate()
                continue
            }
            app.textFields["input"].tap()
            XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5))
            let button = app.buttons["done"]
            guard button.waitForExistence(timeout: 3) else {
                print("MEASURED \(kind) keyboard accessibility \(app.debugDescription)")
                XCTFail("\(kind): missing done identifier")
                app.terminate()
                continue
            }
            XCTAssertEqual(button.label, "Done")
            XCTAssertEqual(button.identifier, "done")
            XCTAssertTrue(button.isEnabled)
            button.tap()
            XCTAssertTrue(app.staticTexts["Closed 1"].waitForExistence(timeout: 5))
            expectation(for: NSPredicate(format: "count == 0"), evaluatedWith: app.keyboards)
            waitForExpectations(timeout: 5)
            app.terminate()
        }
    }
}
