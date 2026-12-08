import XCTest

final class ButtonRoleTests: XCTestCase {
    func testCloseAndConfirm() throws {
        guard #available(iOS 26.0, *) else { throw XCTSkip("Button roles require iOS 26") }
        continueAfterFailure = false
        for kind in ["plain", "next"] {
            let app = XCUIApplication(bundleIdentifier: "com.next.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "roles"
            app.launch()
            XCTAssertTrue(app.staticTexts["No action"].waitForExistence(timeout: 20))
            for state in ["initial", "Close", "Confirm"] {
                if state != "initial" {
                    app.buttons["\(state) role"].tap()
                    XCTAssertTrue(app.staticTexts["\(state) action"].waitForExistence(timeout: 5))
                }
                let shot = XCTAttachment(screenshot: app.screenshot())
                shot.name = "\(kind)-roles-\(state)"
                shot.lifetime = .keepAlways
                add(shot)
            }
            app.terminate()
        }
    }
}
