import SwiftUI
import XCTest
@testable import MicrosoftSwiftUI

final class AnimationSpecTests: XCTestCase {
    // The spec that C# Animation.Spring() writes.
    func testParameterlessSpringIsSwiftUISpring() {
        XCTAssertEqual(msuiModAnimation("spring"), Animation.spring())
    }

    func testExplicitSpringKeepsResponseAndDamping() {
        XCTAssertEqual(msuiModAnimation("spring:0.5:0.825:0"),
                       Animation.spring(response: 0.5, dampingFraction: 0.825, blendDuration: 0))
    }
}
