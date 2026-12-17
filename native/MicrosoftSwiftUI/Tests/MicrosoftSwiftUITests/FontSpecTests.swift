import CoreText
import SwiftUI
import XCTest
@testable import MicrosoftSwiftUI

final class FontSpecTests: XCTestCase {
    // The spec that C# Font.CTFont("Neucha", 28, "AppleSDGothicNeo-Bold") writes.
    func testCTFontSpecIsSwiftUIFontWithCascadeList() {
        let fallback = CTFontDescriptorCreateWithNameAndSize("AppleSDGothicNeo-Bold" as CFString, 28)
        let attributes = [kCTFontNameAttribute: "Neucha", kCTFontCascadeListAttribute: [fallback]] as CFDictionary
        let expected = Font(CTFontCreateWithFontDescriptor(CTFontDescriptorCreateWithAttributes(attributes), 28, nil))
        XCTAssertEqual(msuiModFont("ctfont:Neucha:28:AppleSDGothicNeo-Bold"), expected)
    }

    func testCTFontSpecWithoutCascadeListIsNamedCTFont() {
        let attributes = [kCTFontNameAttribute: "Neucha"] as CFDictionary
        let expected = Font(CTFontCreateWithFontDescriptor(CTFontDescriptorCreateWithAttributes(attributes), 17, nil))
        XCTAssertEqual(msuiModFont("ctfont:Neucha:17:"), expected)
        XCTAssertNotEqual(msuiModFont("ctfont:Neucha:17:"), msuiModFont("ctfont:Neucha:17:AppleSDGothicNeo-Bold"))
    }
}
