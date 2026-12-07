import Foundation
import ImageIO
import PhotosUI
import SwiftUI
import UniformTypeIdentifiers
import WebKit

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
    /// Theme foreground. Unset applies no foregroundStyle, as in plain SwiftUI: an explicit
    /// `.primary` overrides the tint of text Buttons (measured, Parity28 test3). Changing between
    /// set and unset replaces the subtree, so an app that changes its theme keeps a foreground set.
    @ViewBuilder
    func nextForeground(_ color: Color?) -> some View {
        if let color { foregroundStyle(color) } else { self }
    }

    // These modifiers keep the same view structure when a role is unset, so a theme change does
    // not replace the subtree (an if/else would reset navigation and text input state below it).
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
        // As a plain SwiftUI Button: no style, so the button keeps the style from its environment.
        default: self
        }
    }

    /// A rounded rectangle border with this corner radius on bordered styles. Below 0 keeps the
    /// style's own shape (a capsule on iOS 26).
    @ViewBuilder func nextBorderRadius(_ radius: Double) -> some View {
        if radius >= 0 { buttonBorderShape(.roundedRectangle(radius: radius)) } else { self }
    }

    /// Applies the tint only when it is set, so an unset value keeps the tint from the Theme.
    @ViewBuilder func nextTint(_ color: Color?) -> some View {
        if let color { tint(color) } else { self }
    }

    /// A control's line height as a multiple of its (inherited) font size. Controls have no font
    /// size of their own for the `lineSpacing` fallback, so earlier systems keep the font's height.
    @ViewBuilder func nextControlLineHeight(_ multiple: Double) -> some View {
        if multiple > 0 {
            if #available(iOS 26.0, macOS 26.0, *) {
                lineHeight(.multiple(factor: multiple))
            } else {
                self
            }
        } else {
            self
        }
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

/// "immediately", "interactively", or "never". Any other value is the system default.
func nextKeyboardDismissMode(_ value: String) -> ScrollDismissesKeyboardMode {
    switch value {
    case "immediately": return .immediately
    case "interactively": return .interactively
    case "never": return .never
    default: return .automatic
    }
}

