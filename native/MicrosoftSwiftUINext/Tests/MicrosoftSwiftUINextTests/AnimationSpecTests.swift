import SwiftUI
import XCTest
@testable import MicrosoftSwiftUINext

final class AnimationSpecTests: XCTestCase {
    // The spec that C# Animation.Spring() writes.
    func testParameterlessSpringIsSwiftUISpring() {
        XCTAssertEqual(nextModAnimation("spring"), Animation.spring())
    }

    func testExplicitSpringKeepsResponseAndDamping() {
        XCTAssertEqual(nextModAnimation("spring:0.5:0.825:0"),
                       Animation.spring(response: 0.5, dampingFraction: 0.825, blendDuration: 0))
    }
}
