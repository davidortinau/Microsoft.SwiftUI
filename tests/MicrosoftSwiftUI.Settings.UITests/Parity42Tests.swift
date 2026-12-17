import XCTest

// G8b: a separate Swift framework (samples/MicrosoftSwiftUI.SampleExtension) registers the "sample.rating"
// kind through the versioned extension ABI. The core rejects a provider built for another ABI version.
final class Parity42Tests: XCTestCase {
    override func setUp() { continueAfterFailure = false }

    func test1ExtensionKindRendersUpdatesAndSends() {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p42"])
        XCTAssertTrue(app.buttons["x.rating.star1"].waitForExistence(timeout: 15))
        let registration = app.staticTexts["x.registration"].label
        print("MSUI_EXT registration=\(registration)")
        XCTAssertEqual(registration,
                       "abi=1 rating=Registered future=AbiMismatch missing=ProviderNotFound again=Registered colliding=KindRejected "
                       + "known=True futureKnown=False extraKnown=False")
        func stars() -> [String] { (1...5).map { app.buttons["x.rating.star\($0)"].value as? String ?? "?" } }
        // The payload from C#: value 2 of 5. The child from C# renders inside the extension view.
        XCTAssertEqual(stars(), ["filled", "filled", "empty", "empty", "empty"])
        XCTAssertEqual(app.staticTexts["x.caption"].label, "Caption 2")
        // A tap in the extension sends a message to C#; the new payload re-renders the extension view.
        app.buttons["x.rating.star4"].tap()
        XCTAssertTrue(app.staticTexts["message=rate:4 value=4"].waitForExistence(timeout: 5))
        XCTAssertEqual(stars(), ["filled", "filled", "filled", "filled", "empty"])
        XCTAssertEqual(app.staticTexts["x.caption"].label, "Caption 4")
        app.buttons["x.reset"].tap()
        XCTAssertTrue(app.staticTexts["Caption 0"].waitForExistence(timeout: 5))
        XCTAssertEqual(stars(), ["empty", "empty", "empty", "empty", "empty"])
        // An unregistered kind shows the diagnostic view, not a crash.
        XCTAssertEqual(app.staticTexts["x.unknown"].label, "Unregistered extension kind: sample.unknown")
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = "dotnet-p42"; a.lifetime = .keepAlways; add(a)
    }
}