extension View {
    /// A full-screen cover on iOS. macOS has no full-screen cover, so it uses a sheet.
    func nextCover<Content: View>(isPresented: Binding<Bool>, onDismiss: (() -> Void)? = nil,
                                  @ViewBuilder content: @escaping () -> Content) -> some View {
        #if os(iOS)
        fullScreenCover(isPresented: isPresented, onDismiss: onDismiss, content: content)
        #else
        sheet(isPresented: isPresented, onDismiss: onDismiss, content: content)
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
/// A determinate bar with a set height, track color and round ends, as the 0.1.x bridge draws a
/// progress bar (SourceHeightProgressStyle). The native linear style has no track color or height.
struct NextBarProgressStyle: ProgressViewStyle {
    let height: CGFloat
    let tint: Color
    let track: Color

    func makeBody(configuration: Configuration) -> some View {
        GeometryReader { geometry in
            let fraction = CGFloat(min(1, max(0, configuration.fractionCompleted ?? 0)))
            ZStack(alignment: .leading) {
                RoundedRectangle(cornerRadius: height / 2).fill(track)
                RoundedRectangle(cornerRadius: height / 2).fill(tint)
                    .frame(width: geometry.size.width * fraction)
            }
        }
        .frame(height: height)
        .accessibilityElement()
        .accessibilityValue(Text(verbatim: "\(Int(((configuration.fractionCompleted ?? 0) * 100).rounded()))%"))
    }
}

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

// MARK: Theme palette and typography

/// Named color roles from the Theme. The format is "role=#light/#dark;role2=#light". A color
/// property elsewhere can name a role as "@role", so a theme change patches only the Theme node.
struct NextPalette: Equatable {
    var light: [String: String] = [:]
    var dark: [String: String] = [:]

    init() {}

    init(_ text: String) {
        for entry in text.split(separator: ";") {
            let parts = entry.split(separator: "=", maxSplits: 1).map { $0.trimmingCharacters(in: .whitespaces) }
            guard parts.count == 2, !parts[0].isEmpty else { continue }
            let values = parts[1].split(separator: "/", maxSplits: 1, omittingEmptySubsequences: false)
                .map { $0.trimmingCharacters(in: .whitespaces) }
            light[parts[0]] = values[0]
            if values.count == 2, !values[1].isEmpty { dark[parts[0]] = values[1] }
        }
    }

    /// A hex value or an "@role" for one scheme. An empty dark value uses the light one.
    func color(_ light: String, _ dark: String, _ scheme: ColorScheme) -> Color? {
        let value = scheme == .dark && !dark.isEmpty ? dark : light
        guard value.hasPrefix("@") else { return Color(nextHex: value) }
        let role = String(value.dropFirst())
        let hex = scheme == .dark ? self.dark[role] ?? self.light[role] : self.light[role]
        return hex.flatMap { Color(nextHex: $0) }
    }
}

/// The body point size at each dynamic type size, divided by the large (default) size, 17.
private let nextDynamicTypeScale: [DynamicTypeSize: Double] = [
    .xSmall: 14, .small: 15, .medium: 16, .large: 17, .xLarge: 19, .xxLarge: 21, .xxxLarge: 23,
    .accessibility1: 28, .accessibility2: 33, .accessibility3: 40, .accessibility4: 47, .accessibility5: 53,
].mapValues { $0 / 17 }

/// The theme fonts. Sizes are multiplied by the dynamic type scale and the theme scale, as the
/// released app did (DynamicTypeScale x FontScale). A named face is its own weight.
struct NextTypography: Equatable {
    var regular = ""
    var bold = ""
    var heading = ""
    var headingBold = ""
    var scale = 1.0
    var bodySize = 17.0

    func size(_ points: Double, _ dynamicType: DynamicTypeSize) -> Double {
        points * (nextDynamicTypeScale[dynamicType] ?? 1) * (scale > 0 ? scale : 1)
    }

    var isSet: Bool { !regular.isEmpty || !heading.isEmpty || scale != 1 || bodySize != 17 }

    /// The theme face for a weight. Empty means the system font.
    func faceName(weight: Double, heading isHeading: Bool) -> String {
        let bold = weight >= 600
        let body = bold ? self.bold.nonEmpty ?? regular : regular
        guard isHeading else { return body }
        return (bold ? headingBold.nonEmpty ?? heading : heading).nonEmpty ?? body
    }

    /// A font at exactly `points`, in the theme face.
    func font(points: Double, weight: Double = 400, heading isHeading: Bool = false) -> Font {
        let name = faceName(weight: weight, heading: isHeading)
        return name.isEmpty ? .system(size: points, weight: nextFontWeight(weight)) : .custom(name, fixedSize: points)
    }

    /// A font at a role size (0 is the body size), scaled by dynamic type and the theme scale.
    func font(size points: Double, weight: Double = 400, heading isHeading: Bool = false,
              dynamicType: DynamicTypeSize) -> Font {
        font(points: size(points > 0 ? points : bodySize, dynamicType), weight: weight, heading: isHeading)
    }
}

private extension String {
    var nonEmpty: String? { isEmpty ? nil : self }
}

func nextFontWeight(_ value: Double) -> Font.Weight {
    switch value {
    case ..<150: return .ultraLight
    case ..<250: return .thin
    case ..<350: return .light
    case ..<450: return .regular
    case ..<550: return .medium
    case ..<650: return .semibold
    case ..<750: return .bold
    case ..<850: return .heavy
    default: return .black
    }
}

/// Scrolls the enclosing Form or List to a row id (set by the container's ScrollViewReader).
struct NextScrollAction {
    let scroll: (String) -> Void
    init(_ scroll: @escaping (String) -> Void) { self.scroll = scroll }
    func callAsFunction(_ id: String) { scroll(id) }
}

/// Keeps a focused editor above the keyboard: after the keyboard is shown, the container
/// scrolls so the editor's bottom edge is visible (the source page scroll for its editor).
private struct NextScrollIntoView: ViewModifier {
    let active: Bool
    let id: String
    let action: NextScrollAction?

    func body(content: Content) -> some View {
        content.task(id: active) {
            guard active, let action else { return }
            try? await Task.sleep(for: .milliseconds(450))
            guard !Task.isCancelled else { return }
            withAnimation { action(id) }
        }
    }
}

extension View {
    func nextScrollIntoView(_ active: Bool, id: String, action: NextScrollAction?) -> some View {
        modifier(NextScrollIntoView(active: active, id: id, action: action))
    }
}

/// Ends text editing in the window: a Return that dismisses the keyboard and does not move
/// focus to another field. It runs after the current event, so a system focus move is undone.
@MainActor func nextDismissKeyboard() {
    #if os(iOS)
    DispatchQueue.main.async {
        UIApplication.shared.sendAction(#selector(UIResponder.resignFirstResponder), to: nil, from: nil, for: nil)
    }
    #endif
}

extension EnvironmentValues {
    @Entry var nextPalette = NextPalette()
    @Entry var nextTypography = NextTypography()
    @Entry var nextRowBackground: Color? = nil
    @Entry var nextRowSeparator = ""
    @Entry var nextRowInsets: EdgeInsets? = nil
    @Entry var nextScrollTargets = false
    @Entry var nextScrollTo: NextScrollAction? = nil
    /// True on the column roots of a SplitView with TabBarHiddenOnlyInCompactWidth. Pages pushed on
    /// a column's NavigationStack do not get it (observed on iPadOS 26; same as 0.1.x msuInSplitColumn).
    @Entry var nextSplitColumnKeepsTabBar = false
}

// MARK: Rows and pages

/// Properties of the "rows" group (Form, List, and Section).
protocol NextRowsModel: AnyObject {
    var rowBackgroundLight: String { get }
    var rowBackgroundDark: String { get }
    var rowSeparator: String { get }
    var rowInsetTop: Double { get }
    var rowInsetLeading: Double { get }
    var rowInsetBottom: Double { get }
    var rowInsetTrailing: Double { get }
}

/// Properties of the "page" group: tab bar and navigation bar appearance of one page.
protocol NextPageModel: AnyObject {
    var tabBarHidden: Bool { get }
    var tabBarHiddenOnlyInCompactWidth: Bool { get }
    var navigationBarBackgroundLight: String { get }
    var navigationBarBackgroundDark: String { get }
    var navigationBarColorScheme: String { get }
    var tabBarBackgroundLight: String { get }
    var tabBarBackgroundDark: String { get }
    var tabBarColorScheme: String { get }
    var navigationSubtitle: String { get }
    var searchEnabled: Bool { get }
    var scrollDismissesKeyboard: String { get }
    var searchText: String { get set }
    var searchPrompt: String { get }
    var searchTokens: [NXTSearchToken] { get set }
    var searchSuggestedTokens: [NXTSearchToken] { get }
    var searchChanged: ((String) -> Void)? { get }
    var searchTokensChanged: ((String) -> Void)? { get }
    var titleDisplayMode: String { get }
    var themedTitle: Bool { get }
    var searchPlacement: String { get }
    var searchKeepsToolbar: Bool { get }
}

/// A search token for `.searchable`. The id is the C# token identifier.
struct NextSearchTokenItem: Identifiable, Hashable {
    let id: String
    let title: String
    let symbol: String
}

private struct NextSearchModifier: ViewModifier {
    let page: NextPageModel

    func body(content: Content) -> some View {
        searchable(content)
            .modifier(NextSearchPlacement(bottomBar: page.searchPlacement == "bottomBar", keepsToolbar: page.searchKeepsToolbar))
    }

    private func searchable(_ content: Content) -> some View {
        content.searchable(text: Binding(
            get: { page.searchText },
            set: { typed in
                nextControlledTextSet(typed, read: { page.searchText }, write: { page.searchText = $0 }, changed: page.searchChanged)
            }
        ), tokens: Binding(
            get: { page.searchTokens.map(Self.item) },
            set: { items in
                // A token can come from the current or the suggested tokens; keep C# objects by id.
                let known = page.searchTokens + page.searchSuggestedTokens
                page.searchTokens = items.compactMap { item in known.first { $0.identifier == item.id } }
                page.searchTokensChanged?(items.map(\.id).joined(separator: ";"))
            }
        ), suggestedTokens: .constant(page.searchSuggestedTokens.map(Self.item)),
           prompt: page.searchPrompt.isEmpty ? nil : Text(verbatim: page.searchPrompt)) { token in
            if token.symbol.isEmpty {
                Text(verbatim: token.title)
            } else {
                Label(token.title, systemImage: token.symbol)
            }
        }
    }

    static func item(_ token: NXTSearchToken) -> NextSearchTokenItem {
        NextSearchTokenItem(id: token.identifier, title: token.title, symbol: token.symbol)
    }
}

/// The search field in the bottom toolbar beside the tab bar (iOS 26
/// `DefaultToolbarItem(kind: .search, placement: .bottomBar)`), and a search that keeps the
/// navigation bar (`searchPresentationToolbarBehavior(.avoidHidingContent)`).
private struct NextSearchPlacement: ViewModifier {
    let bottomBar: Bool
    let keepsToolbar: Bool

    func body(content: Content) -> some View {
        #if os(iOS)
        placed(content)
            .nextIf(keepsToolbar) { $0.searchPresentationToolbarBehavior(.avoidHidingContent) }
        #else
        content.nextIf(keepsToolbar) { $0.searchPresentationToolbarBehavior(.avoidHidingContent) }
        #endif
    }

    #if os(iOS)
    @ViewBuilder private func placed(_ content: Content) -> some View {
        if bottomBar, #available(iOS 26.0, *) {
            content.toolbar { DefaultToolbarItem(kind: .search, placement: .bottomBar) }
        } else {
            content
        }
    }
    #endif
}

private func nextScheme(_ name: String) -> ColorScheme? {
    name == "light" ? .light : name == "dark" ? .dark : nil
}

/// The navigation title display mode and the theme-font title. A themed title uses the SwiftUI
/// `.title` and `.largeTitle` toolbar placements (iOS 26), so no UIKit appearance is changed.
struct NextTitleModifier: ViewModifier {
    let page: NextPageModel
    let title: String
    @Environment(\.nextTypography) private var typography
    @Environment(\.dynamicTypeSize) private var dynamicType

    private var themed: Bool { page.themedTitle && !title.isEmpty }

    private func titleText(_ points: Double, weight: Double) -> some View {
        Text(verbatim: title)
            .font(typography.font(size: points, weight: weight, heading: true, dynamicType: dynamicType))
            .lineLimit(1)
            .accessibilityAddTraits(.isHeader)
    }

    // An unset mode applies nothing, so a nested page or List does not replace the outer page's mode.
    func body(content: Content) -> some View {
        #if os(iOS)
        if #available(iOS 26.0, *) {
            content
                .nextIf(!page.titleDisplayMode.isEmpty) { $0.toolbarTitleDisplayMode(mode) }
                .toolbar {
                    if themed {
                        ToolbarItem(placement: .title) { titleText(17, weight: 600) }
                        ToolbarItem(placement: .largeTitle) { titleText(34, weight: 700) }
                    }
                }
        } else {
            content.nextIf(!page.titleDisplayMode.isEmpty) { $0.toolbarTitleDisplayMode(mode) }
        }
        #else
        content.nextIf(page.titleDisplayMode == "inline") { $0.toolbarTitleDisplayMode(.inline) }
        #endif
    }

    #if os(iOS)
    private var mode: ToolbarTitleDisplayMode {
        switch page.titleDisplayMode {
        case "inline": return .inline
        case "large": return .large
        case "inlineLarge": return .inlineLarge
        default: return .automatic
        }
    }
    #endif
}

struct NextPageModifier: ViewModifier {
    let page: NextPageModel
    @Environment(\.colorScheme) private var scheme
    @Environment(\.nextPalette) private var palette
    #if os(iOS)
    @Environment(\.horizontalSizeClass) private var horizontalSizeClass
    @Environment(\.nextSplitColumnKeepsTabBar) private var inSplitColumn

