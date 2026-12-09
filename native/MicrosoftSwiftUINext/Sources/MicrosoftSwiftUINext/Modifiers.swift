import SwiftUI
import CoreText
#if canImport(UIKit)
import UIKit
#elseif canImport(AppKit)
import AppKit
#endif

// The ordered SwiftUI modifier chain. C# gives each node a list of NXTModifier objects in call
// order. NextModifierChain applies them to the view in the same order, so `.padding(20)
// .background(.red)` in C# is `.padding(20).background(.red)` in SwiftUI. Each generated
// modifier (Views.g.swift, from the schema "modifiers") is one SwiftUI call and adds no behavior.

/// One SwiftUI view modifier with its arguments. The generator writes one subclass per modifier.
@objc(NXTModifier)
open class NXTModifier: NSObject {
    @MainActor
    open func apply(_ content: AnyView) -> AnyView { content }
}

/// A node that carries an ordered list of SwiftUI modifiers.
@MainActor
/// Public because public generated models conform to it; it is for generated code only.
public protocol NXTModifiable: AnyObject {
    var modifiers: [NXTModifier] { get }
}

/// Applies the modifiers of a node to its view, first to last. The body reads `model.modifiers`,
/// so a new list from C# draws the view again.
@_spi(NextGenerated)
public struct NextModifierChain<Model: NXTModifiable>: View {
    let model: Model
    let content: AnyView

    public init(model: Model, content: AnyView) {
        self.model = model
        self.content = content
    }

    public var body: some View {
        let _ = nextCountBody((model as? NXTNode)?.key ?? "", layer: "chain")
        return model.modifiers.reduce(content) { view, modifier in modifier.apply(view) }
    }
}

// MARK: Spec parsers. The C# value types (ModifierValues.cs) write these strings.

func nextModUnitPoint(_ spec: String) -> UnitPoint {
    let values = spec.split(separator: ",", omittingEmptySubsequences: false)
    guard values.count == 2, let x = Double(values[0]), let y = Double(values[1]),
          x.isFinite, y.isFinite else { preconditionFailure("Invalid unit point spec") }
    return UnitPoint(x: x, y: y)
}

