import SwiftUI
import AppKit

let mode = ProcessInfo.processInfo.environment["GAP_MODE"] ?? "scroll"
let output = ProcessInfo.processInfo.environment["PROBE_OUTPUT"]!

#if TAB_BAR_ON_MACOS
func unavailableTabBarProbe() -> some View {
    Text("Probe").toolbar(.hidden, for: .tabBar)
}
#endif

func cascadeFont(_ fallback: String) -> Font {
    let cascade = CTFontDescriptorCreateWithNameAndSize(fallback as CFString, 28)
    let attributes = [kCTFontNameAttribute: "Neucha", kCTFontCascadeListAttribute: [cascade]] as CFDictionary
    return Font(CTFontCreateWithFontDescriptor(CTFontDescriptorCreateWithAttributes(attributes), 28, nil))
}

func dumpAccessibility(_ value: NSObject, seen: inout Set<ObjectIdentifier>) {
    guard seen.insert(ObjectIdentifier(value)).inserted else { return }
    for attribute in ["accessibilityIdentifier", "accessibilityLabel", "accessibilityHelp", "accessibilityValue"] {
        let selector = NSSelectorFromString(attribute)
        if value.responds(to: selector), let result = value.perform(selector)?.takeUnretainedValue() {
            print("AX \(attribute)=\(result)")
        }
    }
    let selector = NSSelectorFromString("accessibilityChildren")
    if value.responds(to: selector),
       let children = value.perform(selector)?.takeUnretainedValue() as? [NSObject] {
        for child in children { dumpAccessibility(child, seen: &seen) }
    }
}

struct Sidebar: View {
    @ViewBuilder
    private func row(_ i: Int) -> some View {
        let button = Button {} label: {
            if mode.hasPrefix("sidebar") {
                HStack(spacing: 8) {
                    Image(systemName: "circle").font(.system(size: 18)).frame(width: 22, height: 22)
                    Text(String(format: "Row %02d", i))
                    Spacer()
                }.padding(EdgeInsets(top: 10, leading: 16, bottom: 10, trailing: 8))
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .background(i == 0 ? Color.gray.opacity(0.15) : Color.clear)
                    .clipShape(RoundedRectangle(cornerRadius: 8))
            } else {
                HStack(spacing: 8) {
                    Image(systemName: "circle").font(.system(size: 18))
                    Text(String(format: "Row %02d", i))
                    Spacer()
                }
            }
        }.accessibilityIdentifier("row-\(i)")
        if mode.hasPrefix("sidebar") { button }
        else { button.frame(width: 180, height: 28) }
    }

    var body: some View {
        VStack(spacing: 0) {
            if mode == "list" {
                List {
                    ForEach(0..<30) { i in row(i) }
                }.listStyle(.sidebar)
            } else if mode.hasPrefix("sidebar") {
                ScrollView {
                    VStack(alignment: .leading, spacing: 4) {
                        ForEach(0..<8) { i in row(i) }
                        Divider().padding(.vertical, 8)
                        ForEach(8..<12) { i in row(i) }
                    }.padding(8)
                }
            } else {
                ScrollView {
                    VStack(alignment: .leading, spacing: 0) {
                        ForEach(0..<30) { i in row(i) }
                    }
                }
            }
            Divider()
            Button("Footer") {}
        }
    }
}

