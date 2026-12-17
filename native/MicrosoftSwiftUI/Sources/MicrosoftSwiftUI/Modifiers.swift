import SwiftUI
import CoreText
#if canImport(UIKit)
import UIKit
#elseif canImport(AppKit)
import AppKit
#endif

// The ordered SwiftUI modifier chain. C# gives each node a list of MSUIModifier objects in call
// order. SwiftUIModifierChain applies them to the view in the same order, so `.padding(20)
// .background(.red)` in C# is `.padding(20).background(.red)` in SwiftUI. Each generated
// modifier (Views.g.swift, from the schema "modifiers") is one SwiftUI call and adds no behavior.

/// One SwiftUI view modifier with its arguments. The generator writes one subclass per modifier.
@objc(MSUIModifier)
open class MSUIModifier: NSObject {
    @MainActor
    open func apply(_ content: AnyView) -> AnyView { content }
}

/// A node that carries an ordered list of SwiftUI modifiers.
@MainActor
/// Public because public generated models conform to it; it is for generated code only.
public protocol MSUIModifiable: AnyObject {
    var modifiers: [MSUIModifier] { get }
}

/// Applies the modifiers of a node to its view, first to last. The body reads `model.modifiers`,
/// so a new list from C# draws the view again.
@_spi(SwiftUIGenerated)
public struct SwiftUIModifierChain<Model: MSUIModifiable>: View {
    let model: Model
    let content: AnyView

    public init(model: Model, content: AnyView) {
        self.model = model
        self.content = content
    }

    public var body: some View {
        let _ = msuiCountBody((model as? MSUINode)?.key ?? "", layer: "chain")
        return model.modifiers.reduce(content) { view, modifier in modifier.apply(view) }
    }
}

// MARK: Spec parsers. The C# value types (ModifierValues.cs) write these strings.

func msuiModUnitPoint(_ spec: String) -> UnitPoint {
    let values = spec.split(separator: ",", omittingEmptySubsequences: false)
    guard values.count == 2, let x = Double(values[0]), let y = Double(values[1]),
          x.isFinite, y.isFinite else { preconditionFailure("Invalid unit point spec") }
    return UnitPoint(x: x, y: y)
}

func msuiModAnimation(_ spec: String) -> Animation {
    let segments = spec.split(separator: ";").map { $0.split(separator: ":").map(String.init) }
    guard let head = segments.first, let kind = head.first else { preconditionFailure("Empty animation spec") }
    var animation: Animation
    switch kind {
    case "default": animation = .default
    case "linear": animation = .linear(duration: Double(head[1])!)
    case "easeIn": animation = .easeIn(duration: Double(head[1])!)
    case "easeOut": animation = .easeOut(duration: Double(head[1])!)
    case "easeInOut": animation = .easeInOut(duration: Double(head[1])!)
    case "spring" where head.count == 1: animation = .spring()
    case "spring":
        animation = .spring(response: Double(head[1])!, dampingFraction: Double(head[2])!, blendDuration: Double(head[3])!)
    default: preconditionFailure("Unknown animation spec: \(spec)")
    }
    for operation in segments.dropFirst() {
        switch operation[0] {
        case "delay": animation = animation.delay(Double(operation[1])!)
        case "speed": animation = animation.speed(Double(operation[1])!)
        case "forever": animation = animation.repeatForever(autoreverses: operation[1] == "1")
        case "repeat": animation = animation.repeatCount(Int(operation[1])!, autoreverses: operation[2] == "1")
        default: preconditionFailure("Unknown animation operation: \(operation)")
        }
    }
    return animation
}

