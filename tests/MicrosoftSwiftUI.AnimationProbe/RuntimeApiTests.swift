import XCTest
import UIKit

final class RuntimeApiTests: XCTestCase {
    func testHoldAndShortTap() {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = launch(kind, mode: "press")
            app.staticTexts["Hold here"].press(forDuration: 1)
            XCTAssertTrue(app.staticTexts["true,perform,false"].waitForExistence(timeout: 5))
            capture(app, name: "\(kind)-press-hold")
            app.terminate()
            app.launch()
            app.staticTexts["Hold here"].tap()
            XCTAssertTrue(app.staticTexts["true,false"].waitForExistence(timeout: 5))
            app.terminate()
        }
    }

    func testPresentationBackground() throws {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = launch(kind, mode: "sheet")
            app.buttons["Show sheet"].tap()
            XCTAssertTrue(app.staticTexts["Sheet content"].waitForExistence(timeout: 5))
            let point = CGPoint(x: app.frame.maxX - 40, y: app.frame.maxY - 120)
            let width = app.frame.width
            let red = try pixel(capture(app, name: "\(kind)-sheet-red"), at: point, screenWidth: width)
            XCTAssertGreaterThan(Int(red[0]) - Int(red[2]), 150, "\(kind): missing red presentation background")
            app.buttons["Change color"].tap()
            let blue = try pixel(capture(app, name: "\(kind)-sheet-blue"), at: point, screenWidth: width)
            XCTAssertGreaterThan(Int(blue[2]) - Int(blue[0]), 150, "\(kind): missing blue presentation background")
            app.buttons["Close sheet"].tap()
            XCTAssertTrue(app.buttons["Show sheet"].waitForExistence(timeout: 5))
            expectation(for: NSPredicate(format: "exists == false"), evaluatedWith: app.staticTexts["Sheet content"])
            waitForExpectations(timeout: 5)
            app.terminate()
        }
    }

    func testAppOwnedTransition() throws {
        continueAfterFailure = false
        for kind in ["plain", "dotnet"] {
            let app = launch(kind, mode: "transition")
            XCTAssertFalse(app.staticTexts["Toast"].exists)
            let frame = app.buttons["Toggle transition"].frame
            let width = app.frame.width
            // Button height 44, container 100, toast 60, spacing 0: ten points below the final toast.
            let point = CGPoint(x: frame.midX + 70, y: frame.midY + 22 + 50 + 30 + 10)
            app.buttons["Toggle transition"].tap()
            var intermediate = false
            for index in 0..<18 {
                let screenshot = XCUIScreen.main.screenshot()
                let color = try pixel(screenshot, at: point, screenWidth: width)
                intermediate = intermediate || (color[0] > 32 && color[0] < 224 && color[2] > 240)
                attach(screenshot, name: "\(kind)-transition-mid-\(index)")
                Thread.sleep(forTimeInterval: 0.2)
            }
            XCTAssertTrue(intermediate, "\(kind): no moving, partially opaque insertion frame")
            XCTAssertTrue(app.staticTexts["Toast"].waitForExistence(timeout: 5))
            capture(app, name: "\(kind)-transition-shown")
            app.buttons["Toggle transition"].tap()
            expectation(for: NSPredicate(format: "exists == false"), evaluatedWith: app.staticTexts["Toast"])
            waitForExpectations(timeout: 10)
            app.terminate()
        }
    }

    private func launch(_ kind: String, mode: String) -> XCUIApplication {
        let app = XCUIApplication(bundleIdentifier: "com.msui.gaps.\(kind)")
        app.launchEnvironment["GAP_MODE"] = mode
        app.launch()
        let title = mode == "press" ? "Hold here" : mode == "sheet" ? "Show sheet" : "Toggle transition"
        XCTAssertTrue(app.descendants(matching: .any).matching(identifier: title).firstMatch.waitForExistence(timeout: 20))
        return app
    }

    @discardableResult
    private func capture(_ app: XCUIApplication, name: String) -> XCUIScreenshot {
        Thread.sleep(forTimeInterval: 0.5)
        let screenshot = app.screenshot()
        attach(screenshot, name: name)
        return screenshot
    }

    private func attach(_ screenshot: XCUIScreenshot, name: String) {
        let shot = XCTAttachment(screenshot: screenshot)
        shot.name = name
        shot.lifetime = .keepAlways
        add(shot)
    }

    private func pixel(_ screenshot: XCUIScreenshot, at point: CGPoint, screenWidth: CGFloat) throws -> [UInt8] {
        let image = try XCTUnwrap(screenshot.image.cgImage)
        let scale = CGFloat(image.width) / screenWidth
        let crop = try XCTUnwrap(image.cropping(to: CGRect(x: point.x * scale, y: point.y * scale, width: 1, height: 1)),
            "Cannot sample \(point), screen width \(screenWidth), image \(image.width)x\(image.height)")
        var color = [UInt8](repeating: 0, count: 4)
        color.withUnsafeMutableBytes { bytes in
            let context = CGContext(data: bytes.baseAddress, width: 1, height: 1, bitsPerComponent: 8,
                bytesPerRow: 4, space: CGColorSpaceCreateDeviceRGB(),
                bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue | CGBitmapInfo.byteOrder32Big.rawValue)!
            context.draw(crop, in: CGRect(x: 0, y: 0, width: 1, height: 1))
        }
        return color
    }
}
