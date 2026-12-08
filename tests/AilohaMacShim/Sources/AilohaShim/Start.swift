import AppKit
import AilohaAgent

@_cdecl("ailoha_shim_start")
public func ailohaShimStart() {
    DispatchQueue.main.asyncAfter(deadline: .now() + 2) {
        Task { @MainActor in
            do {
                // AILOHA_AGENT_PORT selects a fixed agent port (no fallback, no broker) so runs do not collide with other sessions.
                if let v = ProcessInfo.processInfo.environment["AILOHA_AGENT_PORT"], let port = UInt16(v) {
                    try await Agent.shared.start(.init(port: port, portFallbackCount: 0, broker: nil))
                } else {
                    try await Agent.shared.start()
                }
                FileHandle.standardError.write("AILOHA_SHIM started\n".data(using: .utf8)!)
            } catch {
                FileHandle.standardError.write("AILOHA_SHIM start failed: \(error)\n".data(using: .utf8)!)
            }
        }
    }
}