func msuiModTransition(_ spec: String) -> AnyTransition {
    let transitions = spec.split(separator: "|").map { part -> AnyTransition in
        switch part {
        case "identity": return .identity
        case "opacity": return .opacity
        case "slide": return .slide
        case "scale": return .scale
        case "move:top": return .move(edge: .top)
        case "move:leading": return .move(edge: .leading)
        case "move:bottom": return .move(edge: .bottom)
        case "move:trailing": return .move(edge: .trailing)
        default: preconditionFailure("Unknown transition spec: \(part)")
        }
    }
    guard let first = transitions.first else { preconditionFailure("Empty transition spec") }
    return transitions.dropFirst().reduce(first) { $0.combined(with: $1) }
}

private let msuiNamedColors: [String: Color] = [
    "red": .red, "orange": .orange, "yellow": .yellow, "green": .green, "mint": .mint, "teal": .teal,
    "cyan": .cyan, "blue": .blue, "indigo": .indigo, "purple": .purple, "pink": .pink, "brown": .brown,
    "white": .white, "gray": .gray, "black": .black, "clear": .clear, "primary": .primary,
    "secondary": .secondary, "accentColor": .accentColor,
]

/// A color spec: a SwiftUI color name, "#RRGGBB[AA]", "rgb:r,g,b,a" (sRGB 0...1),
/// "dynamic:<light>|<dark>" or "op:<opacity>:<color>". An invalid spec is clear.
func msuiModColor(_ spec: String) -> Color {
    if let named = msuiNamedColors[spec] { return named }
    if spec.hasPrefix("#") { return Color(msuiHex: spec) ?? .clear }
    if spec.hasPrefix("rgb:") {
        let parts = spec.dropFirst(4).split(separator: ",").compactMap { Double($0) }
        guard parts.count == 4 else { return .clear }
        return Color(.sRGB, red: parts[0], green: parts[1], blue: parts[2], opacity: parts[3])
    }
    if spec.hasPrefix("op:") {
        let rest = spec.dropFirst(3)
        guard let colon = rest.firstIndex(of: ":"), let opacity = Double(rest[..<colon]) else { return .clear }
        return msuiModColor(String(rest[rest.index(after: colon)...])).opacity(opacity)
    }
    if spec.hasPrefix("dynamic:") {
        let pair = spec.dropFirst(8).split(separator: "|", maxSplits: 1).map(String.init)
        guard pair.count == 2 else { return .clear }
        let light = msuiModColor(pair[0]), dark = msuiModColor(pair[1])
        #if canImport(UIKit)
        return Color(UIColor { traits in
            UIColor(traits.userInterfaceStyle == .dark ? dark : light)
        })
        #elseif canImport(AppKit)
        return Color(NSColor(name: nil) { appearance in
            NSColor(appearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua ? dark : light)
        })
        #else
        return light
        #endif
    }
    return .clear
}

/// A shape style spec: a color spec, "style:<name>" (the hierarchical and semantic styles) or
/// "material:<name>".
func msuiModShapeStyle(_ spec: String) -> AnyShapeStyle {
    if spec.hasPrefix("linear:") { return AnyShapeStyle(msuiModLinearGradient(spec)) }
    if spec.hasPrefix("style:") {
        switch spec.dropFirst(6) {
        case "primary": return AnyShapeStyle(.primary)
        case "secondary": return AnyShapeStyle(.secondary)
        case "tertiary": return AnyShapeStyle(.tertiary)
        case "quaternary": return AnyShapeStyle(.quaternary)
        case "quinary": return AnyShapeStyle(.quinary)
        case "tint": return AnyShapeStyle(.tint)
        case "foreground": return AnyShapeStyle(.foreground)
        case "background": return AnyShapeStyle(.background)
        case "separator": return AnyShapeStyle(.separator)
        default: return AnyShapeStyle(.clear)
        }
    }
    if spec.hasPrefix("material:") {
        switch spec.dropFirst(9) {
        case "ultraThin": return AnyShapeStyle(.ultraThinMaterial)
        case "thin": return AnyShapeStyle(.thinMaterial)
        case "thick": return AnyShapeStyle(.thickMaterial)
        case "ultraThick": return AnyShapeStyle(.ultraThickMaterial)
        case "bar": return AnyShapeStyle(.bar)
        default: return AnyShapeStyle(.regularMaterial)
        }
    }
    return AnyShapeStyle(msuiModColor(spec))
}