@main struct Plain: App {
    init() {
        if let path = ProcessInfo.processInfo.environment["FONT_PATH"] {
            var error: Unmanaged<CFError>?
            guard CTFontManagerRegisterFontsForURL(URL(fileURLWithPath: path) as CFURL, .process, &error) else {
                fatalError("Cannot register \(path): \(String(describing: error?.takeRetainedValue()))")
            }
        }
        let delay: Double = ProcessInfo.processInfo.environment["AILOHA_AGENT_PORT"] == nil ? 10 : 60
        if let resize = ProcessInfo.processInfo.environment["PROBE_RESIZE"] {
            let dimensions = resize.split(separator: ",").map { Double($0)! }
            DispatchQueue.main.asyncAfter(deadline: .now() + 4) {
                guard let window = NSApp.windows.first else { fatalError("No owned window to resize") }
                window.setFrame(CGRect(origin: window.frame.origin,
                    size: CGSize(width: dimensions[0], height: dimensions[1])), display: true)
                print(String(format: "RESIZED %.1f %.1f", window.frame.width, window.frame.height))
                fflush(stdout)
            }
        }
        if ProcessInfo.processInfo.environment["PROBE_SCROLL_BOTTOM"] != nil {
            // An outside `screencapture -l` takes on-screen images before and after this scroll.
            DispatchQueue.main.asyncAfter(deadline: .now() + 3) {
                for window in NSApp.windows { print("WINDOW \(window.windowNumber)") }
                fflush(stdout)
            }
            DispatchQueue.main.asyncAfter(deadline: .now() + 6) {
                func scroll(_ view: NSView) {
                    if let scrollView = view as? NSScrollView, let document = scrollView.documentView {
                        let clip = scrollView.contentView.bounds.height
                        let from = scrollView.contentView.bounds.minY
                        let bottom = document.isFlipped ? max(0, document.frame.height - clip) : 0
                        scrollView.contentView.scroll(to: NSPoint(x: 0, y: bottom))
                        scrollView.reflectScrolledClipView(scrollView.contentView)
                        // The clip's edges in window points from the top, for the pixel checks.
                        let frame = scrollView.contentView.convert(scrollView.contentView.bounds, to: nil)
                        let height = scrollView.window?.contentView?.bounds.height ?? 0
                        print(String(format: "SCROLLED document=%.1f clip=%.1f from=%.1f y=%.1f clipTop=%.1f clipBottom=%.1f windowHeight=%.1f",
                            document.frame.height, clip, from, bottom, height - frame.maxY, height - frame.minY, height))
                        fflush(stdout)
                    }
                    view.subviews.forEach(scroll)
                }
                NSApp.windows.compactMap(\.contentView).forEach(scroll)
            }
        }
        DispatchQueue.main.asyncAfter(deadline: .now() + delay) {
            for (index, window) in NSApp.windows.enumerated() {
                guard let view = window.contentView else { continue }
                var seen = Set<ObjectIdentifier>()
                dumpAccessibility(view, seen: &seen)
                guard let bitmap = view.bitmapImageRepForCachingDisplay(in: view.bounds) else { fatalError("No bitmap") }
                view.cacheDisplay(in: view.bounds, to: bitmap)
                guard let png = bitmap.representation(using: .png, properties: [:]) else { fatalError("No PNG") }
                let path = "\(output)/plain-\(mode)-\(index).png"
                do { try png.write(to: URL(fileURLWithPath: path)) } catch { fatalError("\(error)") }
                print("CAPTURE \(path) bounds=\(view.bounds) key=\(window.isKeyWindow) occlusion=\(window.occlusionState) toolbar=\(String(describing: window.toolbar?.isVisible)) topInset=\(window.frame.height - window.contentLayoutRect.height)")
                if let frame = view.superview {
                    guard let bitmap = frame.bitmapImageRepForCachingDisplay(in: frame.bounds) else { fatalError("No frame bitmap") }
                    frame.cacheDisplay(in: frame.bounds, to: bitmap)
                    guard let png = bitmap.representation(using: .png, properties: [:]) else { fatalError("No frame PNG") }
                    do { try png.write(to: URL(fileURLWithPath: "\(output)/plain-\(mode)-frame-\(index).png")) }
                    catch { fatalError("\(error)") }
                }
            }
            NSApp.terminate(nil)
        }
    }

