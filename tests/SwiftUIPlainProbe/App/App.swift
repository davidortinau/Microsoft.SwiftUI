import SwiftUI

// Plain SwiftUI controls for the Microsoft.SwiftUI runtime probes (no bridge, no extra modifiers).
// -Probe rowtap | ids | idsplain | split | toolbar | toolbarfg | toolbarprimary | hit | seg | spell | tile | listrow | order | tap | geo | env | scaled | btnstyle | layout | extras
@main
struct PlainProbeApp: App {
    var body: some Scene {
        WindowGroup { Root(mode: UserDefaults.standard.string(forKey: "Probe") ?? "rowtap") }
    }
}

struct Root: View {
    let mode: String
    @State private var taps = 0
    @State private var last = "none"
    @State private var answer = ""
    @State private var today = true
    @State private var emailA = ""
    @State private var emailB = ""
    @FocusState private var focus: Int?

    var body: some View {
        switch mode {
        case "ids": ids(tagged: true)
        case "idsplain": ids(tagged: false)
        case "split": split
        case "toolbar": toolbar
        case "toolbarfg": toolbar.foregroundStyle(.foreground)
        case "toolbarprimary": toolbar.foregroundStyle(.primary)
        case "hit": hit
        case "seg": seg
        case "spell": spell
        case "tile": tile
        case "order": order
        case "listrow": listRow
        case "tap": tapProbe
        case "cap": cap
        case "swipe": swipe
        case "listbtn": listButtons
        case "geo": GeoProbe()
        case "env": EnvProbe()
        case "scaled": ScaledProbe()
        case "btnstyle": BtnStyleProbe()
        case "layout": LayoutProbe()
        case "extras": ExtrasProbe()
        case "symbol": SymbolProbe()
        case "hanglazy": HangProbe(lazy: true)
        case "hangvstack": HangProbe(lazy: false)
        case "gridalign": GridAlignProbe()
        case "bright": BrightProbe()
        case "hstack": HStackSpacerProbe()
        case "symscale": SymbolScaleProbe()
        case "labelframe": LabelFrameProbe()
        case "lpstate": PriorityStateProbe()
        case "symfont": SymbolFontProbe()
        case "tabpush": if #available(iOS 26.0, *) { TabPushProbe() }
        case let m where m.hasPrefix("formtap-"): FormTapProbe(variant: String(m.dropFirst(8)))
        case "mapauto": MapAutoProbe()
        case "mappop": MapPopProbe()
        case "nativeview": NativeViewProbe()
        case "mapauto-ignore": MapAutoProbe(ignoreWrites: true)
        case let m where m.hasPrefix("navtitle-"): NavTitleProbe(variant: String(m.dropFirst(9)))
        default: rowTap
        }
    }

    // The Parity27 Form rows: a centred flexible-width borderedProminent button with no row
    // background, a row with two buttons, and a label beside a bordered button.
    var rowTap: some View {
        NavigationStack {
            Form {
                Section { Text("Taps: \(taps)").accessibilityIdentifier("p.taps") }
                Section {
                    HStack {
                        Button("Submit") { taps += 1 }
                            .buttonStyle(.borderedProminent)
                            .accessibilityIdentifier("p.submit")
                    }
                    .frame(maxWidth: .infinity, alignment: .center)
                    .listRowBackground(Color.clear)
                }
                Section {
                    HStack(spacing: 12) {
                        Text("Account").accessibilityIdentifier("p.labeled.label")
                        Button("Thousand") { taps += 1000 }
                            .buttonStyle(.bordered)
                            .accessibilityIdentifier("p.labeled")
                    }
                }
            }
            .navigationTitle("Sign In")
        }
    }

    // Container identifiers as Microsoft.SwiftUI .35 sets them: accessibilityElement(children: .contain) and
    // accessibilityIdentifier. idsplain is the same tree without these modifiers.
    @ViewBuilder func tag(_ view: some View, _ id: String, _ on: Bool) -> some View {
        if on { view.accessibilityElement(children: .contain).accessibilityIdentifier(id) } else { view }
    }

    func ids(tagged: Bool) -> some View {
        tag(VStack {
            Text("Taps: \(taps)").accessibilityIdentifier("p.taps")
            tag(HStack {
                Text("Left").accessibilityIdentifier("p.row.a")
                Button("Row button") { taps += 1 }.accessibilityIdentifier("p.row.button")
            }, "p.row", tagged)
            ScrollView {
                tag(VStack {
                    Text("First item").accessibilityIdentifier("p.item0")
                    Button("Content button") { taps += 10 }.accessibilityIdentifier("p.content.button")
                }, "p.scroll.content", tagged)
            }
            .accessibilityIdentifier("p.scroll")
        }, "p.root", tagged)
    }

    var split: some View {
        tag(NavigationSplitView {
            Form {
                Section {
                    Button { taps += 1 } label: {
                        VStack(alignment: .leading) { Text("Learner"); Text("English to Korean") }
                    }
                    .accessibilityIdentifier("p.profile")
                }
                Section { Text("Taps: \(taps)").accessibilityIdentifier("p.taps") }
            }
            .navigationTitle("Settings")
        } detail: {
            Text("Choose a page")
        }, "p.split", true)
    }

    // .36: Buttons with a Text label in a plain List (the Beans list rows), default style.
    var listButtons: some View {
        NavigationStack {
            List {
                Button { } label: { Text("Add bean") }.accessibilityIdentifier("p.lb.label")
                Button("Sort: A to Z") { }.accessibilityIdentifier("p.lb.title")
            }
            .listStyle(.plain)
            .navigationTitle("Beans")
        }
    }

