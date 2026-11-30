import Combine
import SwiftUI
import XCTest
@testable import MicrosoftSwiftUIShim

/// Tap-fraction addition (0.1.0-preview.73): a view reports where along its
/// width a tap landed. Opt-in: nodes that never set it render as before.
final class TapFractionTests: XCTestCase {
    func testFractionCountsFromTheLeadingEdgeAndClamps() {
        XCTAssertEqual(msuTapFraction(x: 0, width: 200, rightToLeft: false), 0)
        XCTAssertEqual(msuTapFraction(x: 50, width: 200, rightToLeft: false), 0.25)
        XCTAssertEqual(msuTapFraction(x: 200, width: 200, rightToLeft: false), 1)
        XCTAssertEqual(msuTapFraction(x: 50, width: 200, rightToLeft: true), 0.75,
                       "Right-to-left layouts count from the right edge.")
        XCTAssertEqual(msuTapFraction(x: -5, width: 200, rightToLeft: false), 0)
        XCTAssertEqual(msuTapFraction(x: 250, width: 200, rightToLeft: false), 1)
        XCTAssertNil(msuTapFraction(x: 50, width: 0, rightToLeft: false),
                     "A view that was not measured yet reports nothing.")
        XCTAssertNil(msuTapFraction(x: .nan, width: 200, rightToLeft: false))
    }

    @MainActor
    func testTapFractionIsOptInAndRespectsDisabled() {
        let timeline = MSUBridge.makeNode(kind: "hstack")
        XCTAssertNil(timeline.tapFractionHandler)
        buildHosted(timeline)

        var fractions: [Double] = []
        var changes = 0
        let observation = timeline.objectWillChange.sink { changes += 1 }
        timeline.setTapFractionHandler { fractions.append($0) }
        XCTAssertEqual(changes, 1, "Attaching the gesture must re-render the node.")
        observation.cancel()
        buildHosted(timeline)

        timeline.reportTapFraction(0.4)
        timeline.reportTapFraction(1.7)
        timeline.reportTapFraction(-.infinity)
        timeline.reportTapFraction(.nan)
        XCTAssertEqual(fractions, [0.4, 1])

        timeline.isEnabled = false
        timeline.reportTapFraction(0.5)
        XCTAssertEqual(fractions, [0.4, 1], "A disabled view ignores the tap.")
        buildHosted(timeline)
    }
}
