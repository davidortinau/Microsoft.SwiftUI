import XCTest

// review-111418f L1: .accessibilityHidden(true) must remove the view from VoiceOver. The XCUITest tree
// lists hidden SwiftUI views even in plain SwiftUI, so the app walks its window with the VoiceOver
// rules and shows the spoken labels in "ax.walk". The 1cfd981 form
// .accessibilityHidden(model.accessibilityHidden) did not hide t3 or the hidden Symbol (measured, 14cff7ba).
final class Parity43Tests: XCTestCase {
    override func setUp() { continueAfterFailure = false }

    func test1HiddenViewsAreNotSpoken() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p43"])
        let run = app.buttons["ax.run"]
        XCTAssertTrue(run.waitForExistence(timeout: 30))
        func walk() -> [String] {
            run.tap()
            let result = app.staticTexts["ax.walk"]
            XCTAssertTrue(result.waitForExistence(timeout: 5))
            let label = result.label
            print("MSUI_AX \(label)")
            return label.dropFirst("walk:".count).components(separatedBy: "|")
        }
        var spoken = walk()
        XCTAssertTrue(spoken.contains("t5"), "\(spoken)")
        XCTAssertTrue(spoken.contains("t9"), "\(spoken)")
        XCTAssertFalse(spoken.contains("t3"), "\(spoken)")
        XCTAssertEqual(spoken.filter { $0 == "Selected" }.count, 1, "\(spoken)")
        // A value change hides the view, and the next change shows it again.
        app.buttons["ax.toggle"].tap()
        spoken = walk()
        XCTAssertFalse(spoken.contains("t9"), "\(spoken)")
        app.buttons["ax.toggle"].tap()
        spoken = walk()
        XCTAssertTrue(spoken.contains("t9"), "\(spoken)")
    }
}
