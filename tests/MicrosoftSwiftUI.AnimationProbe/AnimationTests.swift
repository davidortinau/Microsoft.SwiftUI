import XCTest

final class AnimationTests: XCTestCase {
    func testCoalescedEqualValueJumps() {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launch()
            XCTAssertTrue(app.buttons["Coalesce 2 to 3 to 2"].waitForExistence(timeout: 20))
            app.buttons["Coalesce 2 to 3 to 2"].tap()
            for frame in 0..<18 {
                let shot = XCTAttachment(screenshot: XCUIScreen.main.screenshot())
                shot.name = "\(kind)-coalescing-\(frame)"
                shot.lifetime = .keepAlways
                add(shot)
                Thread.sleep(forTimeInterval: 0.4)
            }
            app.terminate()
        }
    }
}