private struct SwiftUILinearGradientSpec: Decodable {
    struct Stop: Decodable { let color: String; let location: Double }
    let colors: [String]?
    let stops: [Stop]?
    let start: [Double]
    let end: [Double]
}

func msuiModLinearGradient(_ spec: String) -> LinearGradient {
    do {
        let value = try JSONDecoder().decode(SwiftUILinearGradientSpec.self, from: Data(spec.dropFirst(7).utf8))
        precondition(value.start.count == 2 && value.end.count == 2, "Invalid gradient endpoints")
        let gradient: Gradient
        if let stops = value.stops {
            gradient = Gradient(stops: stops.map { .init(color: msuiModColor($0.color), location: $0.location) })
        } else if let colors = value.colors {
            gradient = Gradient(colors: colors.map(msuiModColor))
        } else {
            preconditionFailure("Gradient has neither colors nor stops")
        }
        return LinearGradient(gradient: gradient,
                              startPoint: UnitPoint(x: value.start[0], y: value.start[1]),
                              endPoint: UnitPoint(x: value.end[0], y: value.end[1]))
    } catch {
        preconditionFailure("Invalid linear gradient spec: \(error)")
    }
}

private func msuiModDesign(_ name: Substring?) -> Font.Design? {
    switch name {
    case "default": return .default
    case "serif": return .serif
    case "rounded": return .rounded
    case "monospaced": return .monospaced
    default: return nil
    }
}

private func msuiModTextStyle(_ name: Substring) -> Font.TextStyle {
    switch name {
    case "largeTitle": return .largeTitle
    case "title": return .title
    case "title2": return .title2
    case "title3": return .title3
    case "headline": return .headline
    case "subheadline": return .subheadline
    case "callout": return .callout
    case "footnote": return .footnote
    case "caption": return .caption
    case "caption2": return .caption2
    default: return .body
    }
}

/// A font spec: "style:<textStyle>[:<design>]", "system:<size>[:<design>]",
/// "custom:<name>:<size>[:<relativeTo>]", "fixed:<name>:<size>" or
/// "ctfont:<name>:<size>:<cascade name>,<cascade name>", then options after ";":
/// "weight=<weight>", "bold", "italic", "monospacedDigit", "monospaced".
func msuiModFont(_ spec: String) -> Font {
    let parts = spec.split(separator: ";")
    guard let head = parts.first else { return .body }
    let fields = head.split(separator: ":", omittingEmptySubsequences: false)
    var font: Font
    switch fields.first {
    case "style":
        let style = msuiModTextStyle(fields.count > 1 ? fields[1] : "body")
        let design = msuiModDesign(fields.count > 2 ? fields[2] : nil)
        font = design.map { .system(style, design: $0) } ?? .system(style)
    case "system":
        let size = CGFloat(Double(fields.count > 1 ? String(fields[1]) : "") ?? 17)
        let design = msuiModDesign(fields.count > 2 ? fields[2] : nil)
        font = design.map { .system(size: size, design: $0) } ?? .system(size: size)
    case "custom" where fields.count >= 3:
        let size = CGFloat(Double(String(fields[2])) ?? 17)
        font = fields.count > 3
            ? .custom(String(fields[1]), size: size, relativeTo: msuiModTextStyle(fields[3]))
            : .custom(String(fields[1]), size: size)
    case "fixed" where fields.count >= 3:
        font = .custom(String(fields[1]), fixedSize: CGFloat(Double(String(fields[2])) ?? 17))
    case "ctfont" where fields.count >= 4:
        let size = CGFloat(Double(String(fields[2])) ?? 17)
        let cascade = fields[3].split(separator: ",").map {
            CTFontDescriptorCreateWithNameAndSize(String($0) as CFString, size)
        }
        var attributes: [CFString: Any] = [kCTFontNameAttribute: String(fields[1])]
        if !cascade.isEmpty { attributes[kCTFontCascadeListAttribute] = cascade }
        let descriptor = CTFontDescriptorCreateWithAttributes(attributes as CFDictionary)
        font = Font(CTFontCreateWithFontDescriptor(descriptor, size, nil))
    default:
        font = .body
    }
    for option in parts.dropFirst() {
        switch option {
        case "bold": font = font.bold()
        case "italic": font = font.italic()
        case "monospacedDigit": font = font.monospacedDigit()
        case "monospaced": font = font.monospaced()
        default:
            if option.hasPrefix("weight=") { font = font.weight(msuiEnumFontWeight(String(option.dropFirst(7)))) }
        }
    }
    return font
}

