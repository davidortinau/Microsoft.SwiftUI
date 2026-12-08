import SwiftUI

@available(iOS 26.0, *)
struct ButtonRolePlain: View {
    @State private var event = "No action"
    var body: some View {
        NavigationStack {
            Text(event).toolbar {
                ToolbarItem(placement: .cancellationAction) {
                    Button("Close role", role: .close) { event = "Close action" }
                }
                ToolbarItem(placement: .confirmationAction) {
                    Button("Confirm role", role: .confirm) { event = "Confirm action" }
                }
            }
        }
    }
}
