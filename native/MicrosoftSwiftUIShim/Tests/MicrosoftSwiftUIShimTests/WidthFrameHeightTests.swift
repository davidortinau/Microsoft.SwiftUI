import SwiftUI
import XCTest
@testable import MicrosoftSwiftUIShim

/// A maximum width that keeps the child's height (0.1.0-preview.78, SentenceStudio issue 469).
/// SwiftUI's `frame(maxWidth:)` sets nothing in height and places its child in the child's own
/// measured height. A column placed that way gives its least flexible child an equal share of
/// that height first: a child that is high and hardly flexible (a fixed block over a text that
/// wraps) beside a more flexible one gets less than it measured, and its text loses a line.
/// The bridge's fill-width is a layout of its own that places the child in the height the
/// layout was offered, and is otherwise what the frame was. `frame(width:)` does not have the
/// fault, and stays SwiftUI's.
final class WidthFrameHeightTests: XCTestCase {
    #if canImport(AppKit) && !targetEnvironment(macCatalyst)
    private final class Placed {
        var bounds: [Int: CGRect] = [:]
    }

    /// Reports its one child's size and records where the child is placed.
    private struct PlaceProbe: Layout {
        let placed: Placed
        let index: Int

        func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
            subviews.first?.sizeThatFits(proposal) ?? .zero
        }

