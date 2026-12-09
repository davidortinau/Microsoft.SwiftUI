import SwiftUI

struct EditorPlain: View {
    @State private var value = ""
    private var label: String {
        let label = ProcessInfo.processInfo.environment["EDITOR_LABEL"] ?? ""
        return label.isEmpty ? "Write notes" : label
    }

    var body: some View {
        VStack {
            TextEditor(text: $value)
                .frame(minHeight: 120)
                .accessibilityLabel(Text(verbatim: label))
                .accessibilityIdentifier("editor")
                .overlay(alignment: .topLeading) {
                    if value.isEmpty {
                        Text(verbatim: "Write notes").foregroundStyle(.secondary)
                            .padding(.top, 8).padding(.leading, 5)
                            .allowsHitTesting(false).accessibilityHidden(true)
                    }
                }.frame(height: 180)
            Button("Fill editor") { value = "Saved notes" }
            Button("Clear editor") { value = "" }
        }.padding(20)
    }
}
