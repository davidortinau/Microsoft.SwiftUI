import XCTest

// Voice & Quiz journey on Microsoft.SwiftUI: edit -> save -> back -> cold relaunch -> reopen -> values kept.
final class QuizSettingsTests: XCTestCase {
    private func log(_ s: String) { print("QUIZ_TEST \(s)") }

    private func element(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        app.descendants(matching: .any).matching(identifier: id).firstMatch
    }

    private func toggle(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        app.switches.matching(identifier: id).firstMatch
    }

    private func isOn(_ e: XCUIElement) -> Bool { (e.value as? String) == "1" }

    private func set(_ app: XCUIApplication, _ id: String, _ on: Bool) {
        let s = toggle(app, id)
        scrollTo(app, s)
        XCTAssertTrue(s.waitForExistence(timeout: 5), id)
        if isOn(s) != on { s.switches.firstMatch.exists ? s.switches.firstMatch.tap() : s.tap() }
        let deadline = Date().addingTimeInterval(3)
        while isOn(s) != on && Date() < deadline { RunLoop.current.run(until: Date().addingTimeInterval(0.1)) }
        XCTAssertEqual(isOn(s), on, "\(id) should be \(on)")
    }

    private func scrollTo(_ app: XCUIApplication, _ e: XCUIElement) {
        var tries = 0
        while (!e.exists || !e.isHittable) && tries < 6 { app.swipeUp(); tries += 1 }
    }

    private func open(_ app: XCUIApplication) {
        let row = element(app, "native.settings.quiz.open")
        XCTAssertTrue(row.waitForExistence(timeout: 20))
        let start = Date()
        row.tap()
        XCTAssertTrue(element(app, "native.settings.quiz.voice-language").waitForExistence(timeout: 10))
        log("open_ms=\(Int(Date().timeIntervalSince(start) * 1000))")
        XCTAssertTrue(element(app, "native.settings.quiz.voice").waitForExistence(timeout: 10), "voices loaded")
    }

    // Slice 1: Voice & Quiz is in the Settings tab, after sign-in.
    private func launch() -> XCUIApplication {
        let app = SwiftUIShell.launch(signedOut: false)
        SwiftUIShell.openSettings(app)
        return app
    }

