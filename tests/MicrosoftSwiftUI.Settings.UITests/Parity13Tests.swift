import XCTest

// The .13 SentenceStudio items in the -SwiftUIScreen p13 sample: Text LineLimit (with and without a font) with tail
// truncation, and Toggle.LabelsHidden that keeps the title as the accessibility label.
final class Parity13Tests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        continueAfterFailure = false
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p13"])
        XCTAssertTrue(el(app, "native.p13.status").waitForExistence(timeout: 15))
        return app
    }

    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func waitFor(_ timeout: TimeInterval = 5, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.1))
        }
        return condition()
    }

    private func status(_ app: XCUIApplication) -> String { el(app, "native.p13.status").label }

    /// Turns a labelled Form switch on or off: its switch is at the trailing edge of the row.
    private func flip(_ app: XCUIApplication, _ id: String) {
        el(app, id).coordinate(withNormalizedOffset: CGVector(dx: 0.93, dy: 0.5)).tap()
    }

    private static let videoTitle = "Episode 42: Ordering coffee, asking for directions, and small talk at the market"

    func test1LineLimitTruncatesAtTailAndKeepsFullLabel() {
        let app = launch()
        let channel = el(app, "native.p13.channel.title")
        let video = el(app, "native.p13.video.title")
        let plain = el(app, "native.p13.plain")
        // One line: each title is one line high, and VoiceOver still reads the full title.
        let oneLine = [channel.frame.height, video.frame.height, plain.frame.height]
        print("P13_ONE_LINE heights=\(oneLine)")
        // The plain Text is the whole Form row (row padding included), so it is checked by its growth below.
        XCTAssertTrue(oneLine[0] < 30 && oneLine[1] < 30 && oneLine[2] < 60, "\(oneLine)")
        XCTAssertEqual(video.label, Self.videoTitle)
        XCTAssertEqual(plain.label, Self.videoTitle)
        shot("p13-limit-one-line")

        flip(app, "native.p13.limit")
        XCTAssertTrue(waitFor { self.status(app).hasPrefix("limit=0") })
        XCTAssertTrue(waitFor {
            channel.frame.height > oneLine[0] + 15 && video.frame.height > oneLine[1] + 15 && plain.frame.height > oneLine[2] + 15
        })
        print("P13_NO_LIMIT heights=\([channel.frame.height, video.frame.height, plain.frame.height])")
        shot("p13-no-limit-wraps")
    }

    func test2LabelsHiddenKeepsAccessibilityLabel() {
        let app = launch()
        let active = el(app, "native.p13.channel.active")
        let select = el(app, "native.p13.video.select")
        // Hidden: only the switch shows, and its accessibility label is the title.
        XCTAssertEqual(active.label, "Pause monitoring")
        XCTAssertEqual(select.label, Self.videoTitle)
        XCTAssertFalse(app.staticTexts["Pause monitoring"].exists)
        print("P13_HIDDEN widths active=\(active.frame.width) select=\(select.frame.width)")
        XCTAssertLessThan(active.frame.width, 90)
        XCTAssertLessThan(select.frame.width, 90)
        shot("p13-labels-hidden")

        // The bare switch still works, and its new title is its new label.
        active.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("active=0") })
        XCTAssertTrue(waitFor { active.label == "Resume monitoring" })
        select.tap()
        XCTAssertTrue(waitFor { self.status(app).contains("selected=1") })
        shot("p13-hidden-switches-changed")

        // Labels shown: the title takes row space next to the switch.
        flip(app, "native.p13.hidden")
        XCTAssertTrue(waitFor { self.status(app).contains("hidden=0") })
        XCTAssertTrue(waitFor { active.frame.width > 120 })
        print("P13_SHOWN widths active=\(active.frame.width) select=\(select.frame.width)")
        XCTAssertEqual(active.label, "Resume monitoring")
        shot("p13-labels-shown")
    }
}
