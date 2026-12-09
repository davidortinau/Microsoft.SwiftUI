import SwiftUI

@available(iOS 26.0, *)
struct ToolbarPlain: View {
    @State private var input = ""
    @State private var events: [String] = []
    @FocusState private var focus: Bool

    var body: some View {
        NavigationStack {
            VStack {
                TextField("Type here", text: $input).focused($focus).accessibilityIdentifier("input")
                Text(events.joined(separator: ","))
            }.padding(20)
            .toolbar {
                ToolbarItemGroup(placement: .keyboard) {
                    Button("Left") { events.append("left") }
                    Spacer()
                    Button("Right") { events.append("right") }
                }

                ToolbarSpacer(.flexible, placement: .keyboard)
                ToolbarItem(placement: .keyboard) {
                    Button("Done") { focus = false }
                }
            }
        }
    }
}

struct TrailingToolbarPlain: View {
    @State private var input = ""
    @State private var count = 0
    @State private var closed = 0
    @FocusState private var focus: Bool

    var body: some View {
        NavigationStack {
            VStack {
                TextField("Type here", text: $input).focused($focus).accessibilityIdentifier("input")
                Text("Count \(count)")
                Text("Closed \(closed)")
                Button("Rerender") { count += 1 }
            }.padding(20)
            .toolbar {
                ToolbarItemGroup(placement: .keyboard) {
                    Spacer()
                    Button("Done", systemImage: "xmark") { closed += 1; focus = false }
                        .labelStyle(.iconOnly).accessibilityIdentifier("done")
                }
            }
        }
    }
}
