import Foundation
import ImageIO
import SwiftUI

@objc(NXTNode)
public class NXTNode: NSObject {
    @objc public let key: String

    @objc public init(key: String) {
        self.key = key
        super.init()
    }
}

private enum ApplicationState {
    nonisolated(unsafe) static var root: NXTNode?
    nonisolated(unsafe) static var scenePhaseChanged: ((String) -> Void)?
}

@objc(NXTApplication)
public final class NXTApplication: NSObject {
    @objc(runWithRoot:scenePhaseChanged:)
    public static func run(root: NXTNode, scenePhaseChanged: ((String) -> Void)?) {
        precondition(Thread.isMainThread, "SwiftUI App.main must run on the main thread")
        precondition(ApplicationState.root == nil, "SwiftUI App.main can run only once")
        ApplicationState.root = root
        ApplicationState.scenePhaseChanged = scenePhaseChanged
        MainActor.assumeIsolated {
            NextSwiftUIApplication.main()
        }
    }
}

private struct NextSwiftUIApplication: App {
    @Environment(\.scenePhase) private var scenePhase

    var body: some Scene {
        WindowGroup {
            Group {
                if let root = ApplicationState.root {
                    nextRender(root)
                }
            }
            .onChange(of: scenePhase, initial: true) { _, phase in
                ApplicationState.scenePhaseChanged?(nextScenePhaseName(phase))
            }
        }
    }
}

func nextScenePhaseName(_ phase: ScenePhase) -> String {
    switch phase {
    case .active: return "active"
    case .inactive: return "inactive"
    case .background: return "background"
    @unknown default: return "inactive"
    }
}

// Stable names for dynamic type sizes. C# uses the same names (NextDynamicTypeSize).
let nextDynamicTypeSizes: [(String, DynamicTypeSize)] = [
    ("xSmall", .xSmall), ("small", .small), ("medium", .medium), ("large", .large),
    ("xLarge", .xLarge), ("xxLarge", .xxLarge), ("xxxLarge", .xxxLarge),
    ("accessibility1", .accessibility1), ("accessibility2", .accessibility2),
    ("accessibility3", .accessibility3), ("accessibility4", .accessibility4),
    ("accessibility5", .accessibility5),
]

func nextDynamicTypeName(_ size: DynamicTypeSize) -> String {
    nextDynamicTypeSizes.first { $0.1 == size }?.0 ?? "large"
}

func nextDynamicTypeSize(_ name: String) -> DynamicTypeSize? {
    nextDynamicTypeSizes.first { $0.0 == name }?.1
}

extension Color {
    /// "#RRGGBB" or "#RRGGBBAA". An empty or invalid value is nil.
    init?(nextHex value: String) {
        var text = value.trimmingCharacters(in: .whitespaces)
        if text.hasPrefix("#") { text.removeFirst() }
        guard text.count == 6 || text.count == 8, let number = UInt64(text, radix: 16) else { return nil }
        let rgba = text.count == 6 ? number << 8 | 0xFF : number
        self.init(.sRGB,
                  red: Double(rgba >> 24 & 0xFF) / 255,
                  green: Double(rgba >> 16 & 0xFF) / 255,
                  blue: Double(rgba >> 8 & 0xFF) / 255,
                  opacity: Double(rgba & 0xFF) / 255)
    }

    /// The light or dark value for the current color scheme. An empty dark value uses the light one.
    static func next(_ light: String, _ dark: String, _ scheme: ColorScheme) -> Color? {
        scheme == .dark ? Color(nextHex: dark) ?? Color(nextHex: light) : Color(nextHex: light)
    }
}

extension View {
    // These modifiers keep the same view structure when a role is unset, so a theme change does
    // not replace the subtree (an if/else would reset navigation and text input state below it).
    func nextForeground(_ color: Color?) -> some View {
        foregroundStyle(color.map(AnyShapeStyle.init) ?? AnyShapeStyle(.primary))
    }

    func nextBackground(_ color: Color?) -> some View {
        background(color ?? Color.clear)
    }
}

private enum ControlledText {
    nonisolated(unsafe) static var generation = 0
}

/// Binding setter for a controlled text value. SwiftUI does not show a value that C# changes inside the
/// text field's own edit transaction, so a C# correction is written again later. SwiftUI can deliver
/// keystrokes to the binding after a delay, so the correction waits until input is idle: an earlier
/// write could replace characters that are typed but not yet delivered. Every keystroke cancels the
/// pending correction. Marked (IME) text is not touched when C# keeps the value.
func nextControlledTextSet(_ typed: String, read: @escaping () -> String, write: @escaping (String) -> Void, changed: ((String) -> Void)?) {
    ControlledText.generation &+= 1
    let generation = ControlledText.generation
    write(typed)
    changed?(typed)
    let controlled = read()
    guard controlled != typed else { return }
    write(typed)
    DispatchQueue.main.asyncAfter(deadline: .now() + 0.25) {
        if ControlledText.generation == generation && read() == typed { write(controlled) }
    }
}

// MARK: Buttons

func nextButtonRole(_ name: String) -> ButtonRole? {
    switch name {
    case "destructive": return .destructive
    case "cancel": return .cancel
    default: return nil
    }
}

extension View {
    @ViewBuilder func nextButtonStyle(_ name: String) -> some View {
        switch name {
        case "bordered": buttonStyle(.bordered)
        case "borderedProminent": buttonStyle(.borderedProminent)
        case "borderless": buttonStyle(.borderless)
        case "plain": buttonStyle(.plain)
        default: buttonStyle(.automatic)
        }
    }

