import SwiftUI
import MapKit

// The BaristaNotes .40 reference: a TabView with tab identifiers, and a Map whose camera position is
// .automatic, with Marker content that a button changes. "m.cam" shows the camera after each move.
struct MapAutoProbe: View {
    struct Pin: Identifiable { let id: String; let title: String; let lat: Double; let lon: Double }
    static let sets: [[Pin]] = [
        [Pin(id: "sea", title: "Seattle", lat: 47.61, lon: -122.33), Pin(id: "por", title: "Portland", lat: 45.52, lon: -122.68)],
        [Pin(id: "eth", title: "Ethiopia", lat: 9.15, lon: 40.49), Pin(id: "ken", title: "Kenya", lat: -0.02, lon: 37.91)],
    ]
    @State private var set = 0
    @State private var position: MapCameraPosition = .automatic
    @State private var cam = "none"
    @State private var tab = "beans"
    // mapauto-ignore: the binding ignores writes (an app that ignores PositionChanged).
    var ignoreWrites = false
    @State private var writes = 0
    private var binding: Binding<MapCameraPosition> {
        ignoreWrites ? Binding(get: { position }, set: { _ in writes += 1 }) : $position
    }

    var body: some View {
        TabView(selection: $tab) {
            Tab("Beans", systemImage: "cup.and.saucer", value: "beans") { Text("beans").accessibilityIdentifier("m.beans") }
                .accessibilityIdentifier("t.beans")
            Tab("Map", systemImage: "map", value: "map") { map }
                .accessibilityIdentifier("t.map")
        }
    }

    var map: some View {
        VStack {
            HStack {
                Button("Other pins") { set = 1 - set }.accessibilityIdentifier("m.pins")
                Button("Region") { position = .region(MKCoordinateRegion(center: .init(latitude: 51.5, longitude: -0.12), span: .init(latitudeDelta: 2, longitudeDelta: 2))) }.accessibilityIdentifier("m.region")
                Button("Auto") { position = .automatic }.accessibilityIdentifier("m.auto")
            }
            Text(cam).accessibilityIdentifier("m.cam")
            Text("auto=\(position == .automatic) user=\(position.positionedByUser) writes=\(writes)").accessibilityIdentifier("m.pos")
            Map(position: binding) {
                ForEach(Self.sets[set]) { pin in
                    Marker(pin.title, coordinate: .init(latitude: pin.lat, longitude: pin.lon))
                }
            }
            .accessibilityIdentifier("m.map")
            .onMapCameraChange(frequency: .onEnd) { c in
                cam = String(format: "%.1f,%.1f", c.region.center.latitude, c.region.center.longitude)
            }
            .frame(height: 400)
        }
    }
}