private func msuiModCornerStyle(_ fields: [Substring], at index: Int) -> RoundedCornerStyle? {
    guard fields.count > index else { return nil }
    switch fields[index] {
    case "circular": return .circular
    case "continuous": return .continuous
    default: return nil
    }
}

/// The shape for a shape spec: "rect", "rounded:<radius>[:<style>]", "capsule", "circle", "ellipse"
/// or "uneven:<topLeading>,<bottomLeading>,<bottomTrailing>,<topTrailing>[:<style>]".
private func msuiShape(_ spec: String) -> any InsettableShape {
    let fields = spec.split(separator: ":", omittingEmptySubsequences: false)
    switch fields.first {
    case "rounded":
        let radius = CGFloat(Double(fields.count > 1 ? String(fields[1]) : "") ?? 0)
        if let style = msuiModCornerStyle(fields, at: 2) {
            return RoundedRectangle(cornerRadius: radius, style: style)
        }
        return RoundedRectangle(cornerRadius: radius)
    case "capsule": return Capsule()
    case "circle": return Circle()
    case "ellipse": return Ellipse()
    case "uneven":
        let radii = (fields.count > 1 ? fields[1] : "").split(separator: ",").map { CGFloat(Double($0) ?? 0) }
        let value = { (index: Int) in radii.count > index ? radii[index] : 0 }
        if let style = msuiModCornerStyle(fields, at: 2) {
            return UnevenRoundedRectangle(topLeadingRadius: value(0), bottomLeadingRadius: value(1),
                                          bottomTrailingRadius: value(2), topTrailingRadius: value(3),
                                          style: style)
        }
        return UnevenRoundedRectangle(topLeadingRadius: value(0), bottomLeadingRadius: value(1),
                                      bottomTrailingRadius: value(2), topTrailingRadius: value(3))
    default: return Rectangle()
    }
}

private func msuiAnyShape<S: InsettableShape>(_ shape: S) -> AnyShape { AnyShape(shape) }

func msuiModShape(_ spec: String) -> AnyShape {
    msuiAnyShape(msuiShape(spec))
}

@MainActor
private func msuiShapeView<S: InsettableShape>(_ shape: S, _ kind: Substring, _ width: CGFloat,
                                               _ style: AnyShapeStyle) -> AnyView {
    switch kind {
    case "fill": return AnyView(shape.fill(style))
    case "stroke": return AnyView(shape.stroke(style, lineWidth: width))
    case "strokeBorder": return AnyView(shape.strokeBorder(style, lineWidth: width))
    default: return AnyView(EmptyView())
    }
}

