import XCTest

// Attaches to an app that `dotnet watch` already launched. It never launches or
// terminates the app, so the Hot Reload session and the C# state stay alive.
final class HotReloadAttachTests: XCTestCase {
    let app = XCUIApplication(bundleIdentifier: beansBundleID)

    func testAttachCapture() {
        app.activate()
        XCTAssertTrue(app.buttons["beans.sort"].waitForExistence(timeout: 20), app.debugDescription)
        capture("capture")
    }

    func testAttachTapSort() {
        app.activate()
        let sort = app.buttons["beans.sort"]
        XCTAssertTrue(sort.waitForExistence(timeout: 20), app.debugDescription)
        let before = sort.label
        sort.tap()
        let changed = NSPredicate(format: "label != %@", before)
        XCTAssertEqual(XCTWaiter.wait(for: [XCTNSPredicateExpectation(predicate: changed, object: sort)], timeout: 10), .completed)
        capture("after-tap")
    }

    private func capture(_ name: String) {
        let rows = app.buttons.matching(NSPredicate(format: "identifier BEGINSWITH 'beans.item.'")).allElementsBoundByIndex
            .sorted { $0.frame.minY < $1.frame.minY }
            .map { String($0.label.split(separator: ",").first ?? "") }
        let shot = XCTAttachment(screenshot: app.screenshot())
        shot.name = name
        shot.lifetime = .keepAlways
        add(shot)
        print("HR_TEST \(name) sort=\(app.buttons["beans.sort"].label) rows=\(rows)")
    }
}
