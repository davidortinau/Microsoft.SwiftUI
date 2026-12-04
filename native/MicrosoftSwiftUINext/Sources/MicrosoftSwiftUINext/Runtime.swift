import Foundation
import SwiftUI

@objc(NXTNode)
public class NXTNode: NSObject {
    @objc public let key: String

    @objc public init(key: String) {
        self.key = key
        super.init()
    }
}

private enum ApplicationState {
    nonisolated(unsafe) static var root: NXTNode?
}

@objc(NXTApplication)
public final class NXTApplication: NSObject {
    @objc(runWithRoot:)
    public static func run(root: NXTNode) {
        precondition(Thread.isMainThread, "SwiftUI App.main must run on the main thread")
        precondition(ApplicationState.root == nil, "SwiftUI App.main can run only once")
        ApplicationState.root = root
        MainActor.assumeIsolated {
            NextSwiftUIApplication.main()
        }
    }
}

private struct NextSwiftUIApplication: App {
    var body: some Scene {
        WindowGroup {
            if let root = ApplicationState.root {
                nextRender(root)
            }
        }
    }
}
