import Foundation
import MicrosoftSwiftUI
import SwiftUI

/// Registers the "sample.rating" kind: a row of stars. The payload is JSON {"value": Int, "max": Int}.
/// A tap on a star sends "rate:<n>". The children show below the stars.
@objc(MSUISampleRatingExtension)
public final class MSUISampleRatingExtension: NSObject, MSUIExtensionProvider {
    // The ABI version that this extension was written for. Do not read MSUIExtensionRegistry.abiVersion here.
    public static let msuiABIVersion = 1

    @MainActor public static func registerKinds() {
        MSUIExtensionRegistry.register(kind: "sample.rating", abiVersion: msuiABIVersion) { context in
            AnyView(RatingView(context: context))
        }
    }
}

/// A provider built for another ABI version. The registry must reject it.
@objc(MSUISampleFutureExtension)
public final class MSUISampleFutureExtension: NSObject, MSUIExtensionProvider {
    public static let msuiABIVersion = 2

    @MainActor public static func registerKinds() {
        MSUIExtensionRegistry.register(kind: "sample.future", abiVersion: msuiABIVersion) { _ in AnyView(EmptyView()) }
    }
}

/// A provider whose second kind collides with "sample.rating". The core must register neither kind.
@objc(MSUISampleCollidingExtension)
public final class MSUISampleCollidingExtension: NSObject, MSUIExtensionProvider {
    public static let msuiABIVersion = 1

    @MainActor public static func registerKinds() {
        MSUIExtensionRegistry.register(kind: "sample.extra", abiVersion: msuiABIVersion) { _ in AnyView(EmptyView()) }
        MSUIExtensionRegistry.register(kind: "sample.rating", abiVersion: msuiABIVersion) { _ in AnyView(EmptyView()) }
    }
}

private struct Rating: Decodable {
    var value: Int
    var max: Int
}

private struct RatingView: View {
    let context: MSUIExtensionContext

    var body: some View {
        let rating = (try? JSONDecoder().decode(Rating.self, from: context.payload)) ?? Rating(value: 0, max: 5)
        VStack(alignment: .leading, spacing: 4) {
            HStack(spacing: 4) {
                ForEach(1...max(rating.max, 1), id: \.self) { index in
                    Button {
                        context.send("rate:\(index)")
                    } label: {
                        Image(systemName: index <= rating.value ? "star.fill" : "star")
                    }
                    .buttonStyle(.plain)
                    .accessibilityIdentifier("\(context.key).star\(index)")
                    .accessibilityValue(index <= rating.value ? "filled" : "empty")
                }
            }
            ForEach(context.children, id: \.key) { child in context.render(child) }
        }
    }
}