/// A shape view spec: "fill;<style>;<shape>", "stroke;<lineWidth>;<style>;<shape>" or
/// "strokeBorder;<lineWidth>;<style>;<shape>", or "shadow;<radius>,<x>,<y>;<color>;<shape view>".
@MainActor
func msuiModShapeView(_ spec: String) -> AnyView {
    let head = spec.split(separator: ";", maxSplits: 1, omittingEmptySubsequences: false)
    guard head.count == 2 else { return AnyView(EmptyView()) }
    if head[0] == "shadow" {
        let parts = head[1].split(separator: ";", maxSplits: 2, omittingEmptySubsequences: false).map(String.init)
        let values = parts.first?.split(separator: ",").compactMap { Double($0) } ?? []
        guard parts.count == 3, values.count == 3 else { return AnyView(EmptyView()) }
        let color = parts[1].isEmpty ? Color(.sRGBLinear, white: 0, opacity: 0.33) : msuiModColor(parts[1])
        return AnyView(msuiModShapeView(parts[2]).shadow(color: color, radius: values[0], x: values[1], y: values[2]))
    }
    if head[0] == "fill" {
        let parts = head[1].split(separator: ";", maxSplits: 1, omittingEmptySubsequences: false).map(String.init)
        guard parts.count == 2 else { return AnyView(EmptyView()) }
        return msuiShapeView(msuiShape(parts[1]), "fill", 0, msuiModShapeStyle(parts[0]))
    }
    let parts = head[1].split(separator: ";", maxSplits: 2, omittingEmptySubsequences: false).map(String.init)
    guard parts.count == 3 else { return AnyView(EmptyView()) }
    return msuiShapeView(msuiShape(parts[2]), head[0], CGFloat(Double(parts[0]) ?? 1), msuiModShapeStyle(parts[1]))
}

/// An EdgeInsets spec: "<top>,<leading>,<bottom>,<trailing>".
func msuiModEdgeInsets(_ spec: String) -> EdgeInsets {
    let values = spec.split(separator: ",").map { CGFloat(Double($0) ?? 0) }
    let value = { (index: Int) in values.count > index ? values[index] : 0 }
    return EdgeInsets(top: value(0), leading: value(1), bottom: value(2), trailing: value(3))
}

/// The C# EdgeSet flags: top 1, leading 2, bottom 4, trailing 8.
func msuiModEdges(_ value: Int) -> Edge.Set {
    var edges: Edge.Set = []
    if value & 1 != 0 { edges.insert(.top) }
    if value & 2 != 0 { edges.insert(.leading) }
    if value & 4 != 0 { edges.insert(.bottom) }
    if value & 8 != 0 { edges.insert(.trailing) }
    return edges
}

extension View {
    /// `.lineHeight(_:)` exists on iOS 26 and macOS 26 or later. Earlier systems keep the view unchanged,
    /// as Swift code with `if #available` does.
    @ViewBuilder func msuiModLineHeight(_ spec: String?) -> some View {
        if #available(iOS 26.0, macOS 26.0, *) {
            lineHeight(spec.map(msuiModLineHeightValue))
        } else {
            self
        }
    }
}

extension View {
    /// The ArrangementView part modifiers exist on iOS 27.1 and macOS 27.1 or later. Earlier systems
    /// keep the view unchanged, as Swift code with `if #available` does.
    @ViewBuilder func msuiModSplitArrangementLayoutRatio(_ ratio: CGFloat?) -> some View {
        if #available(iOS 27.1, macOS 27.1, *) {
            splitArrangementLayoutRatio(ratio)
        } else {
            self
        }
    }

    @ViewBuilder func msuiModSplitArrangementLayoutRatio(
        minHorizontal: CGFloat?, idealHorizontal: CGFloat?, maxHorizontal: CGFloat?,
        minVertical: CGFloat?, idealVertical: CGFloat?, maxVertical: CGFloat?
    ) -> some View {
        if #available(iOS 27.1, macOS 27.1, *) {
            splitArrangementLayoutRatio(
                minHorizontal: minHorizontal, idealHorizontal: idealHorizontal, maxHorizontal: maxHorizontal,
                minVertical: minVertical, idealVertical: idealVertical, maxVertical: maxVertical)
        } else {
            self
        }
    }

    /// The hinge's status as a name, for a callback: "" when the device reports no hinge.
    @ViewBuilder func msuiModOnHingeChange(_ action: @escaping (String) -> Void) -> some View {
        if #available(iOS 27.1, macOS 27.1, *) {
            onHingeChange { _, context in
                switch context.hinge?.status {
                case .some(.closed): action("closed")
                case .some(.partiallyOpen): action("partiallyOpen")
                case .some(.fullyOpen): action("fullyOpen")
                default: action("")
                }
            }
        } else {
            self
        }
    }

    @ViewBuilder func msuiModSplitArrangementLayoutSize(
        minWidth: CGFloat?, idealWidth: CGFloat?, maxWidth: CGFloat?,
        minHeight: CGFloat?, idealHeight: CGFloat?, maxHeight: CGFloat?
    ) -> some View {
        if #available(iOS 27.1, macOS 27.1, *) {
            splitArrangementLayoutSize(
                minWidth: minWidth, idealWidth: idealWidth, maxWidth: maxWidth,
                minHeight: minHeight, idealHeight: idealHeight, maxHeight: maxHeight)
        } else {
            self
        }
    }

    @ViewBuilder func msuiModOverlayArrangementEdge(_ edge: HorizontalEdge) -> some View {
        if #available(iOS 27.1, macOS 27.1, *) {
            overlayArrangementEdge(edge)
        } else {
            self
        }
    }
}

