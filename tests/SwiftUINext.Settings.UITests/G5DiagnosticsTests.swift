import XCTest

// G5 runtime contract: unknown kinds and unknown property values give a diagnostic and never trap.
// The g5diag screen (samples/SwiftUINext.Settings/G5DiagnosticsScreen.cs) shows the C# "NEXT_" lines.
// test1 is the no-trap contract plus the diagnostics that exist. test2 and test3 assert a diagnostic
// for an unknown property value; a failure there is a measured finding, not a test defect.
final class G5DiagnosticsTests: XCTestCase {
    override func setUp() { continueAfterFailure = false }

    private func launch() -> XCUIApplication {
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "g5diag"])
        XCTAssertTrue(app.staticTexts["g5.bumps"].waitForExistence(timeout: 15))
        return app
    }

    private func bump(_ app: XCUIApplication, to count: Int) {
        app.buttons["g5.bump"].tap()
        XCTAssertTrue(app.staticTexts["bumps=\(count)"].waitForExistence(timeout: 5))
        XCTAssertEqual(app.state, .runningForeground)
    }

    private func lines(_ app: XCUIApplication) -> String { app.staticTexts["g5.lines"].label }

    func test1UnknownKindAndValuesDoNotTrap() {
        let app = launch()
        XCTAssertEqual(app.state, .runningForeground)
        // Unregistered kind: the Swift side shows a placeholder view with the kind name.
        XCTAssertEqual(app.staticTexts["g5.unknownkind"].label, "Unregistered extension kind: g5.unknown.a")
        // The views with unknown values still render.
        XCTAssertTrue(app.staticTexts["g5.list.row"].exists)
        XCTAssertTrue(app.staticTexts["g5.tab.text"].exists)
        XCTAssertTrue(app.staticTexts["g5.child"].exists)
        for count in 1...3 {
            bump(app, to: count)
            // The placeholder follows the changed kind.
            XCTAssertEqual(app.staticTexts["g5.unknownkind"].label,
                           "Unregistered extension kind: g5.unknown.\(count % 2 == 0 ? "a" : "b")")
            // A modifier on a ComponentHost gives NEXT_MODIFIER_ERROR on mount and on each changed argument.
            let summary = app.staticTexts["g5.summary"].label
            print("NEXT_G5 bump=\(count) summary=\(summary)")
            XCTAssertEqual(summary, "modifier=\(count) render=0 errors=\(count)")
        }
        XCTAssertTrue(lines(app).contains("NEXT_MODIFIER_ERROR key=g5.host error=Unsupported"))
        print("NEXT_G5 lines=\(lines(app))")
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = "next-g5diag"; a.lifetime = .keepAlways; add(a)
    }

    func test2UnknownStringValueGivesDiagnostic() {
        let app = launch()
        bump(app, to: 1)
        // Tabs.Style "carousel" and Picker.Style "carousel" are not schema values.
        let text = lines(app)
        print("NEXT_G5 test2 lines=\(text)")
        XCTAssertTrue(text.contains("carousel"), "No C# diagnostic names the unknown Style value 'carousel'")
    }

    func test3OutOfRangeEnumGivesDiagnostic() {
        let app = launch()
        bump(app, to: 1)
        // .ListStyle((ListStyle)99) is not a defined ListStyle value.
        let text = lines(app)
        print("NEXT_G5 test3 lines=\(text)")
        XCTAssertTrue(text.contains("ListStyle"), "No C# diagnostic names the out-of-range ListStyle value 99")
    }
}