    // R8-14: plain text toolbar button under a red tint in dark mode.
    var toolbar: some View {
        NavigationStack {
            Form {
                Section {
                    Button("In page") { last = "inpage" }.accessibilityIdentifier("p.inpage")
                    Text("last=\(last)").accessibilityIdentifier("p.last")
                }
            }
            .navigationTitle("Add Resource")
            .navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem { Button("Save") { last = "save" }.accessibilityIdentifier("p.save") }
                ToolbarItem { Button("Go") { last = "tinted" }.tint(Color(red: 0, green: 1, blue: 0)).accessibilityIdentifier("p.tinted") }
                ToolbarItem {
                    Button { last = "add" } label: { Image(systemName: "plus") }
                        .accessibilityLabel("Add").accessibilityIdentifier("p.add")
                }
            }
        }
        .tint(.red)
        .preferredColorScheme(.dark)
    }

    // .35 purity probes: the same compositions as Microsoft.SwiftUI Parity29 (Surface, Button label) and the
    // Map pin label, with no added contentShape.
    // fill nil: no background at all (what a Swift user writes for a box with no fill).
    @ViewBuilder func surface(_ fill: Color?, _ title: String, _ value: Int) -> some View {
        let box = VStack { Text(title).accessibilityIdentifier("p.surf.\(title.lowercased()).text") }
            .padding(24)
            .frame(maxWidth: .infinity)
        if let fill {
            box.background { RoundedRectangle(cornerRadius: 12).fill(fill) }
                .onTapGesture(count: 2) { taps += value }
        } else {
            box.onTapGesture(count: 2) { taps += value }
        }
    }
    func gap(_ id: String, _ value: Int) -> some View {
        Button { taps += value } label: { HStack(spacing: 80) { Text("AAAA"); Text("BBBB") } }
            .accessibilityIdentifier(id)
    }
    var hit: some View {
        NavigationStack {
            ScrollView {
                VStack(spacing: 16) {
                    Text("Taps: \(taps)").accessibilityIdentifier("p.taps")
                    surface(Color(red: 0.8, green: 0.88, blue: 1), "Filled", 1)
                    surface(nil, "Clear", 10)
                    surface(Color.clear, "ClearFill", 1_000_000)
                    gap("p.gap", 100)
                    gap("p.gapplain", 1000).buttonStyle(.plain)
                    ZStack {
                        Color.gray.frame(height: 120).onTapGesture { taps += 10000 }
                        Button { taps += 100000 } label: {
                            Text("Pin").font(.caption.bold()).lineLimit(2)
                                .frame(width: 96, height: 44)
                                .foregroundStyle(.white)
                                .background(Color.brown, in: Capsule())
                        }
                        .buttonStyle(.plain)
                        .accessibilityIdentifier("p.pin")
                    }
                    TextField("Answer", text: $answer).accessibilityIdentifier("p.field")
                    Text("Line two").accessibilityIdentifier("p.line")
                }
                .padding()
            }
            .navigationTitle("Hit test")
        }
    }

    // Slice 1 #11: two full-width buttons with a box style in an HStack with spacing 0 (the same
    // composition as Microsoft.SwiftUI Parity29 -SwiftUIScreen p29seg).
    func mode(_ id: String, _ title: String, _ selected: Bool, _ value: Bool) -> some View {
        Button { today = value } label: { Text(title).lineLimit(nil).truncationMode(.tail) }
            .buttonStyle(BoxStyle(selected: selected))
            .accessibilityAddTraits(selected ? .isSelected : [])
            .accessibilityIdentifier(id)
    }
    var seg: some View {
        NavigationStack {
            ScrollView {
                VStack(spacing: 16) {
                    HStack(spacing: 0) {
                        mode("p.mode.today", "Today's Plan", today, true)
                        mode("p.mode.chooseown", "Choose My Own", !today, false)
                    }
                    .frame(maxWidth: .infinity)
                    .accessibilityElement(children: .contain)
                    .accessibilityIdentifier("p.mode")
                }
                .padding()
            }
            .navigationTitle("Segments")
        }
    }

    // Slice 1 #5: an email field in a LabeledContent row, trailing. A: TextField(_:text:).
    // B: TextField(text:prompt:axis: .horizontal), the initializer that Microsoft.SwiftUI uses.
    var spell: some View {
        NavigationStack {
            Form {
                Section {
                    LabeledContent("Email") {
                        TextField("you@example.com", text: $emailA)
                            .multilineTextAlignment(.trailing)
                            .focused($focus, equals: 1)
                            .accessibilityIdentifier("p.spell.a")
                    }
                    LabeledContent("Axis") {
                        TextField(text: $emailB, prompt: Text("you@example.com"), axis: .horizontal) { Text("you@example.com") }
                            .multilineTextAlignment(.trailing)
                            .focused($focus, equals: 2)
                            .accessibilityIdentifier("p.spell.b")
                    }
                }
                Section { Button("Sign In") { focus = nil }.accessibilityIdentifier("p.spell.submit") }
            }
            .navigationTitle("Spell")
        }
    }
    // .35 review B finding 1: a List row Button whose label is Text, Spacer, chevron.
    var listRow: some View {
        NavigationStack {
            List {
                Text("Taps: \(taps)").accessibilityIdentifier("p.taps")
                Button { taps += 1 } label: {
                    HStack { Text("Plain row"); Spacer(); Image(systemName: "chevron.right") }
                }
                .buttonStyle(.plain).accessibilityIdentifier("p.row.plain")
                Button { taps += 10 } label: {
                    HStack { Text("Automatic row"); Spacer(); Image(systemName: "chevron.right") }
                }
                .accessibilityIdentifier("p.row.auto")
            }
            .navigationTitle("Rows")
        }
    }
    // .36 modifier-order probes O1-O6. Each text carries an inner identifier so its own frame is
    // known; the coloured pixels show where the modifier drew. Pure red and pure blue.
    // The Parity15 board caps: a padded caption in a VStack with frame(maxWidth: 200) and a border,
    // for a short and a long text.
    func capped(_ id: String, _ text: String) -> some View {
        VStack(alignment: .leading, spacing: 0) {
            Text(text).font(.caption).foregroundStyle(.secondary)
        }
        .padding(4)
        .frame(maxWidth: 200)
        .overlay { Rectangle().strokeBorder(Color.blue, lineWidth: 1) }
        .accessibilityElement(children: .contain)
        .accessibilityIdentifier(id)
    }
    /// A plain-style row Button with swipe actions, in both modifier orders.
    var swipe: some View {
        List {
            Button { } label: { Text("Inner plain") }
                .buttonStyle(.plain)
                .swipeActions { Button("Delete", role: .destructive) { }.accessibilityIdentifier("p.swipe.inner.delete") }
                .accessibilityIdentifier("p.swipe.inner")
            Button { } label: { Text("Outer plain") }
                .swipeActions { Button("Delete", role: .destructive) { }.accessibilityIdentifier("p.swipe.outer.delete") }
                .accessibilityIdentifier("p.swipe.outer")
                .buttonStyle(.plain)
        }
    }

    var cap: some View {
        NavigationStack {
            VStack(alignment: .leading, spacing: 12) {
                capped("p.capShort", "Hi")
                capped("p.capLong", "Listen to the sentence, then repeat it aloud at the same speed and with the same rhythm")
            }
            .padding(16)
            .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading)
        }
    }

    var order: some View {
        let red = Color(red: 1, green: 0, blue: 0), blue = Color(red: 0, green: 0, blue: 1)
        return VStack(alignment: .leading, spacing: 24) {
            Text("Order1").accessibilityIdentifier("o1.text").padding(20).background(red)
            Text("Order2").accessibilityIdentifier("o2.text").background(red).padding(20)
            Text("Order3").accessibilityIdentifier("o3.text").frame(width: 200, height: 60).border(blue, width: 2)
            Text("Order4").accessibilityIdentifier("o4.text").border(blue, width: 2).frame(width: 200, height: 60)
            Text("Order5").accessibilityIdentifier("o5.text").padding(12).background(red, in: Capsule()).padding(8)
            Text("Inner").accessibilityIdentifier("o6.inner").padding(20)
            Text("Outer").padding(20).accessibilityIdentifier("o6.outer")
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
    // .36 onTapGesture probes T1-T4. Counts: T1 +1, T2 +10, T3 button +100, T3 row +1000, T4 +10000.
    var tapProbe: some View {
        VStack(alignment: .leading, spacing: 24) {
            Text("Taps: \(taps)").accessibilityIdentifier("t.count")
            Text("Plain").accessibilityIdentifier("t1.text").padding(30).onTapGesture { taps += 1 }
            Text("Shaped").accessibilityIdentifier("t2.text").padding(30).contentShape(Rectangle()).onTapGesture { taps += 10 }
            HStack {
                Button("Child") { taps += 100 }.accessibilityIdentifier("t3.button")
                Text("Row").accessibilityIdentifier("t3.text")
            }
            .padding(30)
            .contentShape(Rectangle())
            .onTapGesture { taps += 1000 }
            Text("Double").accessibilityIdentifier("t4.text").padding(10).onTapGesture(count: 2) { taps += 10000 }
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
    // Parity17 tile: the Microsoft.SwiftUI bootstrap composition (custom ButtonStyle, leading label in a
    // flexible frame, clear RoundedRectangle fill with a clear shadow, border overlay).
    struct TileStyle: ButtonStyle {
        let shadow: Bool
        func makeBody(configuration: Configuration) -> some View {
            configuration.label
                .frame(maxWidth: .infinity, minHeight: 44, maxHeight: .infinity, alignment: .leading)
                .background {
                    if shadow {
                        RoundedRectangle(cornerRadius: 6).fill(Color.clear).shadow(color: Color.clear.opacity(0), radius: 0, x: 0, y: 0)
                    } else {
                        RoundedRectangle(cornerRadius: 6).fill(Color.clear)
                    }
                }
                .overlay { RoundedRectangle(cornerRadius: 6).strokeBorder(Color.gray, lineWidth: 2) }
        }
    }
    var tile: some View {
        VStack {
            Text("Taps: \(taps)").accessibilityIdentifier("p.taps")
            HStack(spacing: 4) {
                Button { taps += 1 } label: { Text("tileA") }.buttonStyle(TileStyle(shadow: true)).accessibilityIdentifier("p.tile.shadow")
                Button { taps += 10 } label: { Text("tileB") }.buttonStyle(TileStyle(shadow: false)).accessibilityIdentifier("p.tile.plain")
            }
            .frame(height: 130)
            Spacer()
        }
        .padding(12)
    }

}

struct BoxStyle: ButtonStyle {
    let selected: Bool
    func makeBody(configuration: Configuration) -> some View {
        let v: CGFloat = selected ? 10 : 6
        configuration.label
            .font(.system(size: 16))
            .foregroundStyle(selected ? Color.white : Color.primary)
            .padding(EdgeInsets(top: v, leading: 16, bottom: v, trailing: 16))
            .frame(maxWidth: .infinity, minHeight: 44, alignment: .center)
            .background { RoundedRectangle(cornerRadius: 6).fill(selected ? Color(red: 0.43, green: 0.56, blue: 0.98) : Color.clear) }
            .overlay { RoundedRectangle(cornerRadius: 6).strokeBorder(selected ? Color(red: 0.43, green: 0.56, blue: 0.98) : Color.gray, lineWidth: 1) }
    }
}

/// The .37 onGeometryChange probes G1-G3 (Parity37Screen p37geo has the same views in C#).
struct GeoProbe: View {
    @State private var size = "none"
    @State private var frame = "none"
    @State private var long = false

    private func f(_ v: CGFloat) -> String { String(format: "%.1f", Double(v)) }

    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(size).accessibilityIdentifier("g.size")
            Text(frame).accessibilityIdentifier("g.frame")
            Text(long ? "Geometry with a longer text" : "Geometry").accessibilityIdentifier("g1.text")
                .padding(10)
                .onGeometryChange(for: CGSize.self, of: { $0.size }, action: { size = "\(f($0.width))x\(f($0.height))" })
            Text("Frame").accessibilityIdentifier("g2.text")
                .onGeometryChange(for: CGRect.self, of: { $0.frame(in: .global) }, action: {
                    frame = "\(f($0.minX)),\(f($0.minY)),\(f($0.width)),\(f($0.height))"
                })
            Button("Grow") { long.toggle() }.accessibilityIdentifier("g.grow")
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

// .37 Environment E1-E7: the same views as Parity37Screen (-SwiftUIScreen p37env).
private struct AccentKey: EnvironmentKey { static let defaultValue = "blue" }
extension EnvironmentValues {
    var accent: String {
        get { self[AccentKey.self] }
        set { self[AccentKey.self] = newValue }
    }
}

private func caseName(_ size: DynamicTypeSize) -> String {
    switch size {
    case .xSmall: "xSmall"
    case .small: "small"
    case .medium: "medium"
    case .large: "large"
    case .xLarge: "xLarge"
    case .xxLarge: "xxLarge"
    case .xxxLarge: "xxxLarge"
    case .accessibility1: "accessibility1"
    case .accessibility2: "accessibility2"
    case .accessibility3: "accessibility3"
    case .accessibility4: "accessibility4"
    case .accessibility5: "accessibility5"
    @unknown default: "unknown"
    }
}

struct SchemeReader: View {
    let id: String
    @Environment(\.colorScheme) private var scheme
    var body: some View {
        VStack(alignment: .leading) { Text("scheme=\(scheme == .dark ? "dark" : "light")").accessibilityIdentifier(id + ".value") }
    }
}

struct SizeReader: View {
    @Environment(\.dynamicTypeSize) private var size
    var body: some View { VStack(alignment: .leading) { Text("size=\(caseName(size))").accessibilityIdentifier("e2.value") } }
}

struct DirectionReader: View {
    @Environment(\.layoutDirection) private var direction
    @Environment(\.locale) private var locale
    var body: some View {
        VStack(alignment: .leading) {
            Text("direction=\(direction == .rightToLeft ? "rightToLeft" : "leftToRight") locale=\(locale.identifier)")
                .accessibilityIdentifier("e3.value")
        }
    }
}

struct AccentReader: View {
    let id: String
    let own: String?
    @Environment(\.accent) private var accent
    var body: some View {
        let root = VStack(alignment: .leading) { Text("accent=\(accent)").accessibilityIdentifier(id + ".value") }
        if let own { root.environment(\.accent, own) } else { root }
    }
}

/// E8: the body starts to use the @Environment value after "e8.read" is tapped (Microsoft.SwiftUI: LateReader).
struct LateReader: View {
    @Environment(\.colorScheme) private var scheme
    @State private var read = false
    @State private var text = ""
    var body: some View {
        VStack(alignment: .leading) {
            Text(read ? "scheme=\(scheme == .dark ? "dark" : "light")" : "none").accessibilityIdentifier("e8.value")
            Button("Read") { read = true }.accessibilityIdentifier("e8.read")
            TextField("Late", text: $text).accessibilityIdentifier("e8.field")
        }
    }
}

struct EnvProbe: View {
    @State private var toggled = false
    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Button("Toggle") { toggled.toggle() }.accessibilityIdentifier("e.toggle")
            VStack { SchemeReader(id: "e1") }.environment(\.colorScheme, toggled ? .light : .dark)
            VStack(alignment: .leading) { SizeReader(); Text("Aa").accessibilityIdentifier("e2.text") }.dynamicTypeSize(.xxxLarge)
            VStack {
                DirectionReader()
                HStack { Text("A").accessibilityIdentifier("e3.a"); Text("B").accessibilityIdentifier("e3.b") }
            }
            .environment(\.layoutDirection, .rightToLeft).environment(\.locale, Locale(identifier: "fr_FR"))
            VStack(alignment: .leading) {
                AccentReader(id: "e4", own: nil)
                AccentReader(id: "e5", own: "red")
                VStack { AccentReader(id: "e6", own: nil) }.environment(\.accent, "inner").environment(\.accent, "outer")
            }
            .environment(\.accent, toggled ? "purple" : "green")
            SchemeReader(id: "e7")
            LateReader()
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

// .37 ScaledMetric M1-M5: the same views as Parity37Screen (-SwiftUIScreen p37scaled).
struct BodyScaled: View {
    let id: String
    @ScaledMetric(relativeTo: .body) private var value = 40.0
    var body: some View { VStack(alignment: .leading) { Text(String(format: "%.2f", value)).accessibilityIdentifier(id + ".value") } }
}

struct LargeTitleScaled: View {
    @ScaledMetric(relativeTo: .largeTitle) private var value = 40.0
    var body: some View { VStack(alignment: .leading) { Text(String(format: "%.2f", value)).accessibilityIdentifier("m3.value") } }
}

struct CaptionScaled: View {
    @ScaledMetric(relativeTo: .caption) private var value = 17.0
    var body: some View { VStack(alignment: .leading) { Text(String(format: "%.2f", value)).accessibilityIdentifier("m4.value") } }
}

struct ScaledProbe: View {
    @State private var toggled = false
    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Button("Toggle") { toggled.toggle() }.accessibilityIdentifier("m.toggle")
            BodyScaled(id: "m1")
            VStack { BodyScaled(id: "m2") }.dynamicTypeSize(.xSmall)
            VStack { LargeTitleScaled() }.dynamicTypeSize(.xxxLarge)
            VStack { CaptionScaled() }.dynamicTypeSize(.accessibility3)
            VStack { BodyScaled(id: "m5") }.dynamicTypeSize(toggled ? .accessibility5 : .large)
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

/// The .37 ButtonStyle probes B1-B5 (Parity37Screen p37btnstyle has the same style in C#).
struct ProbeStyle: ButtonStyle {
    let onPress: () -> Void
    func makeBody(configuration: Configuration) -> some View {
        ProbeStyleBody(configuration: configuration, onPress: onPress)
    }
}

struct ProbeStyleBody: View {
    let configuration: ButtonStyleConfiguration
    let onPress: () -> Void
    @Environment(\.isEnabled) private var isEnabled

    private var role: String {
        switch configuration.role {
        case .some(.destructive): "destructive"
        case .some(.cancel): "cancel"
        default: "none"
        }
    }

    var body: some View {
        HStack(spacing: 8) {
            configuration.label
            Text(isEnabled ? "enabled" : "disabled")
            Text(role)
            if configuration.isPressed {
                Text("pressed").onGeometryChange(for: CGSize.self) { $0.size } action: { _ in onPress() }
            }
        }
        .padding(12)
        .background(Color.blue.opacity(configuration.isPressed ? 0.5 : 1))
    }
}

struct BtnStyleProbe: View {
    @State private var taps = 0
    @State private var presses = 0
    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Text("taps=\(taps)").accessibilityIdentifier("b.taps")
            Text("presses=\(presses)").accessibilityIdentifier("b.presses")
            Button("Tap") { taps += 1 }.accessibilityIdentifier("b1").buttonStyle(ProbeStyle { presses += 1 })
            Button("Off") { taps += 100 }.accessibilityIdentifier("b2").disabled(true).buttonStyle(ProbeStyle { presses += 100 })
            Button("Delete", role: .destructive) { }.accessibilityIdentifier("b3").buttonStyle(ProbeStyle { })
            VStack {
                Button("Inner") { taps += 10 }.accessibilityIdentifier("b4")
                Button("Remove", role: .destructive) { }.accessibilityIdentifier("b5")
            }
            .buttonStyle(ProbeStyle { })
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

/// The .37 Layout probes L1-L4 (Parity37Screen p37layout has the same FlowLayout in C#).
struct ProbeFlowLayout: Layout {
    var spacing: CGFloat

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        let maxWidth = proposal.width ?? .infinity
        var x: CGFloat = 0, y: CGFloat = 0, row: CGFloat = 0, width: CGFloat = 0
        for subview in subviews {
            let size = subview.sizeThatFits(.unspecified)
            if x > 0 && x + size.width > maxWidth { y += row + spacing; x = 0; row = 0 }
            x += size.width
            width = max(width, x)
            x += spacing
            row = max(row, size.height)
        }
        return CGSize(width: width, height: y + row)
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        var x: CGFloat = 0, y: CGFloat = 0, row: CGFloat = 0
        for subview in subviews {
            let size = subview.sizeThatFits(.unspecified)
            if x > 0 && x + size.width > bounds.width { y += row + spacing; x = 0; row = 0 }
            subview.place(at: CGPoint(x: bounds.minX + x, y: bounds.minY + y), anchor: .topLeading, proposal: .unspecified)
            x += size.width + spacing
            row = max(row, size.height)
        }
    }
}

let probeChipWords = ["Espresso", "Latte", "Flat white", "Mocha", "Cortado", "Ristretto", "Lungo", "Cold brew", "Macchiato", "Pour over"]

struct LayoutProbe: View {
    @State private var wide = false
    @State private var loose = false
    @State private var size = "none"
    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack {
                Button("Narrow") { wide.toggle() }.accessibilityIdentifier("l.wide")
                Button("Spacing") { loose.toggle() }.accessibilityIdentifier("l.spacing")
            }
            Text(size).accessibilityIdentifier("l.size")
            ProbeFlowLayout(spacing: loose ? 10 : 4) {
                ForEach(0..<30, id: \.self) { i in
                    Text("\(probeChipWords[i % 10]) \(i)").padding(.horizontal, 6).accessibilityIdentifier("c\(i)")
                }
            }
            .onGeometryChange(for: CGSize.self) { $0.size } action: { s in
                size = String(format: "%.1fx%.1f", s.width, s.height)
            }
            .frame(width: wide ? 200 : 320, alignment: .leading)
            Spacer()
        }
        .padding(.top, 60)
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

// T1-T2 toolbarVisibility(.hidden, for: .tabBar), C1-C2 compositingGroup, S1-S3 a shadow on a shape view,
// on the whole card, and on a composited card. Parity37Screen "extras" has the same views in C#.
struct ExtrasProbe: View {
    @State private var hideBar = false
    @State private var amount = ""
    private let red = Color(.sRGB, red: 1, green: 0, blue: 0)
    private let blue = Color(.sRGB, red: 0, green: 0, blue: 1)

    var body: some View {
        TabView(selection: .constant("x.tab.one")) {
            Tab("One", systemImage: "1.circle", value: "x.tab.one") {
                content.toolbarVisibility(hideBar ? .hidden : .automatic, for: .tabBar)
            }
            .accessibilityIdentifier("x.tab.one")
            Tab("Two", systemImage: "2.circle", value: "x.tab.two") {
                Text("Two").accessibilityIdentifier("x.two")
            }
            .accessibilityIdentifier("x.tab.two")
        }
    }

    private func square(_ color: Color) -> some View { Text("").frame(width: 60, height: 60).background(color) }
    private func pair() -> some View { HStack(spacing: -30) { square(red); square(blue) } }
    private func card(_ id: String) -> some View {
        Text("Card").font(.largeTitle).bold().accessibilityIdentifier(id).padding(16)
    }
    private func label(_ text: String, _ id: String) -> some View { Text(text).accessibilityIdentifier(id) }

    private var content: some View {
        VStack(alignment: .leading, spacing: 8) {
            Button("Hide bar") { hideBar.toggle() }.accessibilityIdentifier("x.hide")
            label("C1", "x.c1")
            pair().opacity(0.5)
            label("C2", "x.c2")
            pair().compositingGroup().opacity(0.5)
            label("S1", "x.s1")
            card("s1.text").background(RoundedRectangle(cornerRadius: 12).fill(.white).shadow(color: red, radius: 0, x: 0, y: 6))
            label("S2", "x.s2")
            card("s2.text").background(RoundedRectangle(cornerRadius: 12).fill(.white)).shadow(color: red, radius: 0, x: 0, y: 6)
            label("S3", "x.s3")
            card("s3.text").background(RoundedRectangle(cornerRadius: 12).fill(.white)).compositingGroup().shadow(color: red, radius: 0, x: 0, y: 6)
            label("End", "x.end")
            TextField("Amount", text: $amount).keyboardType(.decimalPad).accessibilityIdentifier("k1")
        }
        .padding(16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Color(.sRGB, red: 0.9, green: 0.9, blue: 0.9))
    }
}

// Y1-Y3: Image(systemName:) with no color or size inherits the parent style. Parity37Screen "symbol" has the
// same views in C#.
struct SymbolProbe: View {
    private let red = Color(.sRGB, red: 1, green: 0, blue: 0)
    private let blue = Color(.sRGB, red: 0, green: 0, blue: 1)

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            Text("Y1").accessibilityIdentifier("y.1")
            Button { } label: { Image(systemName: "star.fill") }
                .foregroundStyle(.white).font(.title3).padding(12).background(blue)
            Text("Y2").accessibilityIdentifier("y.2")
            HStack { Image(systemName: "star.fill") }.font(.largeTitle).foregroundStyle(red)
            Text("Y3").accessibilityIdentifier("y.3")
            Button { } label: { Image(systemName: "star.fill") }.tint(red)
            Text("End").accessibilityIdentifier("y.end")
        }
        .padding(16)
        .frame(maxWidth: .infinity, alignment: .leading)
        .background(Color(.sRGB, white: 0.9))
    }
}

/// H1: the SentenceStudio choose-own dashboard tree (Quiz session hang). A ScrollView whose content is a
/// LazyVStack (as the Microsoft.SwiftUI Scroll) or a VStack, with a toggle and a 2-column LazyVGrid of plain-style tile
/// buttons. A tap disables every tile (busy) and then pushes a page.
struct HangProbe: View {
    let lazy: Bool
    @State private var busy = false
    @State private var showAll = false
    @State private var path: [String] = []
    static let titles = ["Conversation", "Describe a Scene", "Translate", "Cloze", "Writing", "Diary",
                         "Reading", "Vocabulary Quiz", "Vocabulary Matching", "Shadowing", "How Do You Say",
                         "Minimal Pairs", "Word Association", "Number Drill"]
    var body: some View {
        NavigationStack(path: $path) {
            ScrollView {
                if lazy {
                    LazyVStack(alignment: .leading, spacing: 24) { content }.padding(16)
                } else {
                    VStack(alignment: .leading, spacing: 24) { content }.padding(16)
                }
            }
            .navigationTitle("Study")
            .navigationBarTitleDisplayMode(.inline)
            .navigationDestination(for: String.self) { name in
                Text("Pushed \(name)").accessibilityIdentifier("h.pushed")
            }
        }
    }
    private func card<C: View>(@ViewBuilder _ c: () -> C) -> some View {
        VStack(alignment: .leading, spacing: 8, content: c)
            .padding(16)
            .frame(maxWidth: .infinity, alignment: .leading)
            .background(RoundedRectangle(cornerRadius: 16).fill(Color(white: 0.92)))
    }
    @ViewBuilder var content: some View {
        HStack(spacing: 0) {
            Button("Today") {}.buttonStyle(.bordered).frame(maxWidth: .infinity)
            Button("Choose my own") {}.buttonStyle(.borderedProminent).frame(maxWidth: .infinity)
        }
        card {
            Button("Learning resources (2)") {}.buttonStyle(.bordered).frame(maxWidth: .infinity)
            Text("Korean basics, Travel phrases").font(.footnote)
            Button("Skill profile") {}.buttonStyle(.bordered).frame(maxWidth: .infinity)
            Text("Conversation").font(.footnote)
        }
        Text("Activities").font(.title2.bold())
        Button(showAll ? "Show Less" : "See All") { showAll.toggle() }.buttonStyle(.bordered)
        LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 2), spacing: 8) {
            ForEach(Array((showAll ? Self.titles : Array(Self.titles.prefix(6))).enumerated()), id: \.element) { i, title in
                Button {
                    busy = true
                    DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) { path.append(title); busy = false }
                } label: {
                    card {
                        Image(systemName: "star.fill").imageScale(.large)
                        Text(title).font(.title3.weight(.semibold))
                    }
                    .frame(maxWidth: .infinity, minHeight: 44, alignment: .leading)
                }
                .buttonStyle(.plain)
                .disabled(busy)
                .accessibilityIdentifier("h.tile.\(i)")
            }
        }
        Text("Vocabulary").font(.title2.bold())
        LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 2), spacing: 8) {
            ForEach(0..<4) { i in card { Text("\(i * 17)").font(.title.bold()); Text("Stat \(i)").font(.footnote) } }
        }
        LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 3), spacing: 8) {
            ForEach(0..<6) { i in card { Text("\(i * 3)").font(.title3.bold()); Text("Level \(i)").font(.caption) } }
        }
        card { Text("Summary").font(.headline); Text("You have 42 words due today and 7 new words.") }
        if busy {
            ProgressView("Loading")
            Text("Loading").font(.footnote)
        }
    }
}

