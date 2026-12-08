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
