import XCTest

final class HitTestingTests: XCTestCase {
    func testAllowsHitTestingFalsePassesTapAndDrag() {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment["GAP_MODE"] = "hit"
            app.launch()
            let state = app.staticTexts["a=0 b=0 c=0 d=0"]
            XCTAssertTrue(state.waitForExistence(timeout: 20), "\(kind): probe did not start")
            for id in ["coverA", "coverB"] {
                app.staticTexts[id].tap()
            }
            // The covers sit over the sliders; drag at slider points so the touch starts under a cover.
            for index in 0..<2 {
                let slider = app.sliders.element(boundBy: index)
                let start = slider.coordinate(withNormalizedOffset: CGVector(dx: 0.06, dy: 0.5))
                let end = slider.coordinate(withNormalizedOffset: CGVector(dx: 0.98, dy: 0.5))
                start.press(forDuration: 0.5, thenDragTo: end, withVelocity: .slow, thenHoldForDuration: 0.3)
            }
            let result = app.staticTexts["a=1 b=0 c=1 d=0"]
            let ok = result.waitForExistence(timeout: 5)
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = "\(kind)-hit"
            shot.lifetime = .keepAlways
            add(shot)
            let label = app.staticTexts.matching(NSPredicate(format: "label BEGINSWITH 'a='")).firstMatch.label
            print("HITRESULT \(kind): \(label)")
            XCTAssertTrue(ok, "\(kind): expected a=1 b=0 c=1 d=0, got \(label)")
            app.terminate()
        }
    }
}