/// G1: LazyVGrid default alignment with one short cell in a wide flexible column.
struct GridAlignProbe: View {
    var body: some View {
        VStack(spacing: 0) {
            LazyVGrid(columns: [GridItem(.flexible()), GridItem(.flexible())]) {
                Color(red: 1, green: 0, blue: 0).frame(width: 40, height: 40).accessibilityIdentifier("g.a")
                Color(red: 0, green: 0, blue: 1).frame(width: 40, height: 40).accessibilityIdentifier("g.b")
            }
            .accessibilityElement(children: .contain).accessibilityIdentifier("g.grid")
            Spacer()
        }
    }
}

/// T1: a minimized tab bar (onScrollDown) and a NavigationStack push, with no added expand.
@available(iOS 26.0, *)
struct TabPushProbe: View {
    var body: some View {
        TabView {
            Tab("Study", systemImage: "book") {
                NavigationStack {
                    ScrollView {
                        VStack(alignment: .leading, spacing: 12) {
                            ForEach(1..<30) { i in Text("Row \(i)").frame(maxWidth: .infinity, minHeight: 44, alignment: .leading) }
                            NavigationLink("Open") { Text("Pushed").accessibilityIdentifier("t.pushed") }
                                .accessibilityIdentifier("t.open")
                        }
                        .padding()
                    }
                    .navigationTitle("Study")
                }
            }
            Tab("Settings", systemImage: "gear") { Text("Settings") }
        }
        .tabBarMinimizeBehavior(.onScrollDown)
    }
}

