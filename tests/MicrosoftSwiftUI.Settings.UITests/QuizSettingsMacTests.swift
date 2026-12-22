import XCTest

final class QuizSettingsMacTests: XCTestCase {
    private let bundle = "com.microsoft.microsoftswiftui.quizsettings.sample"
    private func log(_ s: String) { print("QUIZ_MAC \(s)") }
    private func element(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        app.descendants(matching: .any).matching(identifier: id).firstMatch
    }
    private func shot(_ app: XCUIApplication, _ name: String) {
        let a = XCTAttachment(screenshot: app.windows.firstMatch.screenshot())
        a.name = name; a.lifetime = .keepAlways; add(a)
    }
    private func summary(_ app: XCUIApplication) -> String {
        let s = element(app, "native.settings.quiz.summary")
        XCTAssertTrue(s.waitForExistence(timeout: 20))
        return (s.value as? String).flatMap { $0.isEmpty ? nil : $0 } ?? s.label
    }
    private func isOn(_ e: XCUIElement) -> Bool { "\(e.value ?? "")" == "1" }
    private func reveal(_ app: XCUIApplication, _ e: XCUIElement) {
        var tries = 0
        while !e.isHittable && tries < 8 { app.windows.firstMatch.scroll(byDeltaX: 0, deltaY: -300); tries += 1 }
    }

    func testMacEditSaveRelaunch() {
        let app = XCUIApplication(bundleIdentifier: bundle)
        app.launch()
        let before = summary(app)
        log("before=\(before)")
        shot(app, "mac-01-root")
        let start = Date()
        element(app, "native.settings.quiz.open").click()
        let mnemonics = element(app, "native.settings.quiz.mnemonics")
        XCTAssertTrue(mnemonics.waitForExistence(timeout: 10))
        log("open_ms=\(Int(Date().timeIntervalSince(start) * 1000))")
        XCTAssertTrue(element(app, "native.settings.quiz.voice").waitForExistence(timeout: 10))
        shot(app, "mac-02-form")
        let was = isOn(mnemonics)
        log("mnemonics_before=\(was) type=\(mnemonics.elementType.rawValue)")
        mnemonics.click()
        XCTAssertNotEqual(isOn(mnemonics), was, "toggle flipped")
        let save = element(app, "native.settings.quiz.save")
        reveal(app, save)
        save.click()
        let feedback = element(app, "native.settings.quiz.feedback")
        XCTAssertTrue(feedback.waitForExistence(timeout: 5))
        shot(app, "mac-03-saved")
        app.terminate()
        app.launch()
        let after = summary(app)
        log("after_relaunch=\(after)")
        XCTAssertTrue(after.contains(was ? "mnemonics off" : "mnemonics on"), after)
        shot(app, "mac-04-relaunched")
    }
}