    /// TabBarHiddenOnlyInCompactWidth (on the page, or on the SplitView whose column root it is)
    /// keeps the tab bar in a regular width, as the 0.1.x bridge rule
    /// hidesTabBar && (!(onlyInCompact || inSplitColumn) || compact) does.
    private var hidesTabBar: Bool {
        page.tabBarHidden
            && (!(page.tabBarHiddenOnlyInCompactWidth || inSplitColumn) || horizontalSizeClass == .compact)
    }
    #endif

    func body(content: Content) -> some View {
        #if os(iOS)
        let navigation = palette.color(page.navigationBarBackgroundLight, page.navigationBarBackgroundDark, scheme)
        let tabBar = palette.color(page.tabBarBackgroundLight, page.tabBarBackgroundDark, scheme)
        // Apply only the values that are set, so a page without bar colors (or a card nested in a
        // page) keeps the system bar material and does not override the page's own settings.
        content
            .nextIf(hidesTabBar) { $0.toolbarVisibility(.hidden, for: .tabBar) }
            .modifier(NextReportsHiddenTabBar(hides: hidesTabBar))
            .nextIf(navigation != nil) { $0.toolbarBackground(navigation ?? .clear, for: .navigationBar) }
            .nextIf(!page.navigationBarColorScheme.isEmpty) {
                $0.toolbarColorScheme(nextScheme(page.navigationBarColorScheme), for: .navigationBar)
            }
            .nextIf(tabBar != nil) {
                $0.toolbarBackground(tabBar ?? .clear, for: .tabBar).toolbarBackgroundVisibility(.visible, for: .tabBar)
            }
            .nextIf(!page.tabBarColorScheme.isEmpty) { $0.toolbarColorScheme(nextScheme(page.tabBarColorScheme), for: .tabBar) }
            .nextIf(page.searchEnabled) { $0.modifier(NextSearchModifier(page: page)) }
            .nextNavigationSubtitle(page.navigationSubtitle)
            .nextIf(!page.scrollDismissesKeyboard.isEmpty) { $0.scrollDismissesKeyboard(nextKeyboardDismissMode(page.scrollDismissesKeyboard)) }
        #else
        content
            .nextIf(page.searchEnabled) { $0.modifier(NextSearchModifier(page: page)) }
            .nextNavigationSubtitle(page.navigationSubtitle)
            .nextIf(!page.scrollDismissesKeyboard.isEmpty) { $0.scrollDismissesKeyboard(nextKeyboardDismissMode(page.scrollDismissesKeyboard)) }
        #endif
    }
}

extension View {
    func nextPage(_ page: NextPageModel, title: String = "") -> some View {
        modifier(NextPageModifier(page: page))
            .modifier(NextTitleModifier(page: page, title: title))
    }

    /// A grouped container background. An unset color keeps the system background.
    func nextContainerBackground(_ color: Color?) -> some View {
        scrollContentBackground(color == nil ? .automatic : .hidden)
            .background(color ?? .clear)
    }

    /// The row background from the row model, or from the nearest Form or List above it.
    /// A child with `rowBackgroundHidden` (for example a centered button row) draws no row fill.
    func nextRow(_ color: Color?, separator: String, insets: EdgeInsets? = nil, child: NXTNode? = nil) -> some View {
        let hidden = (child as? NextCommonModel)?.rowBackgroundHidden ?? false
        return listRowBackground(hidden ? Color.clear : color)
            .listRowSeparator(nextVisibility(separator))
            .listRowInsets(insets)
    }

    /// Space between the sections of a Form or List. Below 0 keeps the system spacing.
    @ViewBuilder func nextSectionSpacing(_ spacing: Double) -> some View {
        #if os(iOS)
        if spacing >= 0 { listSectionSpacing(.custom(spacing)) } else { self }
        #else
        self
        #endif
    }

