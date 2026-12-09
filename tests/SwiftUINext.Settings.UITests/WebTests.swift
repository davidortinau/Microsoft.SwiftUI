import XCTest

// The SwiftUI WebKit WebView in the -NextScreen web sample: a YouTube embed, seek and current-time
// readback through JavaScript, and a transcript that re-renders every second without a page reload.
final class WebTests: XCTestCase {
    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func status(_ app: XCUIApplication) -> String {
        let element = NextShell.element(app, "native.web.status")
        _ = element.waitForExistence(timeout: 5)
        return element.label
    }

    private func waitFor(_ timeout: TimeInterval, _ condition: () -> Bool) -> Bool {
        let deadline = Date().addingTimeInterval(timeout)
        while Date() < deadline {
            if condition() { return true }
            RunLoop.current.run(until: Date().addingTimeInterval(0.25))
        }
        return condition()
    }

    private func time(_ app: XCUIApplication) -> Int {
        Int(status(app).components(separatedBy: "time=").last ?? "") ?? -1
    }

    func test1YouTubeLoadSeekReadAndKeepPage() {
        continueAfterFailure = false
        let app = NextShell.launch(signedOut: false, extra: ["-NextScreen", "web"])
        XCTAssertTrue(waitFor(90) { self.status(app).hasPrefix("status=loaded loads=1") }, status(app))
        shot("web-loaded")

        // Start playback with a tap on the player (autoplay needs a user gesture).
        NextShell.element(app, "native.web.player").tap()
        sleep(3)
        NextShell.element(app, "native.web.seek").tap()
        NextShell.element(app, "native.web.read").tap()
        XCTAssertTrue(waitFor(15) { self.time(app) >= 30 }, status(app))
        shot("web-seeked")

        // Follow polls the time every second; the transcript re-renders, and the page stays loaded once.
        // The simulator's WebKit does not keep this stream playing, so playback advance is not asserted here.
        NextShell.element(app, "native.web.follow").tap()
        sleep(4)
        XCTAssertTrue(status(app).contains("loads=1"), status(app))
        NextShell.element(app, "native.web.follow").tap()
        shot("web-transcript-follow")

        // A transcript tap seeks back to the start of that line.
        NextShell.element(app, "native.web.line.1").tap()
        XCTAssertTrue(waitFor(10) { (10..<30).contains(self.time(app)) }, status(app))
        XCTAssertTrue(status(app).contains("loads=1"), status(app))
        XCTAssertTrue(NextShell.element(app, "native.web.line.1").label.hasPrefix("▶"), NextShell.element(app, "native.web.line.1").label)
        shot("web-transcript-seek")
    }
}
