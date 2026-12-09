import SwiftUI
import AppKit

let mode = ProcessInfo.processInfo.environment["GAP_MODE"] ?? "scroll"
let output = ProcessInfo.processInfo.environment["PROBE_OUTPUT"]!

#if TAB_BAR_ON_MACOS
func unavailableTabBarProbe() -> some View {
    Text("Probe").toolbar(.hidden, for: .tabBar)
}
#endif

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
    private func row(_ i: Int) -> some View {
        Button {} label: {
            HStack(spacing: 8) {
                Image(systemName: "circle").font(.system(size: 18))
                Text(String(format: "Row %02d", i))
                Spacer()
            }
        }.frame(width: 180, height: 28)
    }

    var body: some View {
        VStack(spacing: 0) {
            if mode == "list" {
                List {
                    ForEach(0..<30) { i in row(i) }
                }.listStyle(.sidebar)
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
        let delay: Double = ProcessInfo.processInfo.environment["AILOHA_AGENT_PORT"] == nil ? 10 : 60
        if let resize = ProcessInfo.processInfo.environment["PROBE_RESIZE"] {
            let dimensions = resize.split(separator: ",").map { Double($0)! }
            DispatchQueue.main.asyncAfter(deadline: .now() + 4) {
                guard let window = NSApp.windows.first else { fatalError("No owned window to resize") }
                window.setFrame(CGRect(origin: window.frame.origin,
                    size: CGSize(width: dimensions[0], height: dimensions[1])), display: true)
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
                print("CAPTURE \(path) bounds=\(view.bounds) key=\(window.isKeyWindow) occlusion=\(window.occlusionState) toolbar=\(String(describing: window.toolbar?.isVisible))")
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
            if mode.hasPrefix("modal") {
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
            } else {
                NavigationSplitView(columnVisibility: .constant(.all)) {
                    Sidebar().navigationSplitViewColumnWidth(min: 260, ideal: 260, max: 260)
                        .toolbar(removing: .sidebarToggle)
                } detail: {
                    NavigationStack { Text("Detail") }
                }.frame(minWidth: 600, minHeight: 200).buttonStyle(.plain)
            }
        }.defaultSize(width: mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : mode == "window" ? 1120 : 900,
            height: mode == "window-zero" ? 0 : mode == "window-negative" ? -100 : mode == "window" ? 680 : 450)
    }

    private var fields: some View {
        Form {
            TextField("Account prompt", text: .constant("sample value")).accessibilityIdentifier("account")
            SecureField("Secret prompt", text: .constant("sample")).accessibilityIdentifier("secret")
        }.formStyle(.grouped)
    }
}