    /// Scrolls to the node with the `target` key when the target or the request number changes.
    /// A target that is set when the view first appears scrolls one time only, so a return from
    /// a pushed page, a tab, or a sheet keeps the user's scroll position.
    func nextScrollTarget(_ target: String, request: Double, anchor: String, animated: Bool, proxy: ScrollViewProxy) -> some View {
        modifier(NextScrollTargetModifier(target: target, request: request, anchor: anchor, animated: animated, proxy: proxy))
    }
}

/// Expands a minimized tab bar when a page is pushed inside a tab (R3-2). SwiftUI keeps the
/// minimized state of the previous page after a push or a compact split column change; the
/// released 0.1.x app shows the next page with the expanded bar. The host sets the minimize
/// behavior to `.never` for a moment, which expands the bar, and then puts it back.
///
/// A pushed page that hides the tab bar (R8-2, the app's word editor) does not expand it: the bar
/// is not visible on that page, and an expand would show the expanded bar after Back, where the
/// released app keeps the minimized bar. The expand waits a moment, so that the pushed page can
/// report that it hides the bar first.
@MainActor @Observable final class NextTabBarExpandState {
    private(set) var expanding = false
    private var generation = 0
    @ObservationIgnored private var hidingPages = 0
    /// True only for the scroll minimize behaviors. The state object stays in the environment for
    /// every behavior, so the hidden-page count stays balanced when the behavior changes.
    @ObservationIgnored var enabled = false
    func expand() {
        guard enabled else { return }
        generation += 1
        let current = generation
        Task { @MainActor in
            try? await Task.sleep(for: .milliseconds(80))
            guard current == self.generation, self.hidingPages == 0 else { return }
            self.expanding = true
            try? await Task.sleep(for: .milliseconds(350))
            if current == self.generation { self.expanding = false }
        }
    }
    func pageHidesBar(_ hides: Bool) {
        hidingPages = max(0, hidingPages + (hides ? 1 : -1))
    }
}

/// Tells the tab view's expand state while a page that hides the tab bar is on screen.
private struct NextReportsHiddenTabBar: ViewModifier {
    let hides: Bool
    @Environment(\.nextTabBarExpand) private var expand
    @State private var reported = false
    func body(content: Content) -> some View {
        content
            .onAppear { set(hides) }
            .onDisappear { set(false) }
            .onChange(of: hides) { _, new in set(new) }
    }
    private func set(_ value: Bool) {
        guard value != reported else { return }
        reported = value
        expand?.pageHidesBar(value)
    }
}

private struct NextTabBarExpandKey: EnvironmentKey {
    static let defaultValue: NextTabBarExpandState? = nil
}

extension EnvironmentValues {
    var nextTabBarExpand: NextTabBarExpandState? {
        get { self[NextTabBarExpandKey.self] }
        set { self[NextTabBarExpandKey.self] = newValue }
    }
}

private struct NextTabBarMinimizeHost: ViewModifier {
    let name: String
    @State private var expand = NextTabBarExpandState()
    func body(content: Content) -> some View {
        #if os(iOS)
        if #available(iOS 26.0, *) {
            // One modifier with a computed value: a branch per value would replace the TabView.
            let _ = expand.enabled = name == "onScrollDown" || name == "onScrollUp"
            content
                .tabBarMinimizeBehavior(expand.expanding ? .never : Self.behavior(name))
                .environment(\.nextTabBarExpand, expand)
        } else {
            content
        }
        #else
        content
        #endif
    }
    #if os(iOS)
    @available(iOS 26.0, *)
    static func behavior(_ name: String) -> TabBarMinimizeBehavior {
        switch name {
        case "onScrollDown": return .onScrollDown
        case "onScrollUp": return .onScrollUp
        case "never": return .never
        default: return .automatic
        }
    }
    #endif
}

private struct NextExpandsTabBar<Value: Equatable>: ViewModifier {
    let value: Value
    let isPush: (Value, Value) -> Bool
    @Environment(\.nextTabBarExpand) private var expand
    func body(content: Content) -> some View {
        content.onChange(of: value) { old, new in
            if isPush(old, new) { expand?.expand() }
        }
    }
}

/// Compact split columns from the root: a change to a later column is a push, back to an earlier one is a pop.
func nextCompactColumnIsPush(_ old: String, _ new: String) -> Bool {
    let order = ["sidebar", "content", "detail"]
    return (order.firstIndex(of: new) ?? 0) > (order.firstIndex(of: old) ?? 0)
}

extension View {
    /// The tab view's minimize behavior, with the expand request that pages inside its tabs send.
    func nextTabBarMinimizeHost(_ name: String) -> some View {
        modifier(NextTabBarMinimizeHost(name: name))
    }

    /// Expands a minimized tab bar when `value` (a page count or a compact column) changes and
    /// `isPush(old, new)` is true. A pop or Back keeps the minimized bar, as the released 0.1.x app does (R8-2).
    func nextExpandsTabBar<Value: Equatable>(on value: Value, isPush: @escaping (Value, Value) -> Bool) -> some View {
        modifier(NextExpandsTabBar(value: value, isPush: isPush))
    }
}


extension View {
    @ViewBuilder
    func nextIf(_ condition: Bool, _ transform: (Self) -> some View) -> some View {
        if condition { transform(self) } else { self }
    }
}

/// A Text line limit from C#: 1 or more limits the lines; 0, a negative, or a very large value is no limit.
func nextLineLimit(_ value: Double) -> Int? {
    value >= 1 && value < 10_000 ? Int(value) : nil
}

// MARK: Focus and text input

/// Connects a C# focus flag to SwiftUI focus. `requested` moves focus when C# changes it.
/// A change that the user makes is reported only while `active`, so a field that is being
/// swapped out (the hidden SecureField while the text shows) does not report a focus loss.
private struct NextFocusModifier: ViewModifier {
    let requested: Bool
    let focusOnAppear: Bool
    let report: (Bool) -> Void
    @FocusState private var focus: Bool

    func body(content: Content) -> some View {
        content
            .focused($focus)
            .onAppear {
                guard requested else { return }
                // A SecureField that comes back after its text was shown does not take focus: a new
                // secure editing session clears the text on the next keystroke.
                if focusOnAppear {
                    DispatchQueue.main.async { focus = true }
                } else {
                    report(false)
                }
            }
            .onChange(of: requested) { _, new in
                if focus != new { focus = new }
            }
            .onChange(of: focus) { _, value in
                if value != requested { report(value) }
            }
    }
}

extension View {
    func nextFocus(_ requested: Bool, focusOnAppear: Bool = true, report: @escaping (Bool) -> Void) -> some View {
        modifier(NextFocusModifier(requested: requested, focusOnAppear: focusOnAppear, report: report))
    }

    /// "password", "newPassword", "oneTimeCode", "username", or "none". Empty leaves the default.
    @ViewBuilder func nextContentType(_ name: String) -> some View {
        #if os(iOS)
        switch name {
        case "password": textContentType(.password)
        case "newPassword": textContentType(.newPassword)
        case "oneTimeCode": textContentType(.oneTimeCode)
        case "username": textContentType(.username)
        case "none": textContentType(nil)
        default: self
        }
        #else
        self
        #endif
    }

    /// No automatic capitals or corrections: the shown password must be the typed text.
    @ViewBuilder func nextPlainInput() -> some View {
        #if os(iOS)
        textInputAutocapitalization(.never).autocorrectionDisabled()
        #else
        autocorrectionDisabled()
        #endif
    }
}

// MARK: PhotosPicker

/// Loads the picked image as bytes. An empty load is a failure, never an empty pick.
@MainActor
func nextLoadPhoto(_ item: PhotosPickerItem, into model: NXTPhotosPicker) {
    let type = item.supportedContentTypes.first
    Task { @MainActor in
        do {
            guard let data = try await item.loadTransferable(type: Data.self), !data.isEmpty else {
                model.failed?("The photo has no image data.")
                return
            }
            let pick = NXTPhotoPick()
            pick.bytes = data
            pick.contentType = type?.identifier ?? ""
            pick.mimeType = type?.preferredMIMEType ?? ""
            model.picked?(pick)
        } catch {
            model.failed?(error.localizedDescription)
        }
    }
}

// MARK: FileImporter

/// UTType identifiers separated by ";". An empty or unknown list allows every file.
func nextContentTypes(_ list: String) -> [UTType] {
    let types = list.split(separator: ";").compactMap { UTType(String($0).trimmingCharacters(in: .whitespaces)) }
    return types.isEmpty ? [.item] : types
}