@available(iOS 26.0, macOS 26.0, *)
func msuiModLineHeightValue(_ spec: String) -> AttributedString.LineHeight {
    let fields = spec.split(separator: ":")
    let value = CGFloat(Double(fields.count > 1 ? String(fields[1]) : "") ?? 1)
    switch fields.first {
    case "variable": return .variable
    case "tight": return .tight
    case "loose": return .loose
    case "multiple": return .multiple(factor: value)
    case "leading": return .leading(increase: value)
    case "exact": return .exact(points: value)
    default: return .normal
    }
}

// keyboardType(_:) exists only on iOS. On macOS the generated modifier compiles only its first case
// (.default) and applies no change, as macOS SwiftUI has no keyboardType modifier.
#if os(iOS)
extension View {
    func msuiKeyboardType(_ type: UIKeyboardType) -> some View { keyboardType(type) }
}
#else
enum SwiftUINoKeyboardType { case `default` }
extension View {
    func msuiKeyboardType(_ type: SwiftUINoKeyboardType) -> some View { self }
}
#endif

/// The scroll-direction action of an onScrollDirectionChange above a Scroll. The scroll modifiers
/// read the geometry of the ScrollView they are on, so the Scroll applies the reader itself.
struct SwiftUIScrollDirectionAction {
    let action: (Bool) -> Void
}

extension EnvironmentValues {
    @Entry var msuiScrollDirectionAction: SwiftUIScrollDirectionAction?
}

struct SwiftUIScrollDirectionHost: ViewModifier {
    @Environment(\.msuiScrollDirectionAction) private var direction

    func body(content: Content) -> some View {
        if let direction {
            content.modifier(SwiftUIScrollDirectionReader(action: direction.action))
        } else {
            content
        }
    }
}

/// Reports the direction a person scrolls, once each time it changes: true toward the end, false
/// toward the start or at the top. Scrolls by the app (an animated scrollTo) are not reported.
struct SwiftUIScrollDirectionReader: ViewModifier {
    let action: (Bool) -> Void
    @State private var last: CGFloat = 0
    @State private var towardEnd: Bool?
    @State private var byPerson = false

    func body(content: Content) -> some View {
        content
            .onScrollPhaseChange { _, phase in
                byPerson = phase == .interacting || phase == .decelerating
            }
            .onScrollGeometryChange(for: CGFloat.self, of: { $0.contentOffset.y + $0.contentInsets.top }) { _, offset in
                let delta = offset - last
                var next: Bool?
                if offset <= 0 {
                    next = false
                } else if byPerson && abs(delta) >= 12 {
                    next = delta > 0
                }
                if offset <= 0 || abs(delta) >= 12 {
                    last = offset
                }
                if let next, next != towardEnd {
                    towardEnd = next
                    action(next)
                }
            }
    }
}
