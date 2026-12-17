import XCTest

final class ToolbarTests: XCTestCase {
    func testManagedValidation() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.dotnet")
        app.launchEnvironment["GAP_MODE"] = "apichecks"
        app.launch()
        XCTAssertTrue(app.staticTexts["invalid-button=ArgumentException"].waitForExistence(timeout: 20))
        for key in ["invalid-dialog", "invalid-toolbar", "null-toolbar-item"] {
            XCTAssertTrue(app.staticTexts["\(key)=ArgumentException"].exists, key)
        }
        XCTAssertTrue(app.staticTexts["null-role=ArgumentNullException"].exists)
        XCTAssertTrue(app.staticTexts["valid-roles=accepted"].exists)
        XCTAssertTrue(app.staticTexts["window-toolbar=PlatformNotSupportedException"].exists)
        let result: String
        if #available(iOS 26.0, *) { result = "accepted" }
        else { result = "PlatformNotSupportedException" }
        for key in ["close", "confirm", "toolbar-spacer"] {
            XCTAssertTrue(app.staticTexts["\(key)=\(result)"].exists, key)
        }
        app.terminate()
    }

    func testTrailingCloseButton() {
        continueAfterFailure = false
        var closeFrame = CGRect.zero
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "trailing"
            app.launch()
            XCTAssertTrue(app.textFields["input"].waitForExistence(timeout: 20))
            app.textFields["input"].tap()
            XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5))
            for state in ["focus", "after"] {
                if state == "after" {
                    app.buttons["Rerender"].tap()
                    XCTAssertTrue(app.staticTexts["Count 1"].waitForExistence(timeout: 5))
                    XCTAssertTrue(app.keyboards.firstMatch.exists)
                }
                Thread.sleep(forTimeInterval: 0.5)
                let shot = XCTAttachment(screenshot: app.screenshot())
                shot.name = "\(kind)-trailing-\(state)"
                shot.lifetime = .keepAlways
                add(shot)
            }
            print("MEASURED \(kind) trailing \(app.debugDescription)")
            if kind == "plain" {
                closeFrame = app.buttons["Done"].frame
                XCTAssertGreaterThan(closeFrame.midX, app.frame.width * 0.8)
            }
            app.coordinate(withNormalizedOffset: .zero)
                .withOffset(CGVector(dx: closeFrame.midX, dy: closeFrame.midY)).tap()
            expectation(for: NSPredicate(format: "count == 0"), evaluatedWith: app.keyboards)
            waitForExpectations(timeout: 5)
            XCTAssertTrue(app.staticTexts["Closed 1"].exists)
            app.terminate()
        }
    }

    func testKeyboardToolbarSurvivesActions() throws {
        guard #available(iOS 26.0, *) else { throw XCTSkip("ToolbarSpacer requires iOS 26") }
        continueAfterFailure = false
        var frames: [CGRect] = []
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "toolbar"
            app.launch()
            XCTAssertTrue(app.textFields["input"].waitForExistence(timeout: 20))
            app.textFields["input"].tap()
            XCTAssertTrue(app.keyboards.firstMatch.waitForExistence(timeout: 5))
            if kind == "plain" {
                let buttons = ["Left", "Right", "Done"].map { app.buttons[$0] }
                XCTAssertTrue(buttons.allSatisfy(\.exists))
                frames = buttons.map(\.frame)
            }
            // Microsoft.SwiftUI's keyboard accessory is drawn but absent from the XCTest tree.
            func tap(_ index: Int) {
                let rect = frames[index]
                app.coordinate(withNormalizedOffset: .zero)
                    .withOffset(CGVector(dx: rect.midX, dy: rect.midY)).tap()
            }
            func capture(_ state: String) {
                Thread.sleep(forTimeInterval: 0.5)
                let shot = XCTAttachment(screenshot: app.screenshot())
                shot.name = "\(kind)-toolbar-\(state)"
                shot.lifetime = .keepAlways
                add(shot)
            }
            capture("focus")
            tap(0)
            XCTAssertTrue(app.staticTexts["left"].waitForExistence(timeout: 5))
            capture("after")
            tap(1)
            XCTAssertTrue(app.staticTexts["left,right"].waitForExistence(timeout: 5))
            capture("right")
            tap(2)
            expectation(for: NSPredicate(format: "count == 0"), evaluatedWith: app.keyboards)
            waitForExpectations(timeout: 5)
            capture("done")
            app.terminate()
        }
    }
}
