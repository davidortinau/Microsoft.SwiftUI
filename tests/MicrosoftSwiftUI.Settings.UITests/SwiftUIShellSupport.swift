import XCTest

// Shared steps for the SentenceStudio slice 1 shell (sign-in, tabs).
enum SwiftUIShell {
    static let bundle = "com.microsoft.microsoftswiftui.quizsettings.sample"

    static func element(_ app: XCUIApplication, _ id: String) -> XCUIElement {
        app.descendants(matching: .any).matching(identifier: id).firstMatch
    }

    static func launch(signedOut: Bool, culture: String = "en", extra: [String] = []) -> XCUIApplication {
        let app = XCUIApplication(bundleIdentifier: bundle)
        app.launchArguments = ["-SwiftUICulture", culture, "-SwiftUISignInDelayMs", "4000"] + (signedOut ? ["-SwiftUISignedOut", "YES"] : []) + extra
        app.launch()
        return app
    }

    /// Signs in with the demo account if the sign-in form is shown.
    static func signIn(_ app: XCUIApplication) {
        let email = element(app, "native.signin.email")
        let tabs = app.tabBars.firstMatch
        let deadline = Date().addingTimeInterval(20)
        while !email.exists && !tabs.exists && Date() < deadline { RunLoop.current.run(until: Date().addingTimeInterval(0.2)) }
        guard email.exists else { return }
        email.tap()
        email.typeText("demo@sentencestudio.app")
        let password = app.secureTextFields.matching(identifier: "native.signin.password").firstMatch
        password.tap()
        password.typeText("study123")
        tap(element(app, "native.signin.submit"))
        XCTAssertTrue(tabs.waitForExistence(timeout: 10), "tabs after sign-in")
        dismissPasswordPrompt(app)
    }

    /// Closes the iOS "Save Password?" AutoFill prompt that a secure-field submit can show.
    static func dismissPasswordPrompt(_ app: XCUIApplication, timeout: TimeInterval = 3) {
        let springboard = XCUIApplication(bundleIdentifier: "com.apple.springboard")
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            for host in [app, springboard] {
                let button = host.buttons["Not Now"]
                if button.exists && button.isHittable {
                    button.tap()
                    _ = button.waitForNonExistence(timeout: 3)
                    return
                }
            }
            RunLoop.current.run(until: Date().addingTimeInterval(0.2))
        }
    }

    /// Taps after the element is hittable (a closing system prompt can cover it briefly).
    static func tap(_ element: XCUIElement, timeout: TimeInterval = 5) {
        XCTAssertTrue(element.waitForExistence(timeout: timeout), "\(element)")
        let deadline = Date().addingTimeInterval(timeout)
        while !element.isHittable && Date() < deadline { RunLoop.current.run(until: Date().addingTimeInterval(0.2)) }
        element.tap()
    }

    /// Selects a tab. On iOS 26 a minimized tab bar shows only the selected tab (value "Collapsed") and the
    /// search tab; the other tabs are not on screen until a tap on the collapsed button expands the bar.
    static func selectTab(_ app: XCUIApplication, _ title: String) {
        let button = app.tabBars.buttons[title].firstMatch
        if !button.exists {
            let collapsed = app.tabBars.buttons.matching(NSPredicate(format: "value CONTAINS 'Collapsed'")).firstMatch
            XCTAssertTrue(collapsed.exists, "a collapsed tab button when \(title) is not shown")
            collapsed.tap()
        }
        tap(button)
    }

    static func openSettings(_ app: XCUIApplication, title: String = "Settings") {
        signIn(app)
        app.tabBars.buttons[title].tap()
        XCTAssertTrue(element(app, "native.settings.quiz.open").waitForExistence(timeout: 10))
    }
}
