import XCTest

// The SentenceStudio slice 1 control gaps in the -SwiftUIScreen p24controls sample.
final class Parity24Tests: XCTestCase {
    private func el(_ app: XCUIApplication, _ id: String) -> XCUIElement { SwiftUIShell.element(app, id) }

    private func shot(_ name: String) {
        let a = XCTAttachment(screenshot: XCUIScreen.main.screenshot()); a.name = name; a.lifetime = .keepAlways; add(a)
    }

    private func launch() -> XCUIApplication {
        let app = SwiftUIShell.launch(signedOut: false, extra: ["-SwiftUIScreen", "p24controls"])
        XCTAssertTrue(el(app, "native.p24.status").waitForExistence(timeout: 15))
        return app
    }

    /// The screen pixels in a frame (points).
    private func pixels(_ frame: CGRect) -> [(Int, Int, Int)] {
        let screen = XCUIScreen.main.screenshot()
        let cg = screen.image.cgImage!
        let scale = CGFloat(cg.width) / screen.image.size.width
        var buffer = [UInt8](repeating: 0, count: cg.width * cg.height * 4)
        CGContext(data: &buffer, width: cg.width, height: cg.height, bitsPerComponent: 8, bytesPerRow: cg.width * 4,
                  space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
            .draw(cg, in: CGRect(x: 0, y: 0, width: cg.width, height: cg.height))
        let xs = max(0, Int(frame.minX * scale))..<min(cg.width, Int(frame.maxX * scale))
        let ys = max(0, Int(frame.minY * scale))..<min(cg.height, Int(frame.maxY * scale))
        return xs.flatMap { x in ys.map { y in
            let i = (y * cg.width + x) * 4
            return (Int(buffer[i]), Int(buffer[i + 1]), Int(buffer[i + 2]))
        } }
    }

    private func count(_ pixels: [(Int, Int, Int)], red: Bool) -> Int {
        pixels.filter { red ? ($0.0 > 200 && $0.1 < 80 && $0.2 < 80) : ($0.0 < 60 && $0.1 > 170 && $0.2 < 60) }.count
    }

    /// F-1: AccessibilityText on a TextField or SecureField gives the label, but the field stays a
    /// text field (not a combined generic element) and accepts typing.
    func test1FieldWithAccessibilityTextAcceptsTyping() {
        let app = launch()
        let email = app.textFields["native.p24.email"]
        XCTAssertTrue(email.waitForExistence(timeout: 5), "the email field is a text field")
        XCTAssertEqual(email.label, "Email address")
        email.tap()
        email.typeText("a@b.c")
        XCTAssertTrue(el(app, "native.p24.status").waitForLabel(containing: "email=a@b.c"), el(app, "native.p24.status").label)
        let password = app.secureTextFields["native.p24.password"]
        XCTAssertTrue(password.waitForExistence(timeout: 5), "the password field is a secure text field")
        XCTAssertEqual(password.label, "Account password")
        password.tap()
        password.typeText("pw12")
        XCTAssertTrue(el(app, "native.p24.status").waitForLabel(containing: "password=4"), el(app, "native.p24.status").label)
        shot("p24-fields")
    }

    /// F-11/F-24: TintLight/TintDark color the Toggle on-state track and the Picker selection.
    func test2ToggleAndPickerTint() {
        let app = launch()
        let toggle = app.switches["native.p24.toggle"]
        XCTAssertTrue(toggle.waitForExistence(timeout: 5))
        XCTAssertEqual(toggle.value as? String, "1")
        let toggleRed = count(pixels(toggle.frame), red: true)
        let menu = el(app, "native.p24.menu")
        XCTAssertTrue(menu.waitForExistence(timeout: 5))
        let menuRed = count(pixels(menu.frame), red: true)
        let segmented = el(app, "native.p24.picker")
        let segmentedRed = segmented.exists ? count(pixels(segmented.frame), red: true) : -1
        print("P24_TINT toggle=\(toggle.frame) red=\(toggleRed) menu=\(menu.frame) red=\(menuRed) segmented=\(segmented.frame) red=\(segmentedRed)")
        XCTAssertGreaterThan(toggleRed, 50, "the on-state track uses the Toggle tint")
        XCTAssertGreaterThan(menuRed, 20, "the menu Picker label uses the Picker tint")
        XCTAssertGreaterThan(segmentedRed, 50, "the selected segment uses the Picker tint")
        // The tinted segmented Picker still changes the selection.
        let other = segmented.buttons.element(boundBy: 1)
        XCTAssertTrue(other.waitForExistence(timeout: 5), "the segments are buttons")
        other.tap()
        XCTAssertTrue(el(app, "native.p24.status").waitForLabel(containing: "speed=fast"), el(app, "native.p24.status").label)
        let movedRed = count(pixels(segmented.frame), red: true)
        let half = segmented.frame.width / 2
        let rightRed = count(pixels(CGRect(x: segmented.frame.minX + half, y: segmented.frame.minY, width: half, height: segmented.frame.height)), red: true)
        print("P24_SEGMENT red=\(movedRed) right=\(rightRed)")
        XCTAssertGreaterThan(rightRed, movedRed / 2, "the tint follows the selected segment")
        shot("p24-tint")
    }

    /// F-16: Height and TrackLight/TrackDark draw the bar with that height and track color; a
    /// Progress without them keeps the native bar.
    func test3ProgressHeightAndTrack() {
        let app = launch()
        let bar = el(app, "native.p24.bar")
        let native = el(app, "native.p24.native")
        XCTAssertTrue(bar.waitForExistence(timeout: 5))
        XCTAssertTrue(native.exists)
        let barPixels = pixels(bar.frame)
        let red = count(barPixels, red: true), green = count(barPixels, red: false)
        print("P24_PROGRESS bar=\(bar.frame) value=\(String(describing: bar.value)) red=\(red) green=\(green) native=\(native.frame)")
        XCTAssertEqual(bar.frame.height, 12, accuracy: 1, "Height sets the bar height")
        XCTAssertGreaterThan(red, 100, "the filled part uses the tint")
        XCTAssertGreaterThan(green, 100, "the unfilled part uses the track color")
        XCTAssertEqual(bar.value as? String, "50%")
        XCTAssertLessThan(count(pixels(native.frame), red: false), 10, "the native bar has no track color")
        shot("p24-progress")
    }

    /// The Slider name comes from AccessibilityText when it is set (not the Title), and the name is
    /// read once: no separate text element with the Title or the name.
    func test4SliderAccessibilityLabel() {
        let app = launch()
        let duration = app.sliders["native.p24.duration"]
        XCTAssertTrue(duration.waitForExistence(timeout: 5), "the slider stays adjustable")
        XCTAssertEqual(duration.label, "Duration 3 s")
        XCTAssertEqual(app.descendants(matching: .any).matching(NSPredicate(format: "label == 'Duration title'")).count, 0)
        XCTAssertEqual(app.descendants(matching: .any).matching(NSPredicate(format: "label == 'Duration 3 s'")).count, 1)
        duration.adjust(toNormalizedSliderPosition: 1)
        XCTAssertTrue(duration.waitForLabel(containing: "Duration 10 s"), duration.label)
        let volume = app.sliders["native.p24.volume"]
        XCTAssertEqual(volume.label, "Volume")
        XCTAssertEqual(app.descendants(matching: .any).matching(NSPredicate(format: "label == 'Volume'")).count, 1,
                       "the Title is read once")
        shot("p24-slider")
    }

    /// R4-3: AccessibilityText on a Picker or a Toggle is only its label, as in the 0.1.x bridge.
    /// A segmented Picker keeps one element per segment (a combined element hides the segments).
    func test5ControlLabelsKeepElements() {
        let app = launch()
        let mode = app.segmentedControls["native.p24.mode"]
        _ = app.segmentedControls.firstMatch.waitForExistence(timeout: 5)
        shot("p24-labels")
        XCTAssertTrue(mode.waitForExistence(timeout: 5), "the untinted segmented Picker is a segmented control")
        XCTAssertEqual(mode.label, "Theme mode")
        XCTAssertEqual(mode.buttons.count, 3, "each segment is its own element")
        mode.buttons["Dark"].tap()
        XCTAssertTrue(el(app, "native.p24.status").waitForLabel(containing: "mode=dark"), el(app, "native.p24.status").label)
        let speed = app.segmentedControls["native.p24.picker"]
        XCTAssertTrue(speed.waitForExistence(timeout: 5), "the tinted segmented Picker is a segmented control")
        XCTAssertEqual(speed.label, "Speed choice")
        XCTAssertEqual(speed.buttons.count, 2, "each tinted segment is its own element")
        let toggle = app.switches["native.p24.toggle"]
        XCTAssertTrue(toggle.waitForExistence(timeout: 5), "the Toggle stays a switch")
        XCTAssertEqual(toggle.label, "Red switch")
        let menu = app.buttons["native.p24.menu"]
        print("P24_LABELS mode=\(mode.label) speed=\(speed.label) toggle=\(toggle.label) menu=\(menu.exists ? menu.label : "missing")")
        XCTAssertTrue(menu.exists, "the menu Picker stays a button")
        // The SwiftUI menu Picker button reads the Picker Title before the label.
        XCTAssertTrue(menu.label.contains("Menu choice"), menu.label)
    }

    /// Symbol ImageScale scales the glyph from the font (the 0.1.x Views.Image used large), and
    /// ForegroundStyle colors an enabled borderedProminent Button title (white when unset).
    func test6SymbolScaleAndProminentForeground() {
        let app = launch()
        let normal = el(app, "native.p24.symbol")
        let large = el(app, "native.p24.symbol.large")
        XCTAssertTrue(large.waitForExistence(timeout: 5))
        print("P24_SYMBOL normal=\(normal.frame) large=\(large.frame)")
        XCTAssertGreaterThan(large.frame.height, normal.frame.height * 1.15, "the large scale is larger")
        let colored = app.buttons["native.p24.prominent"]
        let white = app.buttons["native.p24.prominent.white"]
        XCTAssertTrue(colored.waitForExistence(timeout: 5))
        let redColored = count(pixels(colored.frame), red: true)
        let redWhite = count(pixels(white.frame), red: true)
        let greenWhite = count(pixels(white.frame), red: false)
        print("P24_PROMINENT red=\(redColored) whiteRed=\(redWhite) whiteGreen=\(greenWhite)")
        XCTAssertGreaterThan(redColored, 100, "the title uses the Foreground color")
        XCTAssertEqual(redWhite, 0, "without Foreground the title stays white")
        XCTAssertGreaterThan(greenWhite, 1000, "the tint fills the button")
        shot("p24-scale-foreground")
    }

    func test7LineHeightSetsOneLine() {
        let app = launch()
        let normal = el(app, "native.p24.line.normal")
        let tall = el(app, "native.p24.line.tall")
        XCTAssertTrue(tall.waitForExistence(timeout: 5))
        print("P24_LINES normal=\(normal.frame) tall=\(tall.frame)")
        XCTAssertGreaterThan(tall.frame.height, normal.frame.height * 1.5, "LineHeight 2 makes one line taller")
        shot("p24-line-height")
    }
}