        func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews,
                           cache: inout ()) {
            placed.bounds[index] = bounds
            subviews.first?.place(at: bounds.origin, proposal: proposal)
        }
    }

    private static let short = "A short line that wraps once here"
    private static let long = "A much longer paragraph that goes on for several lines in a narrow "
        + "column, because the column is only two hundred points wide and the words keep coming."

    private enum Column: CaseIterable {
        /// Two texts of different lengths: never squeezed, whatever the frame.
        case twoTexts
        /// A 200 point block over the first text, above the second text: the first child is
        /// higher than half the column and less flexible than the second.
        case blockOverTextAboveText
    }

    @MainActor
    private func host(_ root: some View, width: CGFloat = 200, height: CGFloat = 600) {
        let host = NSHostingView(rootView: root)
        host.frame = CGRect(x: 0, y: 0, width: width, height: height)
        host.layoutSubtreeIfNeeded()
        if let bitmap = host.bitmapImageRepForCachingDisplay(in: host.bounds) {
            host.cacheDisplay(in: host.bounds, to: bitmap)
        }
        RunLoop.main.run(until: Date().addingTimeInterval(0.05))
    }

    /// The heights the two texts of a column are placed in, in a host 200 points wide (both
    /// wrap) and 600 high, or inside a `ScrollView` (no height offered), with the column
    /// wrapped as `around` wraps it.
    @MainActor
    private func placedHeights<Wrapped: View>(
        _ column: Column, scrolls: Bool, _ around: (AnyView) -> Wrapped
    ) -> (first: CGFloat, second: CGFloat) {
        let placed = Placed()
        let first = PlaceProbe(placed: placed, index: 0) { Text(Self.short).font(.system(size: 16)) }
        let second = PlaceProbe(placed: placed, index: 1) { Text(Self.long).font(.system(size: 16)) }
        let stack: AnyView
        switch column {
        case .twoTexts:
            stack = AnyView(VStack(spacing: 8) { first; second })
        case .blockOverTextAboveText:
            stack = AnyView(VStack(spacing: 8) {
                VStack(spacing: 0) { Color.gray.frame(height: 200); first }
                second
            })
        }
        let wrapped = around(stack)
        host(scrolls ? AnyView(ScrollView { wrapped }) : AnyView(wrapped))
        return (placed.bounds[0]?.height ?? 0, placed.bounds[1]?.height ?? 0)
    }

    @MainActor
    func testAColumnThatFillsTheWidthKeepsItsChildrensHeights() {
        for column in Column.allCases {
            for scrolls in [false, true] {
                let free = placedHeights(column, scrolls: scrolls) { $0 }
                // Both texts wrap: more than one 16 point line each.
                XCTAssertGreaterThan(free.first, 30)
                XCTAssertGreaterThan(free.second, 60)

                for maxWidth in [CGFloat.infinity, 500, 150] {
                    for alignment in [Alignment.leading, .center, .trailing] {
                        let bridged = placedHeights(column, scrolls: scrolls) {
                            $0.modifier(FillFrame(maxWidth: maxWidth, maxHeight: nil,
                                                  alignment: alignment))
                        }
                        // At 150 points the texts wrap further: compare with the same width.
                        let expected = maxWidth < 200
                            ? placedHeights(column, scrolls: true) { $0.frame(width: maxWidth) }
                            : free
                        XCTAssertEqual(bridged.first, expected.first, accuracy: 0.5,
                                       "\(column) scrolls=\(scrolls) maxWidth=\(maxWidth)")
                        XCTAssertEqual(bridged.second, expected.second, accuracy: 0.5,
                                       "\(column) scrolls=\(scrolls) maxWidth=\(maxWidth)")
                    }
                }
            }
        }
    }

    /// Why the bridge does not use SwiftUI's frame: with a height offered it takes a line
    /// from the text under the block. Two plain texts are never squeezed, and nothing is with
    /// no height offered, which is why no page that scrolls showed it.
    @MainActor
    func testSwiftUIsMaximumWidthFrameTakesALineFromATextUnderABlock() {
        let free = placedHeights(.blockOverTextAboveText, scrolls: false) { $0 }
        let framed = placedHeights(.blockOverTextAboveText, scrolls: false) {
            $0.frame(maxWidth: .infinity)
        }
        XCTAssertLessThan(framed.first, free.first - 10)

        let scrolled = placedHeights(.blockOverTextAboveText, scrolls: true) {
            $0.frame(maxWidth: .infinity)
        }
        XCTAssertEqual(scrolled.first, free.first, accuracy: 0.5)
        let texts = placedHeights(.twoTexts, scrolls: false) { $0.frame(maxWidth: .infinity) }
        XCTAssertEqual(texts.first, free.first, accuracy: 0.5)
    }

    /// `frame(width:)` places its child in the height it was offered, so the bridge's fixed
    /// width stays that frame.
    @MainActor
    func testAColumnOfAFixedWidthKeepsItsChildrensHeights() {
        for column in Column.allCases {
            for scrolls in [false, true] {
                let free = placedHeights(column, scrolls: scrolls) { $0 }
                let fixed = placedHeights(column, scrolls: scrolls) {
                    $0.modifier(FixedWidthFrame(width: 200, alignment: .center))
                }
                XCTAssertEqual(fixed.first, free.first, accuracy: 0.5, "\(column) scrolls=\(scrolls)")
                XCTAssertEqual(fixed.second, free.second, accuracy: 0.5, "\(column) scrolls=\(scrolls)")
            }
        }
    }

    /// In size the layout is what `frame(maxWidth:)` was: as wide as the width offered up to
    /// the maximum, not narrower than the child, the child's width with none offered, and the
    /// child's height. Each is compared with the frame itself around the same text.
    @MainActor
    func testFillingTheWidthIsTheSizeTheFrameWas() {
        let text = Text(Self.short).font(.system(size: 16))
        let word = Text("Unbreakable").font(.system(size: 16)).fixedSize()
        for maxWidth in [CGFloat.infinity, 500, 150, 20] {
            for offered in [CGSize(width: 400, height: 300), CGSize(width: 100, height: 300),
                            CGSize(width: 400, height: 10), CGSize(width: 0, height: 0)] {
                for (name, view) in [("text", AnyView(text)), ("word", AnyView(word))] {
                    let framed = NSHostingController(rootView: view.frame(maxWidth: maxWidth))
                        .sizeThatFits(in: offered)
                    let bridged = NSHostingController(rootView: view.modifier(
                        FillFrame(maxWidth: maxWidth, maxHeight: nil, alignment: .center)))
                        .sizeThatFits(in: offered)
                    XCTAssertEqual(bridged.width, framed.width, accuracy: 0.5,
                                   "\(name) maxWidth=\(maxWidth) offered=\(offered)")
                    XCTAssertEqual(bridged.height, framed.height, accuracy: 0.5,
                                   "\(name) maxWidth=\(maxWidth) offered=\(offered)")
                }
            }
        }
        // With no width offered the layout is as wide as its child, as the frame is.
        let ideal = NSHostingController(rootView: word.fixedSize()).sizeThatFits(in: .zero)
        let unoffered = NSHostingController(rootView: word.modifier(
            FillFrame(maxWidth: .infinity, maxHeight: nil, alignment: .center)).fixedSize())
            .sizeThatFits(in: .zero)
        XCTAssertEqual(unoffered.width, ideal.width, accuracy: 0.5)
        XCTAssertEqual(unoffered.height, ideal.height, accuracy: 0.5)
    }

    /// The child is placed where the frame placed it: at the alignment, in the layout's width.
    @MainActor
    func testFillingTheWidthPlacesTheChildAtTheAlignment() {
        func placedAt<Wrapped: View>(_ around: (AnyView) -> Wrapped) -> CGRect {
            let placed = Placed()
            let probe = PlaceProbe(placed: placed, index: 0) {
                Text("Short").font(.system(size: 16))
            }
            host(around(AnyView(probe)), width: 400, height: 200)
            return placed.bounds[0] ?? .zero
        }
        var seen: [CGFloat] = []
        for alignment in [Alignment.leading, .center, .trailing] {
            let framed = placedAt { $0.frame(maxWidth: .infinity, alignment: alignment) }
            let bridged = placedAt {
                $0.modifier(FillFrame(maxWidth: .infinity, maxHeight: nil, alignment: alignment))
            }
            XCTAssertEqual(bridged.minX, framed.minX, accuracy: 0.5)
            XCTAssertEqual(bridged.minY, framed.minY, accuracy: 0.5)
            XCTAssertEqual(bridged.width, framed.width, accuracy: 0.5)
            XCTAssertEqual(bridged.height, framed.height, accuracy: 0.5)
            seen.append(bridged.minX)
        }
        XCTAssertLessThan(seen[0], seen[1] - 50)
        XCTAssertLessThan(seen[1], seen[2] - 50)
    }

    /// The same through a node, as the app draws it: a column node that fills the width and
    /// not the height is built with the layout, and is the size the frame made it.
    @MainActor
    func testAColumnNodeThatFillsTheWidthIsAsWideAsItIsOffered() {
        func column(fillsWidth: Bool) -> MSUNode {
            let column = MSUBridge.makeNode(kind: "vstack")
            let text = MSUBridge.makeNode(kind: "text")
            text.text = "Short"
            column.insertChild(text, at: 0)
            column.fillsWidth = fillsWidth
            return column
        }
        func size(_ node: MSUNode) -> CGSize {
            NSHostingController(rootView: SwiftUINodeView(node: node))
                .sizeThatFits(in: CGSize(width: 400, height: 1_000))
        }
        let free = size(column(fillsWidth: false))
        let filling = size(column(fillsWidth: true))
        XCTAssertLessThan(free.width, 200)
        XCTAssertEqual(filling.width, 400, accuracy: 0.5)
        XCTAssertEqual(filling.height, free.height, accuracy: 0.5)

        let capped = column(fillsWidth: true)
        capped.maxWidth = 250
        // The surface is 250 wide and the second fill centres it in the width offered.
        XCTAssertEqual(size(capped).width, 400, accuracy: 0.5)
    }
    #endif
}
