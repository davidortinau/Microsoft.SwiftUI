import XCTest

final class ButtonRoleTests: XCTestCase {
    func testCustomStyleRoles() throws {
        guard #available(iOS 26.0, *) else { throw XCTSkip("Button roles require iOS 26") }
        continueAfterFailure = true
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "rolestyle"
            app.launch()
            XCTAssertTrue(app.staticTexts["No action"].waitForExistence(timeout: 20))
            for role in ["close", "confirm", ""] {
                let button = app.buttons[role.isEmpty ? "none" : role]
                let title = role.isEmpty ? "No role" : "\(role.capitalized) role"
                XCTAssertEqual(button.label, "\(title), role=\(role)", "Missing custom style role \(role)")
            }
            Thread.sleep(forTimeInterval: 0.5)
            Thread.sleep(forTimeInterval: 0.5)
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = "\(kind)-roles-style"
            shot.lifetime = .keepAlways
            add(shot)
            for name in ["Close", "Confirm"] {
                app.buttons[name.lowercased()].tap()
                XCTAssertTrue(app.staticTexts[name + " action"].waitForExistence(timeout: 5))
            }
            app.terminate()
        }
    }

    func testCloseAndConfirm() throws {
        guard #available(iOS 26.0, *) else { throw XCTSkip("Button roles require iOS 26") }
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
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