/// B1: .brightness(0.08) (the released press effect) on a grey and a blue square, next to the same squares without it.
struct BrightProbe: View {
    private func square(_ id: String, _ color: Color, _ amount: Double) -> some View {
        Text(" ").accessibilityIdentifier(id).frame(width: 60, height: 60).background(color).brightness(amount)
    }
    var body: some View {
        let grey = Color(red: 0.5, green: 0.5, blue: 0.5), blue = Color(red: 0.2, green: 0.4, blue: 0.8)
        VStack(spacing: 0) {
            HStack(spacing: 0) {
                square("b.grey", grey, 0); square("b.grey.b", grey, 0.08); square("b.blue", blue, 0); square("b.blue.b", blue, 0.08)
            }
            Spacer()
        }
    }
}

/// H3: HStack(Text, Spacer, Circle) with a long Text (Quiz choice row). Row 0 is plain. Rows 1-3 wrap
/// the Spacer in one modifier that the Microsoft.SwiftUI common wrapper applies to every node.
struct HStackSpacerProbe: View {
    private func row<S: View>(_ id: String, _ spacer: S) -> some View {
        HStack(spacing: 8) {
            Text("to be sick or hurt, or tired").font(.title3).accessibilityIdentifier(id)
            spacer
            Circle().frame(width: 24, height: 24)
        }
        .frame(width: 360)
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            row("hs.t0", Spacer())
            row("hs.t1", Spacer().fixedSize(horizontal: false, vertical: false))
            row("hs.t2", Spacer().layoutPriority(0))
            row("hs.t3", Spacer().accessibilityHidden(false))
            row("hs.t4", Group { Spacer() })
            HStack(spacing: 8) {
                Text("to be sick or hurt, or tired").font(.title3).accessibilityIdentifier("hs.t5a")
                Group {
                    Text("to be sick or hurt, or tired").font(.title3).layoutPriority(1).accessibilityIdentifier("hs.t5")
                    Spacer()
                }
            }
            .frame(width: 360)
            VStack(spacing: 0) {
                ScrollView { Text("a") }.accessibilityIdentifier("hs.t6a")
                Group {
                    ScrollView { Text("b") }.layoutPriority(1)
                }
                .fixedSize(horizontal: true, vertical: false)
            }
            .frame(height: 150)
            VStack(spacing: 0) {
                ScrollView { Text("a") }.accessibilityIdentifier("hs.t7a")
                Group {
                    ScrollView { Text("b") }.layoutPriority(1)
                }
            }
            .frame(height: 150)
            Spacer()
        }
        .padding(.top, 20)
    }
}

