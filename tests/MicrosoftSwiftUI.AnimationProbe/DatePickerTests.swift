import XCTest

final class DatePickerTests: XCTestCase {
    func testOffsetAndValidation() {
        continueAfterFailure = false
        let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.dotnet")
        app.launchEnvironment = ["GAP_MODE": "datechecks", "TZ": "Asia/Tokyo"]
        app.launch()
        XCTAssertTrue(app.staticTexts["rangeRejected=True"].waitForExistence(timeout: 20))
        for label in ["rawRangeRejected=True", "reverseRangeRejected=True", "nanRejected=True",
                      "infinityRejected=True", "day=10 offset=9"] {
            XCTAssertTrue(app.staticTexts[label].exists, label)
        }
        app.terminate()
    }
    func testStatefulRejection() { compare(silent: false) }
    func testSilentRejection() { compare(silent: true) }

    private func compare(silent: Bool) {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment = ["GAP_MODE": "date", "GAP_SILENT": silent ? "1" : "0"]
            app.launch()
            XCTAssertTrue(app.staticTexts["2026-12-08"].waitForExistence(timeout: 20))
            app.buttons.matching(NSPredicate(format: "label CONTAINS 'December 10'")).firstMatch.tap()
            XCTAssertTrue(app.staticTexts["2026-12-10"].waitForExistence(timeout: 5))
            app.buttons["Set December 12"].tap()
            XCTAssertTrue(app.staticTexts["2026-12-12"].waitForExistence(timeout: 5))
            app.buttons["Reject changes"].tap()
            app.buttons.matching(NSPredicate(format: "label CONTAINS 'December 15'")).firstMatch.tap()
            XCTAssertTrue(app.staticTexts["2026-12-12"].exists)
            let shot = XCTAttachment(screenshot: app.screenshot())
            shot.name = "\(kind)-date-\(silent ? "silent" : "stateful")"
            shot.lifetime = .keepAlways
            add(shot)
            app.terminate()
        }
    }
}
