import SwiftUI

struct GradientPlain: View {
    @State private var reversed = false
    var body: some View {
        let gradient = LinearGradient(
            colors: [.red, .blue],
            startPoint: reversed ? .trailing : .leading,
            endPoint: reversed ? .leading : .trailing)
        let stops = LinearGradient(stops: [
            .init(color: .red, location: 0), .init(color: .green, location: 0.2),
            .init(color: .blue, location: 1)
        ], startPoint: .top, endPoint: .bottom)
        VStack(spacing: 16) {
            Text("").frame(width: 240, height: 60).background(Rectangle().fill(gradient))
            Text("").frame(width: 240, height: 60).background(stops)
            Text("Gradient").font(.system(size: 40)).foregroundStyle(gradient)
            Button("Reverse gradient") { reversed.toggle() }
        }
    }
}