/// S1: an SF Symbol with no font and .imageScale(.large) in a plain Button (SentenceStudio Reading
/// footer). s.a = released Play, s.b = the same with a 14 pt font on the Button, s.c = released Previous.
struct SymbolScaleProbe: View {
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Button {} label: {
                Image(systemName: "play.fill").imageScale(.large)
                    .padding(.vertical, 6).padding(.horizontal, 10)
            }
            .buttonStyle(.plain).accessibilityIdentifier("s.a")
            Button {} label: {
                Image(systemName: "play.fill").imageScale(.large)
                    .padding(.vertical, 6).padding(.horizontal, 10)
            }
            .buttonStyle(.plain).font(.system(size: 14)).accessibilityIdentifier("s.b")
            Button {} label: {
                Image(systemName: "backward.end.fill").imageScale(.large).padding(6)
            }
            .buttonStyle(.plain).accessibilityIdentifier("s.c")
            Spacer()
        }
        .padding(.top, 20)
    }
}

/// S2: the font of an SF Symbol with no size. f.a = no font (body), f.b = .font(.title) on the image,
/// f.c = .font(.system(size: 30)) on the image, f.d = HStack(Text, Image) with .font(.title) on the HStack,
/// f.e = .imageScale(.large) with no font.
struct SymbolFontProbe: View {
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Button {} label: { Image(systemName: "gearshape") }.buttonStyle(.plain).accessibilityIdentifier("f.a")
            Button {} label: { Image(systemName: "gearshape").font(.title) }.buttonStyle(.plain).accessibilityIdentifier("f.b")
            Button {} label: { Image(systemName: "gearshape").font(.system(size: 30)) }.buttonStyle(.plain).accessibilityIdentifier("f.c")
            Button {} label: { HStack { Text("Gear"); Image(systemName: "gearshape") }.font(.title) }.buttonStyle(.plain).accessibilityIdentifier("f.d")
            Button {} label: { Image(systemName: "gearshape").imageScale(.large) }.buttonStyle(.plain).accessibilityIdentifier("f.e")
            Spacer()
        }
        .padding(.top, 20)
    }
}