enum NextImportOutcome: Sendable {
    case file(Data, name: String, contentType: String, mimeType: String)
    case failure(String)
}

/// Reads one picked file off the main thread, inside its security scope. The error codes are
/// the source codes: "accessDenied", "readFailed", and "tooLarge" (more than `limit` bytes).
nonisolated func nextReadImportedFile(_ url: URL, limit: Int?) async -> NextImportOutcome {
    let scoped = url.startAccessingSecurityScopedResource()
    defer { if scoped { url.stopAccessingSecurityScopedResource() } }
    var coordinationError: NSError?
    var data: Data?
    NSFileCoordinator().coordinate(readingItemAt: url, options: [], error: &coordinationError) { coordinated in
        guard let reader = try? FileHandle(forReadingFrom: coordinated) else { return }
        defer { try? reader.close() }
        let read = limit.map { limit in Result { try reader.read(upToCount: limit + 1) } } ?? Result { try reader.readToEnd() }
        if case let .success(bytes) = read { data = bytes ?? Data() }
    }
    guard coordinationError == nil, let data else { return .failure(scoped ? "readFailed" : "accessDenied") }
    if let limit, data.count > limit { return .failure("tooLarge") }
    let type = UTType(filenameExtension: url.pathExtension)
    return .file(data, name: url.lastPathComponent, contentType: type?.identifier ?? "", mimeType: type?.preferredMIMEType ?? "")
}

/// Sends one `imported` event for each picked file, in order, or one `failed` event for a file
/// that cannot be read. A close without a file is `cancelled`, never an empty import.
@MainActor
func nextImportFiles(_ result: Result<[URL], Error>, into model: NXTFileImporter) {
    let urls: [URL]
    switch result {
    case .success(let picked):
        urls = picked
    case .failure(let error):
        let failure = error as NSError
        if failure.domain == NSCocoaErrorDomain && failure.code == NSUserCancelledError {
            model.cancelled?("cancelled")
        } else {
            model.failed?("readFailed")
        }
        return
    }
    guard !urls.isEmpty else {
        model.cancelled?("cancelled")
        return
    }
    // A value that is not finite or is too large for Int means no limit (Int(Double) traps on these).
    let limit = model.maxBytes > 0 && model.maxBytes < Double(Int32.max) * 1024 ? Int(model.maxBytes) : nil
    Task { @MainActor in
        for url in urls {
            switch await nextReadImportedFile(url, limit: limit) {
            case let .file(data, name, contentType, mimeType):
                let file = NXTImportedFile()
                file.bytes = data
                file.name = name
                file.contentType = contentType
                file.mimeType = mimeType
                model.imported?(file)
            case let .failure(code):
                model.failed?(code)
            }
        }
    }
}

// MARK: WebView

/// Allows only the hosts that the node lists (";" separated; a host also allows its subdomains).
/// An empty list allows every host.
@available(iOS 26.0, macOS 26.0, *)
private struct NextWebDecider: WebPage.NavigationDeciding {
    weak var model: NXTWebView?

    mutating func decidePolicy(for action: WebPage.NavigationAction, preferences: inout WebPage.NavigationPreferences) async -> WKNavigationActionPolicy {
        guard let model else { return .cancel }
        guard !model.allowedHosts.isEmpty else { return .allow }
        guard let url = action.request.url else { return .cancel }
        if url.scheme == "about" { return .allow }
        guard let host = url.host?.lowercased() else { return .cancel }
        let allowed = model.allowedHosts.split(separator: ";").map { $0.trimmingCharacters(in: .whitespaces).lowercased() }
        return allowed.contains { host == $0 || host.hasSuffix("." + $0) } ? .allow : .cancel
    }
}

/// The page lives as long as the node, not the SwiftUI view: a re-render or a view that leaves
/// and comes back keeps the same page, so playback does not restart.
@available(iOS 26.0, macOS 26.0, *)
@MainActor
final class NextWebState {
    private static var key: UInt8 = 0

    /// The state is an associated object of the node, so the page is released with the node.
    static func state(for model: NXTWebView) -> NextWebState {
        if let state = objc_getAssociatedObject(model, &key) as? NextWebState { return state }
        let state = NextWebState(model: model)
        objc_setAssociatedObject(model, &key, state, .OBJC_ASSOCIATION_RETAIN_NONATOMIC)
        return state
    }

    let page: WebPage
    private var loadedSource = ""
    private var handledRequest = 0.0

    private init(model: NXTWebView) {
        var configuration = WebPage.Configuration()
        configuration.websiteDataStore = .nonPersistent()
        #if os(iOS)
        configuration.mediaPlaybackBehavior = model.inlineMedia ? .allowsInlinePlayback : .automatic
        #endif
        page = WebPage(configuration: configuration, navigationDecider: NextWebDecider(model: model))
    }

    static func source(of model: NXTWebView) -> String {
        [model.url, model.html, model.baseUrl, model.referer].joined(separator: "\u{1F}")
    }

    func load(_ model: NXTWebView) async {
        let source = Self.source(of: model)
        guard source != loadedSource, !model.url.isEmpty || !model.html.isEmpty else { return }
        loadedSource = source
        do {
            if !model.html.isEmpty {
                let base = URL(string: model.baseUrl) ?? URL(string: "about:blank")!
                for try await event in page.load(html: model.html, baseURL: base) where event == .finished {
                    model.loaded?(page.url?.absoluteString ?? "")
                }
            } else {
                guard let url = URL(string: model.url) else {
                    model.failed?("Invalid URL: \(model.url)")
                    return
                }
                var request = URLRequest(url: url)
                if !model.referer.isEmpty { request.setValue(model.referer, forHTTPHeaderField: "Referer") }
                for try await event in page.load(request) where event == .finished {
                    model.loaded?(page.url?.absoluteString ?? "")
                }
            }
        } catch is CancellationError {
            // The view left during the load: load again when it comes back.
            loadedSource = ""
        } catch {
            loadedSource = ""
            model.failed?(String(describing: error))
        }
    }

    /// Runs the script once for each new request number. The script is a function body:
    /// use `return` to send a value back. A returned promise is awaited.
    func run(_ model: NXTWebView) async {
        let request = model.scriptRequest
        guard request != 0, request != handledRequest, !model.script.isEmpty else { return }
        handledRequest = request
        let result = NXTScriptResult()
        result.request = request
        do {
            if let value = try await page.callJavaScript(model.script) {
                result.value = String(describing: value)
            }
        } catch {
            result.error = String(describing: error)
        }
        model.scriptResult?(result)
    }
}

@available(iOS 26.0, macOS 26.0, *)
struct NextWebViewHost: View {
    let model: NXTWebView

    var body: some View {
        let state = NextWebState.state(for: model)
        WebView(state.page)
            .webViewElementFullscreenBehavior(.disabled)
            .task(id: NextWebState.source(of: model)) { await state.load(model) }
            .task(id: model.scriptRequest) { await state.run(model) }
    }
}

extension View {
    @ViewBuilder
    func nextNavigationSubtitle(_ subtitle: String) -> some View {
        #if os(iOS)
        if #available(iOS 26.0, *) {
            navigationSubtitle(Text(verbatim: subtitle))
        } else {
            self
        }
        #else
        navigationSubtitle(Text(verbatim: subtitle))
        #endif
    }
}

