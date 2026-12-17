import XCTest

final class GradientTests: XCTestCase {
    func testGradientShapeStyleConversion() {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "gradient"
            app.launch()
            XCTAssertTrue(app.buttons["Reverse gradient"].waitForExistence(timeout: 20))
            for state in ["initial", "reversed"] {
                if state == "reversed" { app.buttons["Reverse gradient"].tap() }
                Thread.sleep(forTimeInterval: 0.5)
                let shot = XCTAttachment(screenshot: app.screenshot())
                shot.name = "\(kind)-gradient-\(state)"
                shot.lifetime = .keepAlways
                add(shot)
            }
            app.terminate()
        }
    }
}
