import Foundation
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
