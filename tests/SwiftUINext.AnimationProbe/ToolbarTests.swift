import XCTest

final class ToolbarTests: XCTestCase {
    func testKeyboardToolbarSurvivesActions() throws {
        guard #available(iOS 26.0, *) else { throw XCTSkip("ToolbarSpacer requires iOS 26") }
        continueAfterFailure = false
        var frames: [CGRect] = []
        for kind in ["plain", "next"] {
            let app = XCUIApplication(bundleIdentifier: "com.next.gaps.\(kind)")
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
            // Next's keyboard accessory is drawn but absent from the XCTest tree.
            func tap(_ index: Int) {
                let rect = frames[index]
                app.coordinate(withNormalizedOffset: .zero)
                    .withOffset(CGVector(dx: rect.midX, dy: rect.midY)).tap()
            }
            func capture(_ state: String) {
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
            tap(2)
            expectation(for: NSPredicate(format: "count == 0"), evaluatedWith: app.keyboards)
            waitForExpectations(timeout: 5)
            app.terminate()
        }
    }
}
