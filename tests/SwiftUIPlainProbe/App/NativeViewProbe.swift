import SwiftUI
import UIKit

// The G8a spec: a UIViewRepresentable that shows an app-made UIView, as Microsoft.SwiftUI NativeView does.
final class ProbeBox: UIView {
    var size: CGSize { didSet { invalidateIntrinsicContentSize() } }
    init(id: String, size: CGSize, color: UIColor) {
        self.size = size
        super.init(frame: .zero)
        backgroundColor = color
        isAccessibilityElement = true
        accessibilityIdentifier = id
    }
    required init?(coder: NSCoder) { fatalError() }
    override var intrinsicContentSize: CGSize { size }
}

struct ProbeHost: UIViewRepresentable {
    let view: UIView
    func makeUIView(context: Context) -> UIView { view }
    func updateUIView(_ uiView: UIView, context: Context) {}
}

enum ProbeWeak { static weak var fixed: UIView?; static weak var second: UIView? }

struct NativeViewProbe: View {
    @State private var fixed: UIView = ProbeBox(id: "n.fixed", size: CGSize(width: 120, height: 40), color: .systemOrange)
    @State private var framed: UIView = ProbeBox(id: "n.framed", size: CGSize(width: 120, height: 40), color: .systemBlue)
    @State private var none: UIView = {
        let v = UIView(); v.backgroundColor = .systemGreen; v.isAccessibilityElement = true; v.accessibilityIdentifier = "n.none"; return v
    }()
    @State private var shown = true
    @State private var swaps = 0
    @State private var status = "alive=?"
    @State private var hug: UIView = {
        let v = ProbeBox(id: "n.hug", size: CGSize(width: 120, height: 40), color: .systemRed)
        v.setContentHuggingPriority(.required, for: .horizontal); v.setContentHuggingPriority(.required, for: .vertical)
        return v
    }()

    var body: some View {
        VStack(spacing: 8) {
            HStack {
                Button("Grow") { (fixed as? ProbeBox)?.size = CGSize(width: 160, height: 50); (hug as? ProbeBox)?.size = CGSize(width: 160, height: 50) }.accessibilityIdentifier("n.grow")
                Button("Swap") {
                    swaps += 1
                    fixed = ProbeBox(id: "n.fixed", size: CGSize(width: 80, height: 30), color: .systemPurple)
                    ProbeWeak.second = fixed
                }.accessibilityIdentifier("n.swap")
                Button("Remove") { shown = false }.accessibilityIdentifier("n.remove")
                Button("Check") { status = "first=\(ProbeWeak.fixed != nil) second=\(ProbeWeak.second.map { _ in "true" } ?? (swaps > 0 ? "false" : "none"))" }.accessibilityIdentifier("n.check")
            }
            Text(status).accessibilityIdentifier("n.status")
            if shown {
                ProbeHost(view: fixed).id(ObjectIdentifier(fixed))
                ProbeHost(view: framed).frame(width: 200, height: 60)
                ProbeHost(view: none)
                ProbeHost(view: hug)
            }
        }
        .onAppear { ProbeWeak.fixed = fixed }
        .onChange(of: shown) {
            // The probe drops its own reference, so only SwiftUI can keep the view alive.
            if !shown { fixed = UIView() }
        }
    }
}

