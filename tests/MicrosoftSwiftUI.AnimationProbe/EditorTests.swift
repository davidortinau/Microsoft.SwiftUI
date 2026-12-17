import XCTest

final class EditorTests: XCTestCase {
    func testPlaceholderLabel() { compare(label: "") }
    func testExplicitLabel() { compare(label: "Notes") }

    private func compare(label: String) {
        continueAfterFailure = true
        for kind in ["plain", "dotnet"] {
            let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
            app.launchEnvironment = ["GAP_MODE": "editor", "EDITOR_LABEL": label]
            app.launch()
            let editor = app.textViews["editor"]
            XCTAssertTrue(editor.waitForExistence(timeout: 20))
            for state in ["empty", "filled", "cleared"] {
                if state == "filled" { app.buttons["Fill editor"].tap() }
                if state == "cleared" { app.buttons["Clear editor"].tap() }
                print("MEASURED \(kind) label=\(label) state=\(state) \(app.debugDescription)")
                XCTAssertEqual(app.textViews.matching(identifier: "editor").count, 1)
                XCTAssertEqual(app.staticTexts.matching(identifier: "editor").count, 0)
                XCTAssertEqual(editor.label, label.isEmpty ? "Write notes" : label)
                if state == "filled" { XCTAssertEqual(editor.value as? String, "Saved notes") }
                Thread.sleep(forTimeInterval: 0.5)
                let shot = XCTAttachment(screenshot: app.screenshot())
                shot.name = "\(kind)-editor-\(label.isEmpty ? "placeholder" : "explicit")-\(state)"
                shot.lifetime = .keepAlways
                add(shot)
            }
            editor.tap()
            editor.typeText("Typed")
            XCTAssertEqual(editor.value as? String, "Typed")
            XCTAssertEqual(app.textViews.matching(identifier: "editor").count, 1)
            XCTAssertEqual(app.staticTexts.matching(identifier: "editor").count, 0)
            XCTAssertEqual(editor.label, label.isEmpty ? "Write notes" : label)
            app.terminate()
        }
    }
}
