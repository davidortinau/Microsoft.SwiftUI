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

    @available(iOS 26.0, *)
    struct RoleStylePlain: View {
        @State private var event = "No action"
        var body: some View {
            VStack {
                Button("Close role", role: .close) { event = "Close action" }.accessibilityIdentifier("close")
                Button("Confirm role", role: .confirm) { event = "Confirm action" }.accessibilityIdentifier("confirm")
                Button("No role") { event = "No role action" }.accessibilityIdentifier("none")
                Text(event)
            }.buttonStyle(RoleReportingStyle())
        }

        private struct RoleReportingStyle: ButtonStyle {
            func makeBody(configuration: Configuration) -> some View {
                let role = configuration.role == .close ? "close" : configuration.role == .confirm ? "confirm" : ""
                VStack {
                    configuration.label
                    Text("role=" + role)
                }
            }
        }
    }
}