/// P1: a plain Button with an 8 pt dot label (SentenceStudio Practice Log day). p.a = the label has
/// .frame(minHeight: 44) (the Microsoft.SwiftUI app), p.b = the Button has .frame(minHeight: 44) (the released app),
/// p.c = the label has .frame(width: 44, height: 44), p.d = no frame (control),
/// p.e = the label has .frame(width: 80, height: 80) (larger than the touch tolerance),
/// p.f = p.e with .contentShape(Rectangle()) after the frame.
struct LabelFrameProbe: View {
    @State private var last = "none"
    @State private var taps = 0
    private var dot: some View { Circle().frame(width: 8, height: 8) }
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text(last).accessibilityIdentifier("p.last")
            Button { taps += 1; last = "p.a \(taps)" } label: { dot.frame(minHeight: 44) }
                .buttonStyle(.plain).accessibilityIdentifier("p.a")
            Button { taps += 1; last = "p.b \(taps)" } label: { dot }
                .buttonStyle(.plain).frame(minHeight: 44).accessibilityIdentifier("p.b")
            Button { taps += 1; last = "p.c \(taps)" } label: { dot.frame(width: 44, height: 44) }
                .buttonStyle(.plain).accessibilityIdentifier("p.c")
            Button { taps += 1; last = "p.d \(taps)" } label: { dot }
                .buttonStyle(.plain).accessibilityIdentifier("p.d")
            Button { taps += 1; last = "p.e \(taps)" } label: { dot.frame(width: 80, height: 80) }
                .buttonStyle(.plain).accessibilityIdentifier("p.e")
            Button { taps += 1; last = "p.f \(taps)" } label: { dot.frame(width: 80, height: 80).contentShape(Rectangle()) }
                .buttonStyle(.plain).accessibilityIdentifier("p.f")
            Spacer()
        }
        .padding(.top, 20).padding(.leading, 40)
    }
}

