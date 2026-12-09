import SwiftUI

struct DatePickerPlain: View {
    @State private var date = Date(timeIntervalSince1970: 1796731200)
    @State private var reject = false
    @State private var calls = 0
    var body: some View {
        VStack(spacing: 8) {
            DatePicker("Choose date", selection: Binding(get: { date }, set: {
                if ProcessInfo.processInfo.environment["GAP_SILENT"] != "1" { calls += 1 }
                if !reject { date = $0 }
            }), in: Date(timeIntervalSince1970: 1796601600)...Date(timeIntervalSince1970: 1797811140),
            displayedComponents: .date).datePickerStyle(.graphical)
            Text(date.formatted(.iso8601.year().month().day().dateSeparator(.dash)))
            Text("calls=\(calls)")
            Button("Set December 12") { date = Date(timeIntervalSince1970: 1797076800) }
            Button("Reject changes") { reject = true }
        }.padding(20).environment(\.locale, Locale(identifier: "en_US"))
    }
}
