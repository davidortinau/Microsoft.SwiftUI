import XCTest

final class RuntimeApiTests: XCTestCase {
    func testHoldAndShortTap() {
        continueAfterFailure = false
        for kind in ["plain", "next"] {
            let app = launch(kind, mode: "press")
            app.staticTexts["Hold here"].press(forDuration: 1)
            XCTAssertTrue(app.staticTexts["true,perform,false"].waitForExistence(timeout: 5))
            capture(app, name: "\(kind)-press-hold")
            app.terminate()
            app.launch()
            app.staticTexts["Hold here"].tap()
            XCTAssertTrue(app.staticTexts["true,false"].waitForExistence(timeout: 5))
            app.terminate()
        }
    }

    func testPresentationBackground() {
        continueAfterFailure = false
        for kind in ["plain", "next"] {
            let app = launch(kind, mode: "sheet")
            app.buttons["Show sheet"].tap()
            XCTAssertTrue(app.staticTexts["Sheet content"].waitForExistence(timeout: 5))
            capture(app, name: "\(kind)-sheet-red")
            app.buttons["Change color"].tap()
            capture(app, name: "\(kind)-sheet-blue")
            app.buttons["Close sheet"].tap()
            XCTAssertTrue(app.buttons["Show sheet"].waitForExistence(timeout: 5))
            expectation(for: NSPredicate(format: "exists == false"), evaluatedWith: app.staticTexts["Sheet content"])
            waitForExpectations(timeout: 5)
            app.terminate()
        }
    }

    func testAppOwnedTransition() {
        continueAfterFailure = false
        for kind in ["plain", "next"] {
            let app = launch(kind, mode: "transition")
            XCTAssertFalse(app.staticTexts["Toast"].exists)
            app.buttons["Toggle transition"].tap()
            XCTAssertTrue(app.staticTexts["Toast"].waitForExistence(timeout: 5))
            capture(app, name: "\(kind)-transition-shown")
            app.buttons["Toggle transition"].tap()
            expectation(for: NSPredicate(format: "exists == false"), evaluatedWith: app.staticTexts["Toast"])
            waitForExpectations(timeout: 5)
            app.terminate()
        }
    }

    private func launch(_ kind: String, mode: String) -> XCUIApplication {
        let app = XCUIApplication(bundleIdentifier: "com.next.gaps.\(kind)")
        app.launchEnvironment["GAP_MODE"] = mode
        app.launch()
        let title = mode == "press" ? "Hold here" : mode == "sheet" ? "Show sheet" : "Toggle transition"
        XCTAssertTrue(app.descendants(matching: .any).matching(identifier: title).firstMatch.waitForExistence(timeout: 20))
        return app
    }

    private func capture(_ app: XCUIApplication, name: String) {
        Thread.sleep(forTimeInterval: 0.5)
        let shot = XCTAttachment(screenshot: app.screenshot())
        shot.name = name
        shot.lifetime = .keepAlways
        add(shot)
    }
}
