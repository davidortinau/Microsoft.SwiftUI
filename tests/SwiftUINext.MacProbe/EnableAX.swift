import ApplicationServices
import Foundation

// SwiftUI creates its in-process AX tree after an external client connects.
guard CommandLine.arguments.count == 2, let pid = Int32(CommandLine.arguments[1]) else {
    fatalError("Usage: EnableAX <owned probe PID>")
}
guard AXIsProcessTrusted() else { fatalError("AX client requires Accessibility permission") }
let app = AXUIElementCreateApplication(pid)
for _ in 0..<50 {
    var value: CFTypeRef?
    if AXUIElementCopyAttributeValue(app, kAXRoleAttribute as CFString, &value) == .success {
        print("AX client connected to owned PID \(pid)")
        exit(0)
    }
    Thread.sleep(forTimeInterval: 0.1)
}
fatalError("Cannot connect to owned probe AX")
