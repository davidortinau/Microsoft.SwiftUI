import XCTest

// G5 runtime contract: unknown kinds and unknown property values give a diagnostic and never trap.
// The g5diag screen (samples/MicrosoftSwiftUI.Settings/G5DiagnosticsScreen.cs) shows the C# "MSUI_" lines.
// test1 is the no-trap contract plus the diagnostic count. test2 and test3 assert a diagnostic
// for an unknown string value and for an out-of-range enum value.
final class G5DiagnosticsTests: XCTestCase {
    override func setUp() { continueAfterFailure = false }

    private func launch() -> XCUIApplication {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "g5diag"])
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
            // A modifier on a ComponentHost is applied to the component (2153b22), so it gives no
            // MSUI_MODIFIER_ERROR. Each render gives three MSUI_PROPERTY_ERROR lines: Picker.Style,
            // Tabs.Style and ListStyle. The constant Alignment 77 on g5.constant gives one line on the first
            // render only, although its changed Padding sends the chain again. The constant FontWeight 88 on
            // g5.font also gives one line, with its key, on the first render only. The summary is made before the
            // render, so it counts the earlier renders.
            let summary = app.staticTexts["g5.summary"].label
            print("MSUI_G5 bump=\(count) summary=\(summary)")
            XCTAssertEqual(summary, "modifier=0 render=0 errors=\(3 * count + 2)")
        }
        let text = lines(app)
        XCTAssertTrue(text.contains("MSUI_PROPERTY_ERROR key=g5.picker property=Picker.Style value=carousel error=Unknown"))
        XCTAssertTrue(text.contains("MSUI_PROPERTY_ERROR key=g5.tabs property=Tabs.Style value=carousel error=Unknown"))
        XCTAssertTrue(text.contains("MSUI_PROPERTY_ERROR key=g5.list property=ListStyle value=99 error=Unknown"))
        XCTAssertTrue(text.contains("MSUI_PROPERTY_ERROR key=g5.constant property=Alignment value=77 error=Unknown"))
        XCTAssertFalse(text.contains("MSUI_MODIFIER_ERROR"))
        XCTAssertEqual(text.components(separatedBy: "property=FontWeight").count - 1, 1)
        XCTAssertTrue(text.contains("MSUI_PROPERTY_ERROR key=g5.font property=FontWeight value=88 error=Unknown"))
        XCTAssertFalse(text.contains("key=(none)"))
        print("MSUI_G5 lines=\(lines(app))")
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = "dotnet-g5diag"; a.lifetime = .keepAlways; add(a)
    }

    func test2UnknownStringValueGivesDiagnostic() {
        let app = launch()
        bump(app, to: 1)
        // Tabs.Style "carousel" and Picker.Style "carousel" are not schema values.
        let text = lines(app)
        print("MSUI_G5 test2 lines=\(text)")
        XCTAssertTrue(text.contains("carousel"), "No C# diagnostic names the unknown Style value 'carousel'")
    }

    func test3OutOfRangeEnumGivesDiagnostic() {
        let app = launch()
        bump(app, to: 1)
        // .ListStyle((ListStyle)99) is not a defined ListStyle value.
        let text = lines(app)
        print("MSUI_G5 test3 lines=\(text)")
        XCTAssertTrue(text.contains("ListStyle"), "No C# diagnostic names the out-of-range ListStyle value 99")
    }
}
