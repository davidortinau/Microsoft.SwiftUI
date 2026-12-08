import SwiftUI

struct RuntimeApiPlain: View {
    let mode: String
    @State private var events: [String] = []
    @State private var show = false
    @State private var blue = false

    var body: some View {
        if mode == "press" {
            VStack {
                Text("Hold here").frame(width: 240, height: 100).background(.blue)
                    .onLongPressGesture(minimumDuration: 0.5, maximumDistance: 10,
                        perform: { events.append("perform") },
                        onPressingChanged: { events.append($0 ? "true" : "false") })
                Text(events.joined(separator: ","))
            }
        } else if mode == "sheet" {
            Button("Show sheet") { show = true }
                .sheet(isPresented: $show) {
                    VStack {
                        Text("Sheet content")
                        Button("Change color") { blue = true }
                        Button("Close sheet") { show = false }
                    }.presentationDetents([.medium]).presentationBackground(blue ? Color.blue : Color.red)
                }
        } else {
            VStack(spacing: 0) {
                Button("Toggle transition") {
                    DispatchQueue.main.asyncAfter(deadline: .now() + 2) { show.toggle() }
                }.frame(width: 240, height: 44)
                VStack {
                    if show {
                        Text("Toast").frame(width: 200, height: 60).background(.blue)
                            .transition(.move(edge: .bottom).combined(with: .opacity))
                    }
                }.frame(width: 300, height: 100)
            }.animation(.linear(duration: 4), value: show)
        }
    }
}
