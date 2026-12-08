import AppKit
import AilohaAgent

@_cdecl("ailoha_shim_start")
public func ailohaShimStart() {
    DispatchQueue.main.asyncAfter(deadline: .now() + 2) {
        Task { @MainActor in
            do {
                try await Agent.shared.start()
                FileHandle.standardError.write("AILOHA_SHIM started\n".data(using: .utf8)!)
            } catch {
                FileHandle.standardError.write("AILOHA_SHIM start failed: \(error)\n".data(using: .utf8)!)
            }
        }
    }
}