// MARK: Common accessibility

/// Properties that every view has (the schema "common" group). Each modifier has a neutral value,
/// so a change applies in place and does not replace the view (a replaced view loses its state).
protocol NextCommonModel: AnyObject {
    var key: String { get }
    var accessibilityText: String { get }
    var accessibilitySelected: Bool { get }
    var accessibilityHidden: Bool { get }
    var speechLanguage: String { get }
    var announcement: String { get }
    var announcementRequest: Double { get }
    var doubleTapEnabled: Bool { get }
    var doubleTapActionName: String { get }
    var doubleTapped: ((String) -> Void)? { get }
    var systemFont: Bool { get }
    var layoutPriority: Double { get }
    var fixedWidth: Bool { get }
    var rowBackgroundHidden: Bool { get }
    var hiddenInCompactWidth: Bool { get }
}

private struct NextCommonModifier: ViewModifier {
    let model: NextCommonModel
    @Environment(\.colorScheme) private var scheme
    @Environment(\.nextPalette) private var palette
    @Environment(\.nextScrollTargets) private var scrollTargets
    #if os(iOS)
    @Environment(\.horizontalSizeClass) private var horizontalSizeClass
    #endif

    /// HiddenInCompactWidth leaves the node out in a compact horizontal size class (iPhone, a
    /// narrow iPad window), as the 0.1.x bridge does.
    private var isLeftOut: Bool {
        #if os(iOS)
        model.hiddenInCompactWidth && horizontalSizeClass == .compact
        #else
        false
        #endif
    }

    /// The spoken label. A speech language without a label uses the text of a Text node.
    private var spoken: String {
        if !model.accessibilityText.isEmpty { return model.accessibilityText }
        guard !model.speechLanguage.isEmpty else { return "" }
        return (model as? NXTText)?.value ?? ""
    }

    private var label: Text {
        var text = AttributedString(spoken)
        if !model.speechLanguage.isEmpty { text.languageIdentifier = model.speechLanguage }
        return Text(text)
    }

    @ViewBuilder
    func body(content: Content) -> some View {
        if isLeftOut {
            EmptyView()
        } else {
            decorated(content)
        }
    }

    private func decorated(_ content: Content) -> some View {
        doubleTapped(combined(content
            // systemFont: the node and its labels use the system font, not the Theme font.
            .transformEnvironment(\.font) { font in if model.systemFont { font = nil } }
            .fixedSize(horizontal: model.fixedWidth, vertical: false)))
            .nextIf(scrollTargets) { $0.id(model.key) }
            .layoutPriority(model.layoutPriority)
            .accessibilityLabel(label, isEnabled: !spoken.isEmpty && !ownsLabel)
            .accessibilityAddTraits(model.accessibilitySelected ? .isSelected : [])
            .accessibilityHidden(model.accessibilityHidden)
            .transformEnvironment(\.locale) { locale in
                if !model.speechLanguage.isEmpty { locale = Locale(identifier: model.speechLanguage) }
            }
            .onChange(of: model.announcementRequest) { _, _ in
                guard !model.announcement.isEmpty else { return }
                AccessibilityNotification.Announcement(model.announcement).post()
            }
    }

    /// A TextEditor and an iOS Slider set their own label (an iOS Slider label view is its spoken
    /// name, so an added label reads it twice). A macOS Slider draws its label, so it keeps the Title
    /// visible and gets the generic label.
    private var ownsLabel: Bool {
        #if os(macOS)
        model is NXTTextEditor
        #else
        model is NXTTextEditor || model is NXTSlider
        #endif
    }

    /// A control that must stay its own accessibility element, as in the 0.1.x bridge (label only):
    /// a combined element hides an editable field (it becomes a generic element that does not accept
    /// typing), the adjustable trait, a switch value, and the separate segments of a segmented Picker.
    private var isControl: Bool {
        model is NXTTextEditor || model is NXTTextField || model is NXTSecureField || model is NXTSlider
            || model is NXTPicker || model is NXTToggle
    }

    /// An explicit label makes the node one accessibility element (a row reads as one item), with
    /// the node key as its identifier. Changing the label between empty and set changes view identity.
    /// A text field, a Slider, a Picker, or a Toggle keeps its own element and only gets the label.
    @ViewBuilder
    private func combined(_ content: some View) -> some View {
        if model.accessibilityText.isEmpty || isControl {
            content
        } else {
            // A combined element has no child controls, so removing a selected trait that a child
            // reported (for example a bordered Button in a List row) cannot hide native selection.
            content
                .accessibilityElement(children: .combine)
                .accessibilityIdentifier(model.key)
                .accessibilityRemoveTraits(model.accessibilitySelected ? [] : .isSelected)
        }
    }

    /// A double tap (the source OnDoubleTap). It has priority over a single tap, so a Button
    /// waits for the double tap to fail before its action. The action name adds the same
    /// action for VoiceOver users.
    @ViewBuilder
    private func doubleTapped(_ content: some View) -> some View {
        if model.doubleTapEnabled {
            content
                .highPriorityGesture(TapGesture(count: 2).onEnded { model.doubleTapped?(model.key) })
                .nextIf(!model.doubleTapActionName.isEmpty) {
                    $0.accessibilityAction(named: Text(verbatim: model.doubleTapActionName)) { model.doubleTapped?(model.key) }
                }
        } else {
            content
        }
    }

}

struct NextScrollTargetModifier: ViewModifier {
    let target: String
    let request: Double
    let anchor: String
    let animated: Bool
    let proxy: ScrollViewProxy
    @State private var didInitialScroll = false

    private var point: UnitPoint {
        switch anchor {
        case "top": .top
        case "bottom": .bottom
        case "leading": .leading
        case "trailing": .trailing
        default: .center
        }
    }

    private func scroll() {
        guard !target.isEmpty else { return }
        if animated { withAnimation { proxy.scrollTo(target, anchor: point) } } else { proxy.scrollTo(target, anchor: point) }
    }

    func body(content: Content) -> some View {
        content
            .onAppear {
                guard !didInitialScroll else { return }
                didInitialScroll = true
                DispatchQueue.main.async(execute: scroll)
            }
            .onChange(of: "\(target)|\(request)") { _, _ in scroll() }
    }
}

/// Row insets from the rows model. Below 0 on every edge keeps the system insets; an edge
/// below 0 next to a set edge takes 0 (vertical) or 20 (horizontal).
@MainActor func nextRowInsets(_ model: NextRowsModel) -> EdgeInsets? {
    let edges = [model.rowInsetTop, model.rowInsetLeading, model.rowInsetBottom, model.rowInsetTrailing]
    guard edges.contains(where: { $0 >= 0 }) else { return nil }
    return EdgeInsets(top: max(model.rowInsetTop, 0),
                      leading: model.rowInsetLeading >= 0 ? model.rowInsetLeading : 20,
                      bottom: max(model.rowInsetBottom, 0),
                      trailing: model.rowInsetTrailing >= 0 ? model.rowInsetTrailing : 20)
}