    @ViewBuilder func nextControlSize(_ name: String) -> some View {
        switch name {
        case "mini": controlSize(.mini)
        case "small": controlSize(.small)
        case "large": controlSize(.large)
        case "extraLarge": controlSize(.extraLarge)
        default: controlSize(.regular)
        }
    }

    /// A Theme sets a foreground style on the whole tree, and that style replaces the tint and the
    /// disabled color of a button label. The label gets its color again here: white on a prominent
    /// fill, the tint (or red for a destructive role) on other styles, and tertiary when disabled.
    @ViewBuilder func nextButtonLabel(style: String, role: String, enabled: Bool) -> some View {
        if style == "plain" && enabled {
            self
        } else if style == "borderedProminent" && enabled {
            foregroundStyle(.white)
        } else {
            foregroundStyle(!enabled ? AnyShapeStyle(.tertiary)
                            : role == "destructive" ? AnyShapeStyle(.red) : AnyShapeStyle(.tint))
        }
    }

    /// Applies the tint only when it is set, so an unset value keeps the tint from the Theme.
    @ViewBuilder func nextTint(_ color: Color?) -> some View {
        if let color { tint(color) } else { self }
    }
}

// MARK: Presentation

/// "medium", "large", "fraction:0.4", or "height:300", separated by commas. Empty is large.
func nextDetents(_ value: String) -> Set<PresentationDetent> {
    var detents = Set<PresentationDetent>()
    for item in value.split(separator: ",").map({ $0.trimmingCharacters(in: .whitespaces) }) {
        if item == "medium" { detents.insert(.medium) }
        else if item == "large" { detents.insert(.large) }
        else if item.hasPrefix("fraction:"), let number = Double(item.dropFirst(9)), number > 0 { detents.insert(.fraction(number)) }
        else if item.hasPrefix("height:"), let number = Double(item.dropFirst(7)), number > 0 { detents.insert(.height(number)) }
    }
    return detents.isEmpty ? [.large] : detents
}

func nextVisibility(_ value: String) -> Visibility {
    value == "visible" ? .visible : value == "hidden" ? .hidden : .automatic
}

extension View {
    /// A full-screen cover on iOS. macOS has no full-screen cover, so it uses a sheet.
    func nextCover<Content: View>(isPresented: Binding<Bool>, @ViewBuilder content: @escaping () -> Content) -> some View {
        #if os(iOS)
        fullScreenCover(isPresented: isPresented, content: content)
        #else
        sheet(isPresented: isPresented, content: content)
        #endif
    }
}

func nextToolbarPlacement(_ name: String) -> ToolbarItemPlacement {
    switch name {
    case "primaryAction": return .primaryAction
    case "secondaryAction": return .secondaryAction
    case "cancellationAction": return .cancellationAction
    case "confirmationAction": return .confirmationAction
    case "destructiveAction": return .destructiveAction
    case "principal": return .principal
    case "status": return .status
    #if os(iOS)
    case "topBarLeading": return .topBarLeading
    case "topBarTrailing": return .topBarTrailing
    case "bottomBar": return .bottomBar
    case "keyboard": return .keyboard
    #endif
    default: return .automatic
    }
}

// MARK: Images

private enum ImageCache {
    nonisolated(unsafe) static let images: NSCache<NSData, CGImage> = {
        let cache = NSCache<NSData, CGImage>()
        cache.countLimit = 32
        cache.totalCostLimit = 96 * 1024 * 1024
        return cache
    }()
}

/// Decodes image bytes with ImageIO on every platform. The EXIF orientation is applied, and a large
/// photo is reduced to `maxPixels` on its longest side. Decoded images are cached by their bytes.
func nextImage(_ data: Data, maxPixels: Int = 2048) -> Image? {
    guard !data.isEmpty else { return nil }
    let key = data as NSData
    if let cached = ImageCache.images.object(forKey: key) {
        return Image(decorative: cached, scale: 1)
    }
    guard let source = CGImageSourceCreateWithData(key as CFData, nil) else { return nil }
    let options: [CFString: Any] = [
        kCGImageSourceCreateThumbnailFromImageAlways: true,
        kCGImageSourceCreateThumbnailWithTransform: true,
        kCGImageSourceThumbnailMaxPixelSize: maxPixels,
    ]
    guard let image = CGImageSourceCreateThumbnailAtIndex(source, 0, options as CFDictionary) else { return nil }
    ImageCache.images.setObject(image, forKey: key, cost: image.bytesPerRow * image.height + data.count)
    return Image(decorative: image, scale: 1)
}

// MARK: Gauges

/// A ring that C# fills from 0 to 1, for a countdown or a score. The value label is in the center.
struct NextRingGaugeStyle: GaugeStyle {
    var size: Double
    var lineWidth: Double

    func makeBody(configuration: Configuration) -> some View {
        ZStack {
            Circle().stroke(.tint.opacity(0.2), lineWidth: lineWidth)
            Circle()
                .trim(from: 0, to: configuration.value)
                .stroke(.tint, style: StrokeStyle(lineWidth: lineWidth, lineCap: .round))
                .rotationEffect(.degrees(-90))
                .animation(.linear(duration: 0.25), value: configuration.value)
            configuration.currentValueLabel
        }
        .frame(width: size, height: size)
    }
}
