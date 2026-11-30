import Combine
import SwiftUI
import XCTest
@testable import MicrosoftSwiftUIShim

/// Adjustable addition (0.1.0-preview.74): a view drawn from plain views
/// becomes one adjustable accessibility element with a label and a value.
/// Opt-in: nodes that never set it render as before.
final class AccessibilityAdjustableTests: XCTestCase {
    @MainActor
    func testAdjustableIsOptInRerendersOnValueAndRespectsDisabled() {
        let timeline = MSUBridge.makeNode(kind: "hstack")
        XCTAssertNil(timeline.accessibilityIncrementHandler)
        XCTAssertEqual(timeline.accessibilityValueText, "")
        buildHosted(timeline)

        var steps: [Int] = []
        var changes = 0
        let observation = timeline.objectWillChange.sink { changes += 1 }
        timeline.setAccessibilityAdjustHandlers({ steps.append(1) }, decrement: { steps.append(-1) })
        XCTAssertEqual(changes, 1, "Becoming adjustable must re-render the node.")
        timeline.accessibilityLabelText = "Playback position"
        timeline.accessibilityValueText = "0:01.0 / 0:04.0"
        XCTAssertEqual(changes, 3, "A new value must re-render the node, or VoiceOver reads the old one.")
        observation.cancel()
        buildHosted(timeline)

        timeline.reportAccessibilityAdjust(increment: true)
        timeline.reportAccessibilityAdjust(increment: false)
        XCTAssertEqual(steps, [1, -1])

        timeline.isEnabled = false
        timeline.reportAccessibilityAdjust(increment: true)
        XCTAssertEqual(steps, [1, -1], "A disabled view ignores the adjustment.")
        buildHosted(timeline)
    }
}