/// "leading", "center", or "trailing" text alignment for a text input.
func nextTextAlignment(_ name: String) -> TextAlignment {
    switch name {
    case "center": .center
    case "trailing": .trailing
    default: .leading
    }
}

extension View {
    func nextCommon(_ model: NextCommonModel) -> some View {
        modifier(NextCommonModifier(model: model))
    }
}

// MARK: Toast

struct NextToastBanner: View {
    let message: String
    let symbol: String
    let kindLabel: String
    let closeLabel: String
    let closeIdentifier: String
    /// Below 0 draws a capsule; otherwise a rounded rectangle (the source alert surface).
    let cornerRadius: Double
    let horizontalPadding: Double
    let background: Color
    let foreground: Color
    let dismiss: () -> Void

    var body: some View {
        HStack(spacing: 8) {
            HStack(spacing: 8) {
                if !symbol.isEmpty {
                    Image(systemName: symbol)
                        .accessibilityLabel(Text(verbatim: kindLabel))
                        .accessibilityHidden(kindLabel.isEmpty)
                }
                Text(verbatim: message)
                    .multilineTextAlignment(.leading)
                    .frame(maxWidth: closeLabel.isEmpty ? nil : .infinity, alignment: .leading)
            }
            .accessibilityElement(children: .combine)
            .nextIf(closeLabel.isEmpty) { $0.onTapGesture(perform: dismiss).accessibilityAddTraits(.isButton) }
            if !closeLabel.isEmpty {
                Button(action: dismiss) {
                    Image(systemName: "xmark")
                }
                .buttonStyle(.plain)
                .accessibilityLabel(Text(verbatim: closeLabel))
                .accessibilityIdentifier(closeIdentifier)
            }
        }
        .foregroundStyle(foreground)
        .padding(.horizontal, 16)
        .padding(.vertical, 12)
        .background(background, in: shape)
        .shadow(color: .black.opacity(0.18), radius: 12, y: 4)
        .padding(.horizontal, horizontalPadding)
        .padding(.vertical, 8)
        .modifier(NextToastAccessibility(closable: !closeLabel.isEmpty,
                                         label: kindLabel.isEmpty ? message : kindLabel + ": " + message))
    }

    private var shape: AnyShape {
        cornerRadius < 0 ? AnyShape(Capsule()) : AnyShape(RoundedRectangle(cornerRadius: cornerRadius, style: .continuous))
    }
}

/// Without a close button the toast is one element (a button that dismisses it), as before.
/// With a close button it contains the close button and keeps the message as its label.
private struct NextToastAccessibility: ViewModifier {
    let closable: Bool
    let label: String

    func body(content: Content) -> some View {
        if closable {
            content.accessibilityElement(children: .contain).accessibilityLabel(Text(verbatim: label))
        } else {
            content.accessibilityElement(children: .combine)
        }
    }
}

// MARK: Flow layout

/// Places children left to right and starts a new line when the next child does not fit
/// (the source ButtonGroup with wraps: true). Each child keeps its ideal size, up to the width.
struct NextFlowLayout: Layout {
    var spacing: Double
    var lineSpacing: Double
    var alignment: String

    private struct Line { var indices: [Int] = []; var width = 0.0; var height = 0.0 }

    private func lines(_ width: Double, _ subviews: Subviews) -> ([Line], [CGSize]) {
        let sizes = subviews.map { $0.sizeThatFits(ProposedViewSize(width: width.isFinite ? width : nil, height: nil)) }
        var result: [Line] = []
        var line = Line()
        for (index, size) in sizes.enumerated() {
            let w = min(Double(size.width), width)
            let needed = line.indices.isEmpty ? w : line.width + spacing + w
            if !line.indices.isEmpty && needed > width {
                result.append(line)
                line = Line()
            }
            line.width = line.indices.isEmpty ? w : line.width + spacing + w
            line.height = max(line.height, Double(size.height))
            line.indices.append(index)
        }
        if !line.indices.isEmpty { result.append(line) }
        return (result, sizes)
    }

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        let width = Double(proposal.width ?? .infinity)
        let (rows, _) = lines(width, subviews)
        let height = rows.map(\.height).reduce(0, +) + lineSpacing * Double(max(rows.count - 1, 0))
        let used = rows.map(\.width).max() ?? 0
        return CGSize(width: width.isFinite ? width : used, height: height)
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        let (rows, sizes) = lines(Double(bounds.width), subviews)
        var y = Double(bounds.minY)
        for row in rows {
            let free = Double(bounds.width) - row.width
            var x = Double(bounds.minX) + (alignment == "center" ? free / 2 : alignment == "trailing" ? free : 0)
            for index in row.indices {
                let w = min(Double(sizes[index].width), Double(bounds.width))
                let h = Double(sizes[index].height)
                subviews[index].place(at: CGPoint(x: x, y: y + (row.height - h) / 2), anchor: .topLeading,
                                      proposal: ProposedViewSize(width: w, height: h))
                x += w + spacing
            }
            y += row.height + lineSpacing
        }
    }
}

extension View {
    @ViewBuilder
    func nextToolbarItemIdentity(_ identifier: String?) -> some View {
        if let identifier {
            self.accessibilityElement(children: .contain).accessibilityIdentifier(identifier)
        } else {
            self
        }
    }
}

#if os(iOS)
/// An iOS segmented Picker. The SwiftUI segmented style is a UISegmentedControl that does not show
/// the Picker key or label on the control, and SwiftUI `.tint` does not color it. This control sets
/// the identifier and the label on the UISegmentedControl, so each segment stays its own element.
/// With a tint, the selected segment uses `selectedSegmentTintColor` and a white title, as in a
/// tinted UIKit segmented control; without one it keeps the system colors. It fills the proposed
/// width, as the SwiftUI segmented style does.
struct NextSegmentedControl: UIViewRepresentable {
    let identifier: String
    /// The accessibility label: AccessibilityText, else the Title (hidden, as in the SwiftUI style).
    let title: String
    let titles: [String]
    let values: [String]
    @Binding var selection: String
    let tint: UIColor?
    let isEnabled: Bool

    func makeCoordinator() -> Coordinator { Coordinator(self) }

