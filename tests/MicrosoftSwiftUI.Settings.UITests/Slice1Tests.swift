import XCTest

// SentenceStudio slice 1 runtime features on Microsoft.SwiftUI: sign-in inputs, scene phase, a navigation
// path with a back gate, the three-column and Settings split views, localization, and theme roles.
final class Slice1Tests: XCTestCase {
    private func log(_ s: String) { print("SLICE1_TEST \(s)") }
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }
    private func value(_ e: XCUIElement) -> String { (e.value as? String) ?? "" }
    private func wait(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while !condition() && Date() < deadline { RunLoop.current.run(until: Date().addingTimeInterval(0.1)) }
        return condition()
    }
    private func back(_ app: XCUIApplication) { app.navigationBars.buttons.firstMatch.tap() }
    private func toggle(_ app: XCUIApplication, _ id: String, _ on: Bool) {
        let s = app.switches.matching(identifier: id).firstMatch
        XCTAssertTrue(s.waitForExistence(timeout: 5), id)
        if (value(s) == "1") != on { s.switches.firstMatch.exists ? s.switches.firstMatch.tap() : s.tap() }
        XCTAssertTrue(wait { (self.value(s) == "1") == on }, "\(id) -> \(on)")
    }

    func test1SignInInputs() {
        let app = SwiftUIShell.launch(signedOut: true)
        let email = app.textFields.matching(identifier: "native.signin.email").firstMatch
        XCTAssertTrue(email.waitForExistence(timeout: 20))
        let submit = el(app, "native.signin.submit")
        XCTAssertFalse(submit.isEnabled, "submit disabled while fields are empty")

        // Controlled TextField: C# lowercases and removes spaces on each change.
        email.tap()
        email.typeText(" Demo@SentenceStudio.App ")
        XCTAssertTrue(wait { self.value(email) == "demo@sentencestudio.app" }, "corrected email: \(value(email))")

        // Secure field in a labeled row, with a separate visibility button.
        let secure = app.secureTextFields.matching(identifier: "native.signin.password").firstMatch
        secure.tap()
        secure.typeText("nope")
        SwiftUIShell.tap(el(app, "native.signin.password.toggle"))
        let visible = app.textFields.matching(identifier: "native.signin.password.visible").firstMatch
        XCTAssertTrue(visible.waitForExistence(timeout: 5))
        XCTAssertEqual(value(visible), "nope", "revealed text")
        shot("s1-01-password-revealed")
        SwiftUIShell.dismissPasswordPrompt(app)
        SwiftUIShell.tap(el(app, "native.signin.password.toggle"))
        XCTAssertTrue(secure.waitForExistence(timeout: 5), "secure again")
        XCTAssertNotEqual(value(secure), "nope", "secure field does not expose the text")
        SwiftUIShell.dismissPasswordPrompt(app)

        // Disabled while authentication runs.
        let start = Date()
        SwiftUIShell.tap(submit)
        let remember = app.switches.matching(identifier: "native.signin.remember").firstMatch
        XCTAssertTrue(el(app, "native.signin.progress").waitForExistence(timeout: 2), "progress while signing in")
        XCTAssertFalse(email.isEnabled, "email disabled while signing in")
        XCTAssertFalse(secure.isEnabled, "password disabled while signing in")
        XCTAssertFalse(remember.isEnabled, "remember disabled while signing in")
        shot("s1-02-authenticating")
        let error = app.staticTexts.matching(identifier: "native.signin.error").firstMatch
        XCTAssertTrue(error.waitForExistence(timeout: 5))
        log("reject_ms=\(Int(Date().timeIntervalSince(start) * 1000)) error=\(error.label)")
        XCTAssertTrue(email.isEnabled && secure.isEnabled && remember.isEnabled, "enabled after auth")

        // Programmatic clear: C# set the password to "" after submit; the revealed field shows it empty.
        SwiftUIShell.tap(el(app, "native.signin.password.toggle"))
        XCTAssertTrue(visible.waitForExistence(timeout: 5))
        XCTAssertTrue(value(visible).isEmpty || value(visible) == visible.placeholderValue, "password cleared: \(value(visible))")
        XCTAssertEqual(value(email), "demo@sentencestudio.app", "email kept")
        shot("s1-03-rejected-cleared")
        SwiftUIShell.dismissPasswordPrompt(app)
        visible.tap()
        visible.typeText("study123")
        SwiftUIShell.tap(submit)
        XCTAssertTrue(app.tabBars.firstMatch.waitForExistence(timeout: 10), "tabs after sign-in")
        SwiftUIShell.dismissPasswordPrompt(app)
        shot("s1-04-signed-in")

        // Remember me: a cold relaunch stays signed in.
        app.terminate()
        let relaunch = SwiftUIShell.launch(signedOut: false)
        XCTAssertTrue(relaunch.tabBars.firstMatch.waitForExistence(timeout: 20), "still signed in after relaunch")
    }

    func test2StudyPathBackGateAndScenePhase() {
        let app = SwiftUIShell.launch(signedOut: false)
        SwiftUIShell.signIn(app)
        let scene = app.staticTexts.matching(identifier: "native.study.scene").firstMatch
        XCTAssertTrue(scene.waitForExistence(timeout: 10))
        XCTAssertTrue(scene.label.contains("active"), scene.label)

        let start = Date()
        SwiftUIShell.tap(el(app, "native.study.open1"))
        SwiftUIShell.tap(el(app, "native.study.open2"))
        SwiftUIShell.tap(el(app, "native.study.open3"))
        XCTAssertTrue(app.navigationBars["Lesson 3"].waitForExistence(timeout: 5), "three levels deep")
        log("push3_ms=\(Int(Date().timeIntervalSince(start) * 1000))")
        shot("s1-05-study-depth3")
        back(app)
        XCTAssertTrue(app.navigationBars["Lesson 2"].waitForExistence(timeout: 5), "Back updates the C# path")

        // C# back gate: the pop is refused and the page is put back.
        toggle(app, "native.study.lesson2.block", true)
        back(app)
        let notice = app.staticTexts.matching(identifier: "native.study.lesson2.notice").firstMatch
        XCTAssertTrue(notice.waitForExistence(timeout: 5), "refused pop shows the notice")
        XCTAssertTrue(wait(3) { app.navigationBars["Lesson 2"].exists }, "page restored after refused pop")
        shot("s1-06-back-refused")
        toggle(app, "native.study.lesson2.block", false)

        // canGoBack hides the system back button.
        toggle(app, "native.study.lesson2.hide", true)
        XCTAssertTrue(wait { !app.navigationBars["Lesson 2"].buttons["Lesson 1"].exists }, "back hidden")
        toggle(app, "native.study.lesson2.hide", false)
        XCTAssertTrue(app.navigationBars["Lesson 2"].buttons["Lesson 1"].waitForExistence(timeout: 5), "back shown")
        el(app, "native.study.lesson2.home").tap()
        XCTAssertTrue(el(app, "native.study.open1").waitForExistence(timeout: 5), "pop to root from C#")

        // Scene phase: background, then active again.
        XCUIDevice.shared.press(.home)
        sleep(2)
        app.activate()
        XCTAssertTrue(wait(10) { scene.label.contains("background") && scene.label.hasPrefix("Scene: active") }, scene.label)
        log("scene=\(scene.label)")
        shot("s1-07-scene-phase")
    }

    func test3LibraryThreeColumns() {
        let app = SwiftUIShell.launch(signedOut: false)
        SwiftUIShell.signIn(app)
        app.tabBars.buttons["Library"].tap()
        el(app, "native.library.collection.korean").tap()
        XCTAssertTrue(el(app, "native.library.resource.korean1").waitForExistence(timeout: 5), "content column")
        el(app, "native.library.resource.korean1").tap()
        XCTAssertTrue(el(app, "native.library.detail.name").waitForExistence(timeout: 5), "detail column")
        el(app, "native.library.detail.vocab").tap()
        XCTAssertTrue(el(app, "native.library.vocab.word").waitForExistence(timeout: 5), "detail stack push")
        shot("s1-08-library-detail-push")
        back(app)
        XCTAssertTrue(el(app, "native.library.detail.name").waitForExistence(timeout: 5))
        back(app)
        XCTAssertTrue(el(app, "native.library.resource.korean1").waitForExistence(timeout: 5), "back to content")
        back(app)
        XCTAssertTrue(el(app, "native.library.collection.travel").waitForExistence(timeout: 5), "back to sidebar")
        // Re-select after Back: C# state followed the compact column, so selection works again.
        el(app, "native.library.collection.travel").tap()
        XCTAssertTrue(el(app, "native.library.resource.travel0").waitForExistence(timeout: 5))
    }

    func test4SettingsSplitBackGate() {
        let app = SwiftUIShell.launch(signedOut: false)
        SwiftUIShell.openSettings(app)
        el(app, "native.settings.quiz.open").tap()
        XCTAssertTrue(el(app, "native.settings.quiz.voice").waitForExistence(timeout: 10))
        toggle(app, "native.settings.quiz.mnemonics", !(value(app.switches.matching(identifier: "native.settings.quiz.mnemonics").firstMatch) == "1"))
        back(app)
        let feedback = app.staticTexts.matching(identifier: "native.settings.quiz.feedback").firstMatch
        var tries = 0
        while !feedback.exists && tries < 4 { app.swipeUp(); tries += 1 }
        XCTAssertTrue(feedback.waitForExistence(timeout: 5), "close refused with unsaved edits")
        XCTAssertEqual(feedback.label, "Save or discard your changes before you go back.")
        XCTAssertTrue(el(app, "native.settings.quiz.save").exists, "still on Voice & Quiz")
        shot("s1-09-settings-back-refused")
        el(app, "native.settings.quiz.discard").tap()
        back(app)
        XCTAssertTrue(el(app, "native.settings.quiz.summary").waitForExistence(timeout: 5), "back to the sidebar")
    }

    // The argument domain makes the stored voice unknown for this launch only, as on a fresh install.
    // The automatic voice choice is not a user edit, so Back must not be refused.
    func test4bSettingsBackWithoutEditsAfterVoiceLoad() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-microsoftswiftui.quiz.voiceId", ""])
        SwiftUIShell.openSettings(app)
        el(app, "native.settings.quiz.open").tap()
        XCTAssertTrue(el(app, "native.settings.quiz.voice").waitForExistence(timeout: 10))
        XCTAssertFalse(el(app, "native.settings.quiz.discard").exists, "no unsaved edits")
        back(app)
        XCTAssertTrue(el(app, "native.settings.quiz.summary").waitForExistence(timeout: 5), "back to the sidebar")
    }

    func test5LanguageAndAppearance() {
        let app = SwiftUIShell.launch(signedOut: false)
        SwiftUIShell.openSettings(app)
        el(app, "native.settings.language.open").tap()
        el(app, "native.settings.language.picker").buttons["한국어"].tap()
        XCTAssertTrue(app.tabBars.buttons["설정"].waitForExistence(timeout: 5), "tab titles from Strings.ko.resx")
        let practice = app.textFields.matching(identifier: "native.settings.language.practice").firstMatch
        practice.tap()
        practice.typeText("안녕하세요")
        XCTAssertTrue(wait { self.value(practice) == "안녕하세요" }, value(practice))
        let count = app.staticTexts.matching(identifier: "native.settings.language.count").firstMatch
        XCTAssertTrue(count.label.hasPrefix("5자"), count.label)
        shot("s1-10-korean")
        el(app, "native.settings.language.picker").buttons["English"].tap()
        XCTAssertTrue(app.tabBars.buttons["Settings"].waitForExistence(timeout: 5))
        back(app)

        el(app, "native.settings.appearance.open").tap()
        let sizes = app.staticTexts.matching(identifier: "native.settings.appearance.sizes").firstMatch
        XCTAssertTrue(sizes.waitForExistence(timeout: 5))
        let before = sizes.label
        el(app, "native.settings.appearance.size").buttons["AX3"].tap()
        // AX3 text pushes the caption below the fold; the list drops off-screen cells.
        for _ in 0..<6 where !sizes.exists { app.swipeUp() }
        XCTAssertTrue(sizes.waitForExistence(timeout: 5), "sizes caption after AX3")
        XCTAssertTrue(wait { sizes.label != before }, "role sizes follow dynamic type")
        log("sizes before=\(before) ax3=\(sizes.label)")
        XCTAssertTrue(sizes.label.contains("body 40.0"), sizes.label)
        for _ in 0..<6 where !el(app, "native.settings.appearance.scheme").exists { app.swipeDown() }
        el(app, "native.settings.appearance.scheme").buttons["Dark"].tap()
        sleep(1)
        shot("s1-11-ax3-dark")
        el(app, "native.settings.appearance.scheme").buttons["System"].tap()
        el(app, "native.settings.appearance.size").buttons["System"].tap()
        for _ in 0..<6 where !sizes.exists { app.swipeUp() }
        XCTAssertTrue(sizes.waitForExistence(timeout: 5))
        XCTAssertTrue(wait { sizes.label == before }, sizes.label)
    }
}