/// A layoutPriority change on a scrolled ScrollView. Plain SwiftUI keeps the view, so the scroll offset stays.
struct PriorityStateProbe: View {
    @State private var high = false
    @State private var fixed = false
    @State private var nested = false
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text((high ? "p=1" : "p=0") + (fixed ? " f=1" : " f=0") + (nested ? " n=1" : " n=0")).accessibilityIdentifier("lp.value")
            Button("Toggle") { high.toggle() }.accessibilityIdentifier("lp.toggle")
            Button("Fixed") { fixed.toggle() }.accessibilityIdentifier("lp.fixed")
            Button("Nested") { nested.toggle() }.accessibilityIdentifier("lp.nested")
            Group { Group {
            ScrollView {
                VStack(alignment: .leading, spacing: 0) {
                    ForEach(0..<40) { i in Text("Row \(i)").frame(height: 44).accessibilityIdentifier("lp.row.\(i)") }
                }
            }
            .fixedSize(horizontal: fixed, vertical: false)
            .layoutPriority(high ? 1 : 0)
            .accessibilityIdentifier("lp.scroll")
            } }
            .fixedSize(horizontal: nested, vertical: false)
            .layoutPriority(nested ? 1 : 0)
        }
        .padding(20)
    }
}

/// A Sign In shaped Form (a field, a filled button row, a plain row button) with a tap gesture on the
/// Form that clears the field focus. variant: none | tap (contentShape + onTapGesture) |
/// noshape (onTapGesture only) | sim (simultaneousGesture(TapGesture())) | tapbl (tap, and a .borderless
/// row button) | bg (the tap only on a background behind a Form with a hidden scroll background).
struct FormTapProbe: View {
    let variant: String
    @State private var email = ""
    @State private var last = "none"
    @State private var count = 0
    @FocusState private var focused: Bool
    var form: some View {
        Form {
            Section { Text("\(last) \(count)").accessibilityIdentifier("f.last") }
            Section { TextField("Email", text: $email).focused($focused).accessibilityIdentifier("f.email") }
            Section {
                Button("Sign In") { count += 1; last = "signin" }
                    .buttonStyle(.borderedProminent).frame(maxWidth: .infinity)
                    .listRowBackground(Color.clear).accessibilityIdentifier("f.signin")
            }
            Section {
                if variant == "tapbl" {
                    Button("Create one") { count += 1; last = "create" }.buttonStyle(.borderless).accessibilityIdentifier("f.create")
                } else {
                    Button("Create one") { count += 1; last = "create" }.accessibilityIdentifier("f.create")
                }
            }
        }
    }
    var body: some View {
        switch variant {
        case "tap": form.contentShape(Rectangle()).onTapGesture { focused = false }
        case "noshape": form.onTapGesture { focused = false }
        case "sim": form.simultaneousGesture(TapGesture().onEnded { focused = false })
        case "tapbl": form.contentShape(Rectangle()).onTapGesture { focused = false }
        case "bg": form.scrollContentBackground(.hidden)
            .background { Color(.systemGroupedBackground).ignoresSafeArea().onTapGesture { focused = false } }
        default: form
        }
    }
}