    func makeUIView(context: Context) -> UISegmentedControl {
        let control = UISegmentedControl()
        control.addTarget(context.coordinator, action: #selector(Coordinator.changed(_:)), for: .valueChanged)
        return control
    }

    func updateUIView(_ control: UISegmentedControl, context: Context) {
        context.coordinator.parent = self
        let current = (0..<control.numberOfSegments).map { control.titleForSegment(at: $0) ?? "" }
        if current != titles {
            control.removeAllSegments()
            for (index, segment) in titles.enumerated() {
                control.insertSegment(withTitle: segment, at: index, animated: false)
            }
        }
        control.selectedSegmentIndex = values.firstIndex(of: selection) ?? UISegmentedControl.noSegment
        control.selectedSegmentTintColor = tint
        control.setTitleTextAttributes(tint == nil ? nil : [.foregroundColor: UIColor.white], for: .selected)
        control.isEnabled = isEnabled
        control.accessibilityIdentifier = identifier
        control.accessibilityLabel = title.isEmpty ? nil : title
    }

    func sizeThatFits(_ proposal: ProposedViewSize, uiView: UISegmentedControl, context: Context) -> CGSize? {
        let natural = uiView.intrinsicContentSize
        return CGSize(width: proposal.width ?? natural.width, height: natural.height)
    }

    final class Coordinator: NSObject {
        var parent: NextSegmentedControl
        init(_ parent: NextSegmentedControl) { self.parent = parent }

        @objc func changed(_ control: UISegmentedControl) {
            let index = control.selectedSegmentIndex
            guard parent.values.indices.contains(index) else { return }
            parent.selection = parent.values[index]
        }
    }
}
#endif

// MARK: Environment adapter (reader)

/// Reports the built-in environment values that a C# component reads (EnvironmentValue in C#), as a
/// SwiftUI view that declares @Environment gets them. It is at the end of the root chain of that
/// component, so a value that the root itself sets is not seen, as in SwiftUI. It draws nothing.
struct NextEnvironmentReader: ViewModifier {
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.dynamicTypeSize) private var dynamicTypeSize
    @Environment(\.layoutDirection) private var layoutDirection
    @Environment(\.locale) private var locale
    let action: (String) -> Void

    private var spec: String {
        let size: String
        switch dynamicTypeSize {
        case .xSmall: size = "xSmall"
        case .small: size = "small"
        case .medium: size = "medium"
        case .large: size = "large"
        case .xLarge: size = "xLarge"
        case .xxLarge: size = "xxLarge"
        case .xxxLarge: size = "xxxLarge"
        case .accessibility1: size = "accessibility1"
        case .accessibility2: size = "accessibility2"
        case .accessibility3: size = "accessibility3"
        case .accessibility4: size = "accessibility4"
        case .accessibility5: size = "accessibility5"
        @unknown default: size = "large"
        }
        return "colorScheme=\(colorScheme == .dark ? "dark" : "light");dynamicTypeSize=\(size);"
            + "layoutDirection=\(layoutDirection == .rightToLeft ? "rightToLeft" : "leftToRight");locale=\(locale.identifier)"
    }

    func body(content: Content) -> some View {
        content.onChange(of: spec, initial: true) { _, value in action(value) }
    }
}

// MARK: ButtonStyle adapter

private struct NextButtonStyleLabelKey: EnvironmentKey {
    static let defaultValue: AnyView? = nil
}

extension EnvironmentValues {
    /// The configuration.label of the ButtonStyle that draws the current body.
    var nextButtonStyleLabel: AnyView? {
        get { self[NextButtonStyleLabelKey.self] }
        set { self[NextButtonStyleLabelKey.self] = newValue }
    }
}

/// ButtonStyleLabel: shows configuration.label of the enclosing C# ButtonStyle.
struct NextButtonStyleLabel: View {
    @Environment(\.nextButtonStyleLabel) private var label

    var body: some View {
        if let label { label }
    }
}

/// The host of a C# ButtonStyle. C# builds the body for each state before the render, so no C# code runs
/// in makeBody. SwiftUI calls makeBody, and the host shows the body for configuration.role, isPressed and
/// isEnabled: for each role (none, destructive, cancel) [normal, pressed, disabled, disabled and pressed].
struct NextButtonStyle: ButtonStyle {
    let bodies: [NXTNode]

    func makeBody(configuration: Configuration) -> some View {
        let role: Int
        switch configuration.role {
        case .some(.destructive): role = 1
        case .some(.cancel): role = 2
        default: role = 0
        }
        return NextButtonStyleBody(label: AnyView(configuration.label), isPressed: configuration.isPressed, role: role, bodies: bodies)
    }
}

private struct NextButtonStyleBody: View {
    let label: AnyView
    let isPressed: Bool
    let role: Int
    let bodies: [NXTNode]
    @Environment(\.isEnabled) private var isEnabled
    @Environment(\.nextScrollTargets) private var scrollTargets

    var body: some View {
        let index = role * 4 + (isEnabled ? 0 : 2) + (isPressed ? 1 : 0)
        if bodies.indices.contains(index) {
            // The state bodies have different root keys. No scroll .id(key) in a body, so a press keeps
            // the view identity inside a Scroll too, as a Swift makeBody does. The label keeps its ids.
            nextRender(bodies[index])
                .environment(\.nextButtonStyleLabel, AnyView(label.environment(\.nextScrollTargets, scrollTargets)))
                .environment(\.nextScrollTargets, false)
        }
    }
}

// MARK: Layout adapter

/// The C# Layout behind a CustomLayout. SwiftUI calls it synchronously in its layout pass. A nil width or
/// height of ProposedViewSize crosses as NaN.
@objc public protocol NXTLayoutDelegate: NSObjectProtocol {
    @objc(sizeThatFitsWidth:height:subviews:)
    func sizeThatFits(width: Double, height: Double, subviews: NXTLayoutSubviews) -> CGSize
    @objc(placeSubviewsInBounds:width:height:subviews:)
    func placeSubviews(bounds: CGRect, width: Double, height: Double, subviews: NXTLayoutSubviews)
}

/// LayoutSubviews for the duration of one call from SwiftUI. After the call it has no subviews.
@objc(NXTLayoutSubviews)
public final class NXTLayoutSubviews: NSObject {
    private var subviews: LayoutSubviews?

    init(_ subviews: LayoutSubviews) { self.subviews = subviews }

    func end() { subviews = nil }

    private static func proposal(_ width: Double, _ height: Double) -> ProposedViewSize {
        ProposedViewSize(width: width.isNaN ? nil : width, height: height.isNaN ? nil : height)
    }

    private func subview(_ index: Int) -> LayoutSubview? {
        guard let subviews, subviews.indices.contains(index) else {
            NSLog("SwiftUI Next: LayoutSubviews index %d is not valid in this call", index)
            return nil
        }
        return subviews[index]
    }

    @objc public var count: Int { subviews?.count ?? 0 }

    @objc(sizeThatFitsAt:width:height:)
    public func sizeThatFits(at index: Int, width: Double, height: Double) -> CGSize {
        subview(index)?.sizeThatFits(Self.proposal(width, height)) ?? .zero
    }

    @objc(placeAt:x:y:anchorX:anchorY:width:height:)
    public func place(at index: Int, x: Double, y: Double, anchorX: Double, anchorY: Double, width: Double, height: Double) {
        subview(index)?.place(at: CGPoint(x: x, y: y), anchor: UnitPoint(x: anchorX, y: anchorY),
                              proposal: Self.proposal(width, height))
    }
}

/// The SwiftUI Layout that a CustomLayout uses. With no delegate it takes no space.
struct NextLayoutHost: Layout {
    let delegate: NXTLayoutDelegate?

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        guard let delegate else { return .zero }
        let proxy = NXTLayoutSubviews(subviews)
        defer { proxy.end() }
        return delegate.sizeThatFits(width: proposal.width ?? .nan, height: proposal.height ?? .nan, subviews: proxy)
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        guard let delegate else { return }
        let proxy = NXTLayoutSubviews(subviews)
        defer { proxy.end() }
        delegate.placeSubviews(bounds: bounds, width: proposal.width ?? .nan, height: proposal.height ?? .nan, subviews: proxy)
    }
}
