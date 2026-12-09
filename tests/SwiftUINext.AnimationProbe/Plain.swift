import SwiftUI

@main struct AnimationPlain: App {
    var body: some Scene {
        WindowGroup {
            if ProcessInfo.processInfo.environment["GAP_MODE"] == "date" {
                DatePickerPlain()
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "toolbar" {
                if #available(iOS 26.0, *) { ToolbarPlain() }
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "trailing" {
                TrailingToolbarPlain()
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "roles" {
                if #available(iOS 26.0, *) { ButtonRolePlain() }
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "rolestyle" {
                if #available(iOS 26.0, *) { ButtonRolePlain.RoleStylePlain() }
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "editor" {
                EditorPlain()
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "gradient" {
                GradientPlain()
            } else if ProcessInfo.processInfo.environment["GAP_MODE"] == "hit" {
                HitTestingPlain()
            } else if let mode = ProcessInfo.processInfo.environment["GAP_MODE"],
                      ["press", "sheet", "transition"].contains(mode) {
                RuntimeApiPlain(mode: mode)
            } else {
                Probe()
            }
        }
    }
}

private struct Probe: View {
    @State private var value = 2
    @State private var offset = 80.0
    var body: some View {
        VStack {
            Button("Coalesce 2 to 3 to 2") {
                DispatchQueue.main.asyncAfter(deadline: .now() + 2) {
                    value = 3
                    offset = -80
                    value = 2
                }
            }
            Text("Motion").frame(width: 120, height: 60).background(.red).offset(x: offset)
        }.animation(.linear(duration: 4), value: value)
    }
}