    var body: some Scene {
        WindowGroup {
            if mode == "font" {
                VStack(alignment: .leading, spacing: 8) {
                    Text("한국어 Hello").font(.custom("Neucha", fixedSize: 28))
                    Text("한국어 Hello").font(cascadeFont("AppleSDGothicNeo-Regular"))
                    Text("한국어 Hello").font(cascadeFont("AppleSDGothicNeo-Bold"))
                }.padding(12).background(Color.white).foregroundStyle(Color.black)
            } else if mode == "hscroll" {
                ScrollView(.horizontal) {
                    HStack(spacing: 8) {
                        ForEach(0..<12) { i in
                            Text("").frame(width: 60, height: 40)
                                .background([Color.red, .green, .blue, .orange][i % 4])
                        }
                    }
                }.accessibilityIdentifier("hscroll").frame(width: 300, height: 80)
            } else if mode == "uniform-scale" {
                HStack(spacing: 80) {
                    Text("").frame(width: 40, height: 40).background(Color.red).scaleEffect(1.5)
                    Text("").frame(width: 40, height: 40).background(Color.blue).scaleEffect(1.5, anchor: .topLeading)
                    Text("").frame(width: 40, height: 40).background(Color.green).scaleEffect(x: 1.5)
                    Text("").frame(width: 40, height: 40).background(Color.yellow).scaleEffect(y: 1.5)
                }
            } else if mode.hasPrefix("modal") {
                VStack(spacing: 20) {
                    Button("Background action") {}.accessibilityIdentifier("background")
                        .accessibilityHidden(mode == "modal-open" || mode == "modal-hidden-only")
                    if mode != "modal-closed" {
                        VStack {
                            Text("Modal card")
                            Button("Modal action") {}.accessibilityIdentifier("modal-action")
                        }.frame(width: 240, height: 120)
                            .accessibilityElement(children: .contain)
                            .accessibilityAddTraits(mode == "modal-no-traits" || mode == "modal-hidden-only" ? [] : .isModal)
                            .accessibilityIdentifier("modal-card")
                    }
                }
            } else if mode.hasPrefix("labels") {
                if mode == "labels-hidden" {
                    fields.labelsHidden()
                } else {
                    fields
                }
            } else if mode.hasPrefix("toolbar") {
                VStack {
                    Text("Window toolbar probe")
                }.frame(minWidth: 600, minHeight: 200)
                    .toolbar {
                        ToolbarItem(placement: .primaryAction) { Button("Tools") {} }
                    }
                    .toolbarVisibility(mode == "toolbar-hidden" ? .hidden : .visible, for: .windowToolbar)
            } else if mode.hasPrefix("window") {
                VStack(spacing: 20) {
                    Text("WindowGroup defaultSize 1120 x 680")
                    Button("Help target") {}.help(Text(verbatim: "API: local | version 1"))
                    HStack {
                        Image(systemName: "arrow.left.square").font(.system(size: 48))
                        Image(systemName: "arrow.left.square").font(.system(size: 48)).scaleEffect(x: -1)
                        Image(systemName: "arrow.left.square").font(.system(size: 48))
                            .scaleEffect(x: -0.75, y: 1.25, anchor: .topLeading)
                    }
                }
            } else if mode.hasPrefix("l3") {
                l3Split
            } else {
                if mode.hasPrefix("sidebar") { split.navigationSplitViewStyle(.balanced) }
                else { split }
            }
        }.defaultSize(width: mode.hasPrefix("sidebar") && mode != "sidebar-scroll" ? 1280 : mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : mode == "window" ? 1120 : 900,
            height: mode.hasPrefix("sidebar") ? (mode == "sidebar-scroll" ? 700 : mode == "sidebar-short" ? 420 : 900) : mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : mode == "window" ? 680 : 450)
    }

    private var split: some View {
        NavigationSplitView(columnVisibility: .constant(.all)) {
            Sidebar().toolbar(removing: .sidebarToggle)
                .navigationSplitViewColumnWidth(min: 260, ideal: 260, max: 260)
        } detail: {
            NavigationStack { Text("Detail") }
        }.frame(minWidth: 600, minHeight: 200).buttonStyle(.plain)
    }

    // KD-SH-L3: a detail page with and without a primaryAction item, optionally with the
    // window toolbar forced visible. The red bar marks the top of the detail content.
    private var l3Split: some View {
        NavigationSplitView(columnVisibility: .constant(.all)) {
            if mode.contains("-toggle") {
                Sidebar().navigationSplitViewColumnWidth(min: 260, ideal: 260, max: 260)
            } else {
                Sidebar().toolbar(removing: .sidebarToggle)
                    .navigationSplitViewColumnWidth(min: 260, ideal: 260, max: 260)
            }
        } detail: {
            NavigationStack {
                let page = VStack(spacing: 0) {
                    Text("").frame(maxWidth: .infinity, minHeight: 40, maxHeight: 40).background(Color.red)
                    Spacer()
                }
                let items = page.toolbar {
                    if mode.hasPrefix("l3-items") {
                        ToolbarItem(placement: .primaryAction) { Button("Refresh") {} }
                    }
                }
                if mode.hasSuffix("-visible") { items.toolbarVisibility(.visible, for: .windowToolbar) }
                else { items }
            }
        }.navigationSplitViewStyle(.balanced).frame(minWidth: 600, minHeight: 200).buttonStyle(.plain)
    }

    private var fields: some View {
        Form {
            TextField("Account prompt", text: .constant("sample value")).accessibilityIdentifier("account")
            SecureField("Secret prompt", text: .constant("sample")).accessibilityIdentifier("secret")
        }.formStyle(.grouped)
    }
}
