import SwiftUI
import XCTest
@testable import MicrosoftSwiftUIShim

/// A minimum height that keeps the child's width (0.1.0-preview.71, SentenceStudio issue 334).
/// SwiftUI's `frame(minHeight:)` places its child in the child's own measured width, and a row
/// placed that way gives its least flexible child an equal share, less than it measured. The
/// bridge's minimum height is a layout of its own that places the child in the width the
/// layout was offered, and is otherwise what the frame was.
final class MinimumHeightWidthTests: XCTestCase {
    #if canImport(AppKit) && !targetEnvironment(macCatalyst)
    private final class Placed {
        var widths: [Int: CGFloat] = [:]
    }

    /// Reports its one child's size and records the width the child is placed in.
    private struct WidthProbe: Layout {
        let placed: Placed
        let index: Int

        func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
            subviews.first?.sizeThatFits(proposal) ?? .zero
        }

        func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews,
                           cache: inout ()) {
            placed.widths[index] = bounds.width
            subviews.first?.place(at: bounds.origin, proposal: proposal)
        }
    }

    /// The widths "Submit" and "I was correct" are placed in, side by side in a host 400
    /// points wide, with the row wrapped as `around` wraps it.
    @MainActor
    private func placedWidths<Wrapped: View>(
        _ around: (AnyView) -> Wrapped
    ) -> (submit: CGFloat, wasCorrect: CGFloat) {
        let placed = Placed()
        let row = HStack(spacing: 8) {
            WidthProbe(placed: placed, index: 0) { Text("Submit").padding(.horizontal, 48) }
            WidthProbe(placed: placed, index: 1) { Text("I was correct").padding(.horizontal, 16) }
        }
        let host = NSHostingView(rootView: around(AnyView(row)))
        host.frame = CGRect(x: 0, y: 0, width: 400, height: 200)
        host.layoutSubtreeIfNeeded()
        if let bitmap = host.bitmapImageRepForCachingDisplay(in: host.bounds) {
            host.cacheDisplay(in: host.bounds, to: bitmap)
        }
        return (placed.widths[0] ?? 0, placed.widths[1] ?? 0)
    }

    @MainActor
    func testARowWithAMinimumHeightKeepsItsChildrensWidths() {
        let free = placedWidths { $0 }
        XCTAssertGreaterThan(free.submit, 96)
        XCTAssertGreaterThan(free.wasCorrect, 32)

        // Why the bridge does not use SwiftUI's frame: it squeezes the wider child.
        let framed = placedWidths { $0.frame(minHeight: 60) }
        XCTAssertLessThan(framed.submit, free.submit - 1)

        let bridged = placedWidths { $0.modifier(MinimumHeightFrame(minHeight: 60)) }
        XCTAssertEqual(bridged.submit, free.submit, accuracy: 0.5)
        XCTAssertEqual(bridged.wasCorrect, free.wasCorrect, accuracy: 0.5)
    }

    @MainActor
    private func size(_ node: MSUNode, offered: CGSize = CGSize(width: 400, height: 1_000)) -> CGSize {
        NSHostingController(rootView: SwiftUINodeView(node: node)).sizeThatFits(in: offered)
    }

    @MainActor
    private func row(_ titles: [String]) -> MSUNode {
        let row = MSUBridge.makeNode(kind: "hstack")
        row.spacing = 8
        for (index, title) in titles.enumerated() {
            let text = MSUBridge.makeNode(kind: "text")
            text.text = title
            row.insertChild(text, at: index)
        }
        return row
    }

    /// In height the layout is what `frame(minHeight:)` was: a lower child is raised to the
    /// minimum, a higher one keeps its height, and neither changes the width.
    @MainActor
    func testTheMinimumHeightIsKeptAndTheWidthIsTheChilds() {
        let free = size(row(["Submit", "I was correct"]))
        let raised = row(["Submit", "I was correct"])
        raised.minimumHeight = 60
        XCTAssertEqual(size(raised).height, 60, accuracy: 0.5)
        XCTAssertEqual(size(raised).width, free.width, accuracy: 0.5)

        let low = row(["Submit", "I was correct"])
        low.minimumHeight = 4
        XCTAssertEqual(size(low).height, free.height, accuracy: 0.5)
        XCTAssertEqual(size(low).width, free.width, accuracy: 0.5)
    }

    /// The app uses an empty stack with a minimum height as a spacer and as a bar of a chart:
    /// it is that high, and no wider than its nothing.
    @MainActor
    func testAnEmptyStackWithAMinimumHeightIsThatHigh() {
        let spacer = MSUBridge.makeNode(kind: "vstack")
        spacer.minimumHeight = 24
        let fitted = size(spacer)
        XCTAssertEqual(fitted.height, 24, accuracy: 0.5)
        XCTAssertEqual(fitted.width, 0, accuracy: 0.5)
    }

    /// Filling the height without the width (0.1.0-preview.72, SentenceStudio issue 389) was
    /// `frame(maxHeight: .infinity)`, which sets nothing in width either and squeezed a row
    /// the same way. It is a layout too now, `FillHeightLayout`.
    @MainActor
    func testARowThatFillsTheHeightKeepsItsChildrensWidths() {
        let free = placedWidths { $0 }

        // Why the bridge does not use SwiftUI's frame: it squeezes the wider child.
        let framed = placedWidths { $0.frame(maxHeight: .infinity) }
        XCTAssertLessThan(framed.submit, free.submit - 1)

        for alignment in [Alignment.leading, .center, .trailing] {
            let bridged = placedWidths {
                $0.modifier(FillFrame(maxWidth: nil, maxHeight: .infinity, alignment: alignment))
            }
            XCTAssertEqual(bridged.submit, free.submit, accuracy: 0.5)
            XCTAssertEqual(bridged.wasCorrect, free.wasCorrect, accuracy: 0.5)
        }
    }

    /// In height the layout is what `frame(maxHeight: .infinity)` was: the row takes the
    /// height it is offered and keeps its own with no height offered, and neither changes the
    /// width. Each is compared with the frame itself around the same row.
    @MainActor
    func testFillingTheHeightTakesTheHeightOfferedAndTheWidthIsTheChilds() {
        let free = size(row(["Submit", "I was correct"]))
        let filling = row(["Submit", "I was correct"])
        filling.fillsHeight = true
        func framed(_ offered: CGSize) -> CGSize {
            NSHostingController(rootView: SwiftUINodeView(node: row(["Submit", "I was correct"]))
                .frame(maxHeight: .infinity)).sizeThatFits(in: offered)
        }

        let offered = CGSize(width: 400, height: 300)
        XCTAssertEqual(size(filling, offered: offered).height, 300, accuracy: 0.5)
        XCTAssertEqual(size(filling, offered: offered).height, framed(offered).height, accuracy: 0.5)
        XCTAssertEqual(size(filling, offered: offered).width, free.width, accuracy: 0.5)

        // Lower than the row: the row keeps its height, as under the frame.
        let low = CGSize(width: 400, height: 4)
        XCTAssertEqual(size(filling, offered: low).height, framed(low).height, accuracy: 0.5)
        XCTAssertEqual(size(filling, offered: low).height, free.height, accuracy: 0.5)
    }

    /// The same through a node, as the app draws it: the width each text is drawn in, read by
    /// the node's own viewport report, is the same in a row that fills the height as in one
    /// that does not. (With `frame(maxHeight: .infinity)` "Submit" was 120 wide, not 139.)
    @MainActor
    func testARowNodeThatFillsTheHeightDrawsItsChildrenAtTheirWidths() {
        func widths(fillsHeight: Bool) -> [Double] {
            var drawn: [Double] = [0, 0]
            let row = MSUBridge.makeNode(kind: "hstack")
            row.spacing = 8
            for (index, (title, side)) in [("Submit", 48.0), ("I was correct", 16.0)].enumerated() {
                let text = MSUBridge.makeNode(kind: "text")
                text.text = title
                text.paddingLeft = side
                text.paddingRight = side
                text.setViewportChangedHandler { width, _ in drawn[index] = width }
                row.insertChild(text, at: index)
            }
            row.fillsHeight = fillsHeight
            let host = NSHostingView(rootView: SwiftUINodeView(node: row))
            host.frame = CGRect(x: 0, y: 0, width: 400, height: 200)
            host.layoutSubtreeIfNeeded()
            if let bitmap = host.bitmapImageRepForCachingDisplay(in: host.bounds) {
                host.cacheDisplay(in: host.bounds, to: bitmap)
            }
            RunLoop.main.run(until: Date().addingTimeInterval(0.2))
            return drawn
        }
        let free = widths(fillsHeight: false)
        let filling = widths(fillsHeight: true)
        XCTAssertGreaterThan(free[0], 96)
        XCTAssertGreaterThan(free[1], 32)
        XCTAssertEqual(filling[0], free[0], accuracy: 0.5)
        XCTAssertEqual(filling[1], free[1], accuracy: 0.5)
    }
    #endif
}