// .navigationTitle on a stack root and on a pushed view. "plain" is idiomatic SwiftUI. "nested" is the
// modifier nesting that Microsoft.SwiftUI .39 makes: each Form has an inner .navigationTitle("") (its
// empty Title), the app title is outside it, and the stack root Group has .navigationTitle("").
// "innerempty" has only the inner empty title; "outerempty" has only the empty title on the Group.
struct NavTitleProbe: View {
    let variant: String
    @State private var pushed = false
    private func form(_ name: String) -> some View {
        Form { Section { Text(name).accessibilityIdentifier("t.body") } ; Section { Button("Push") { pushed = true }.accessibilityIdentifier("t.push") } }
    }
    private func inner(_ name: String, title: String) -> some View {
        let empty = variant == "nested" || variant == "innerempty"
        // bg: the title only on a clear background view. bgouter: "Model" on the background and the
        // title outside, as Microsoft.SwiftUI applies Form.Title under the app's modifiers.
        if variant == "bg" {
            return AnyView(form(name).background { Color.clear.navigationTitle(title) })
        }
        if variant == "bgouter" {
            return AnyView(form(name).background { Color.clear.navigationTitle("Model") }.navigationTitle(title))
        }
        return AnyView(form(name).msuiProbeIf(empty) { $0.navigationTitle("") }.navigationTitle(title))
    }
    var body: some View {
        let outer = variant == "nested" || variant == "outerempty"
        NavigationStack {
            Group { inner("root", title: "Beans") }
                .msuiProbeIf(outer) { $0.navigationTitle("") }
                .navigationDestination(isPresented: $pushed) { inner("detail", title: "Edit bean") }
        }
    }
}

extension View {
    @ViewBuilder func msuiProbeIf<V: View>(_ on: Bool, _ change: (Self) -> V) -> some View {
        if on { change(self) } else { self }
    }
}