func nextModAnimation(_ spec: String) -> Animation {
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

func nextModTransition(_ spec: String) -> AnyTransition {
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

private let nextNamedColors: [String: Color] = [
    "red": .red, "orange": .orange, "yellow": .yellow, "green": .green, "mint": .mint, "teal": .teal,
    "cyan": .cyan, "blue": .blue, "indigo": .indigo, "purple": .purple, "pink": .pink, "brown": .brown,
    "white": .white, "gray": .gray, "black": .black, "clear": .clear, "primary": .primary,
    "secondary": .secondary, "accentColor": .accentColor,
]

/// A color spec: a SwiftUI color name, "#RRGGBB[AA]", "rgb:r,g,b,a" (sRGB 0...1),
/// "dynamic:<light>|<dark>" or "op:<opacity>:<color>". An invalid spec is clear.
func nextModColor(_ spec: String) -> Color {
    if let named = nextNamedColors[spec] { return named }
    if spec.hasPrefix("#") { return Color(nextHex: spec) ?? .clear }
    if spec.hasPrefix("rgb:") {
        let parts = spec.dropFirst(4).split(separator: ",").compactMap { Double($0) }
        guard parts.count == 4 else { return .clear }
        return Color(.sRGB, red: parts[0], green: parts[1], blue: parts[2], opacity: parts[3])
    }
    if spec.hasPrefix("op:") {
        let rest = spec.dropFirst(3)
        guard let colon = rest.firstIndex(of: ":"), let opacity = Double(rest[..<colon]) else { return .clear }
        return nextModColor(String(rest[rest.index(after: colon)...])).opacity(opacity)
    }
    if spec.hasPrefix("dynamic:") {
        let pair = spec.dropFirst(8).split(separator: "|", maxSplits: 1).map(String.init)
        guard pair.count == 2 else { return .clear }
        let light = nextModColor(pair[0]), dark = nextModColor(pair[1])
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
func nextModShapeStyle(_ spec: String) -> AnyShapeStyle {
    if spec.hasPrefix("linear:") { return AnyShapeStyle(nextModLinearGradient(spec)) }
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
    return AnyShapeStyle(nextModColor(spec))
}

private struct NextLinearGradientSpec: Decodable {
    struct Stop: Decodable { let color: String; let location: Double }
    let colors: [String]?
    let stops: [Stop]?
    let start: [Double]
    let end: [Double]
}

func nextModLinearGradient(_ spec: String) -> LinearGradient {
    do {
        let value = try JSONDecoder().decode(NextLinearGradientSpec.self, from: Data(spec.dropFirst(7).utf8))
        precondition(value.start.count == 2 && value.end.count == 2, "Invalid gradient endpoints")
        let gradient: Gradient
        if let stops = value.stops {
            gradient = Gradient(stops: stops.map { .init(color: nextModColor($0.color), location: $0.location) })
        } else if let colors = value.colors {
            gradient = Gradient(colors: colors.map(nextModColor))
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

private func nextModDesign(_ name: Substring?) -> Font.Design? {
    switch name {
    case "default": return .default
    case "serif": return .serif
    case "rounded": return .rounded
    case "monospaced": return .monospaced
    default: return nil
    }
}

private func nextModTextStyle(_ name: Substring) -> Font.TextStyle {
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
func nextModFont(_ spec: String) -> Font {
    let parts = spec.split(separator: ";")
    guard let head = parts.first else { return .body }
    let fields = head.split(separator: ":", omittingEmptySubsequences: false)
    var font: Font
    switch fields.first {
    case "style":
        let style = nextModTextStyle(fields.count > 1 ? fields[1] : "body")
        let design = nextModDesign(fields.count > 2 ? fields[2] : nil)
        font = design.map { .system(style, design: $0) } ?? .system(style)
    case "system":
        let size = CGFloat(Double(fields.count > 1 ? String(fields[1]) : "") ?? 17)
        let design = nextModDesign(fields.count > 2 ? fields[2] : nil)
        font = design.map { .system(size: size, design: $0) } ?? .system(size: size)
    case "custom" where fields.count >= 3:
        let size = CGFloat(Double(String(fields[2])) ?? 17)
        font = fields.count > 3
            ? .custom(String(fields[1]), size: size, relativeTo: nextModTextStyle(fields[3]))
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
            if option.hasPrefix("weight=") { font = font.weight(nextEnumFontWeight(String(option.dropFirst(7)))) }
        }
    }
    return font
}

private func nextModCornerStyle(_ fields: [Substring], at index: Int) -> RoundedCornerStyle? {
    guard fields.count > index else { return nil }
    switch fields[index] {
    case "circular": return .circular
    case "continuous": return .continuous
    default: return nil
    }
}

/// The shape for a shape spec: "rect", "rounded:<radius>[:<style>]", "capsule", "circle", "ellipse"
/// or "uneven:<topLeading>,<bottomLeading>,<bottomTrailing>,<topTrailing>[:<style>]".
private func nextShape(_ spec: String) -> any InsettableShape {
    let fields = spec.split(separator: ":", omittingEmptySubsequences: false)
    switch fields.first {
    case "rounded":
        let radius = CGFloat(Double(fields.count > 1 ? String(fields[1]) : "") ?? 0)
        if let style = nextModCornerStyle(fields, at: 2) {
            return RoundedRectangle(cornerRadius: radius, style: style)
        }
        return RoundedRectangle(cornerRadius: radius)
    case "capsule": return Capsule()
    case "circle": return Circle()
    case "ellipse": return Ellipse()
    case "uneven":
        let radii = (fields.count > 1 ? fields[1] : "").split(separator: ",").map { CGFloat(Double($0) ?? 0) }
        let value = { (index: Int) in radii.count > index ? radii[index] : 0 }
        if let style = nextModCornerStyle(fields, at: 2) {
            return UnevenRoundedRectangle(topLeadingRadius: value(0), bottomLeadingRadius: value(1),
                                          bottomTrailingRadius: value(2), topTrailingRadius: value(3),
                                          style: style)
        }
        return UnevenRoundedRectangle(topLeadingRadius: value(0), bottomLeadingRadius: value(1),
                                      bottomTrailingRadius: value(2), topTrailingRadius: value(3))
    default: return Rectangle()
    }
}

private func nextAnyShape<S: InsettableShape>(_ shape: S) -> AnyShape { AnyShape(shape) }

func nextModShape(_ spec: String) -> AnyShape {
    nextAnyShape(nextShape(spec))
}

@MainActor
private func nextShapeView<S: InsettableShape>(_ shape: S, _ kind: Substring, _ width: CGFloat,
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
func nextModShapeView(_ spec: String) -> AnyView {
    let head = spec.split(separator: ";", maxSplits: 1, omittingEmptySubsequences: false)
    guard head.count == 2 else { return AnyView(EmptyView()) }
    if head[0] == "shadow" {
        let parts = head[1].split(separator: ";", maxSplits: 2, omittingEmptySubsequences: false).map(String.init)
        let values = parts.first?.split(separator: ",").compactMap { Double($0) } ?? []
        guard parts.count == 3, values.count == 3 else { return AnyView(EmptyView()) }
        let color = parts[1].isEmpty ? Color(.sRGBLinear, white: 0, opacity: 0.33) : nextModColor(parts[1])
        return AnyView(nextModShapeView(parts[2]).shadow(color: color, radius: values[0], x: values[1], y: values[2]))
    }
    if head[0] == "fill" {
        let parts = head[1].split(separator: ";", maxSplits: 1, omittingEmptySubsequences: false).map(String.init)
        guard parts.count == 2 else { return AnyView(EmptyView()) }
        return nextShapeView(nextShape(parts[1]), "fill", 0, nextModShapeStyle(parts[0]))
    }
    let parts = head[1].split(separator: ";", maxSplits: 2, omittingEmptySubsequences: false).map(String.init)
    guard parts.count == 3 else { return AnyView(EmptyView()) }
    return nextShapeView(nextShape(parts[2]), head[0], CGFloat(Double(parts[0]) ?? 1), nextModShapeStyle(parts[1]))
}

/// An EdgeInsets spec: "<top>,<leading>,<bottom>,<trailing>".
func nextModEdgeInsets(_ spec: String) -> EdgeInsets {
    let values = spec.split(separator: ",").map { CGFloat(Double($0) ?? 0) }
    let value = { (index: Int) in values.count > index ? values[index] : 0 }
    return EdgeInsets(top: value(0), leading: value(1), bottom: value(2), trailing: value(3))
}

/// The C# EdgeSet flags: top 1, leading 2, bottom 4, trailing 8.
func nextModEdges(_ value: Int) -> Edge.Set {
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
    @ViewBuilder func nextModLineHeight(_ spec: String?) -> some View {
        if #available(iOS 26.0, macOS 26.0, *) {
            lineHeight(spec.map(nextModLineHeightValue))
        } else {
            self
        }
    }
}

@available(iOS 26.0, macOS 26.0, *)
func nextModLineHeightValue(_ spec: String) -> AttributedString.LineHeight {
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
    func nextKeyboardType(_ type: UIKeyboardType) -> some View { keyboardType(type) }
}
#else
enum NextNoKeyboardType { case `default` }
extension View {
    func nextKeyboardType(_ type: NextNoKeyboardType) -> some View { self }
}
#endif