    private func summary(_ app: XCUIApplication) -> String {
        let s = app.staticTexts.matching(identifier: "native.settings.quiz.summary").firstMatch
        XCTAssertTrue(s.waitForExistence(timeout: 10))
        return s.label
    }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    func testEditSaveRelaunchKeepsValues() {
        let app = launch()
        log("before=\(summary(app))")
        open(app)
        shot("01-form-open")

        // Direction segmented picker.
        let mixed = element(app, "native.settings.quiz.direction").buttons["Mixed"]
        XCTAssertTrue(mixed.waitForExistence(timeout: 5))
        mixed.tap()
        XCTAssertTrue(mixed.isSelected, "Mixed selected")

        // Flip the toggles to known values that differ from the defaults.
        set(app, "native.settings.quiz.autoplay", false)
        set(app, "native.settings.quiz.mnemonics", false)
        set(app, "native.settings.quiz.audio", true)
        set(app, "native.settings.quiz.photo", true)

        // Slider: C# snaps to 0.5 steps and writes the label.
        let slider = app.sliders.matching(identifier: "native.settings.quiz.duration").firstMatch
        scrollTo(app, slider)
        XCTAssertTrue(slider.waitForExistence(timeout: 5))
        slider.adjust(toNormalizedSliderPosition: 0.8)
        let label = app.staticTexts.matching(identifier: "native.settings.quiz.duration.label").firstMatch
        let durationText = label.label
        log("duration=\(durationText)")
        XCTAssertTrue(durationText.hasPrefix("Auto-Advance Duration: "))
        let seconds = Double(durationText.replacingOccurrences(of: "Auto-Advance Duration: ", with: "").replacingOccurrences(of: " s", with: "")) ?? -1
        XCTAssertEqual((seconds * 2).rounded(), seconds * 2, "snapped to 0.5")
        XCTAssertGreaterThan(seconds, 3)
        // The native thumb must agree with the snapped C# value. (XCUITest's adjust can land on a step,
        // so the generator test, not this check, is the regression test for controlled values.)
        slider.adjust(toNormalizedSliderPosition: 0.82)
        let thumb = (slider.value as? String) ?? ""
        let snapped = label.label
        log("slider_value=\(thumb) label_after_nudge=\(snapped)")
        let snappedSeconds = Double(snapped.replacingOccurrences(of: "Auto-Advance Duration: ", with: "").replacingOccurrences(of: " s", with: "")) ?? -1
        XCTAssertEqual(Double(thumb) ?? -1, snappedSeconds, accuracy: 0.001, "thumb follows snapped value")
        shot("02-form-edited")

        let save = element(app, "native.settings.quiz.save")
        scrollTo(app, save)
        save.tap()
        let feedback = app.staticTexts.matching(identifier: "native.settings.quiz.feedback").firstMatch
        XCTAssertTrue(feedback.waitForExistence(timeout: 5))
        XCTAssertEqual(feedback.label, "Preferences saved.")
        shot("03-saved")

        app.navigationBars.buttons.firstMatch.tap()
        let after = summary(app)
        log("after_save=\(after)")
        XCTAssertTrue(after.contains("Mixed") && after.contains("autoplay off") && after.contains("audio on photo on"), after)

        // Cold relaunch: values come from preferences.
        app.terminate()
        let start = Date()
        app.launch()
        SwiftUIShell.openSettings(app)
        let relaunched = summary(app)
        log("relaunch_ms=\(Int(Date().timeIntervalSince(start) * 1000)) after_relaunch=\(relaunched)")
        XCTAssertEqual(relaunched, after)
        open(app)
        XCTAssertFalse(isOn(toggle(app, "native.settings.quiz.autoplay")))
        XCTAssertFalse(isOn(toggle(app, "native.settings.quiz.mnemonics")))
        XCTAssertTrue(element(app, "native.settings.quiz.direction").buttons["Mixed"].isSelected)
        scrollTo(app, toggle(app, "native.settings.quiz.photo"))
        XCTAssertTrue(isOn(toggle(app, "native.settings.quiz.audio")))
        XCTAssertTrue(isOn(toggle(app, "native.settings.quiz.photo")))
        shot("04-reopened")
    }

    func testModalityRuleAndLanguageChange() {
        let app = launch()
        let target = summary(app).hasPrefix("French") ? "Spanish" : "French"
        log("language_target=\(target)")
        open(app)

        // Language change: progress, then the new voice list.
        let language = element(app, "native.settings.quiz.voice-language")
        language.tap()
        let french = app.buttons[target].firstMatch
        XCTAssertTrue(french.waitForExistence(timeout: 5))
        french.tap()
        let loading = element(app, "native.settings.quiz.voices.loading")
        let sawLoading = loading.waitForExistence(timeout: 2)
        log("saw_loading=\(sawLoading)")
        shot("05a-loading")
        XCTAssertTrue(sawLoading, "progress shown while voices load")
        XCTAssertTrue(element(app, "native.settings.quiz.voice").waitForExistence(timeout: 10))
        XCTAssertTrue(app.buttons.matching(NSPredicate(format: "label CONTAINS %@", "\(target) Voice 1")).firstMatch.waitForExistence(timeout: 5)
            || app.staticTexts["\(target) Voice 1"].exists, "new voice shown")
        shot("05-french")

        // All modalities off -> save forces Text on, like SentenceStudio.
        set(app, "native.settings.quiz.text", false)
        set(app, "native.settings.quiz.audio", false)
        set(app, "native.settings.quiz.photo", false)
        let save = element(app, "native.settings.quiz.save")
        scrollTo(app, save)
        save.tap()
        let feedback = app.staticTexts.matching(identifier: "native.settings.quiz.feedback").firstMatch
        XCTAssertTrue(feedback.waitForExistence(timeout: 5))
        XCTAssertEqual(feedback.label, "At least one prompt modality is required.")
        scrollTo(app, toggle(app, "native.settings.quiz.text"))
        XCTAssertTrue(isOn(toggle(app, "native.settings.quiz.text")))
        shot("06-modality-rule")
        app.navigationBars.buttons.firstMatch.tap()
        let s = summary(app)
        log("summary=\(s)")
        XCTAssertTrue(s.hasPrefix("\(target) · \(target.lowercased())-1"), s)
    }
}
