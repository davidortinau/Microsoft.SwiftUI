import SwiftUI

struct HitTestingPlain: View {
    @State private var a = 0
    @State private var b = 0
    @State private var c = 0.0
    @State private var d = 0.0

    var body: some View {
        VStack(spacing: 0) {
            Text("a=\(a) b=\(b) c=\(c > 0.5 ? 1 : 0) d=\(d > 0.5 ? 1 : 0)")
            Button("Button A") { a += 1 }.frame(width: 240, height: 80)
            cover("coverA").allowsHitTesting(false)
            Button("Button B") { b += 1 }.frame(width: 240, height: 80)
            cover("coverB")
            Slider(value: $c).frame(width: 240, height: 80)
            cover("coverC").allowsHitTesting(false)
            Slider(value: $d).frame(width: 240, height: 80)
            cover("coverD")
        }
    }

    private func cover(_ id: String) -> some View {
        Text(id).frame(width: 240, height: 80).background(Color.red.opacity(0.3)).offset(y: -80)
    }
}
