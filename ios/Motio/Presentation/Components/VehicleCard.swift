import SwiftUI

struct VehicleCard: View {
    let vehicle: Vehicle
    var body: some View {
        HStack(spacing: 16) {
            VehicleGlyph(type: vehicle.type)
            VStack(alignment: .leading, spacing: 7) {
                Text(vehicle.title).font(.headline)
                Text(vehicle.subtitle).font(.caption).foregroundStyle(.secondary)
                Text(vehicle.mileageLabel).font(.subheadline.weight(.semibold)).monospacedDigit()
                HealthBadge(status: vehicle.status)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
        .padding(16)
        .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 26))
        .accessibilityElement(children: .combine)
    }
}

#if DEBUG
#Preview("Vehículo") { VehicleCard(vehicle: PreviewData.vehicle).padding().background(Color(.systemGroupedBackground)) }
#endif
#if DEBUG
#Preview("Vehículo · oscuro") { VehicleCard(vehicle: PreviewData.vehicle).padding().preferredColorScheme(.dark) }
#endif

struct GarageSkeleton: View {
    var body: some View {
        VStack(spacing: 16) {
            ForEach(0..<3) { _ in VehicleCard(vehicle: PreviewDataSafe.skeletonVehicle).redacted(reason: .placeholder) }
        }.accessibilityElement(children: .ignore).accessibilityLabel("Cargando vehículos")
    }
}

// Skeleton values never enter repositories or the actual garage collection.
private enum PreviewDataSafe {
    static let skeletonVehicle = Vehicle(id: UUID(), type: .car, brand: "Vehículo", model: "", year: 2022,
        engine: nil, plate: nil, nickname: nil, fuelType: .unknown, acquiredOn: nil, mileage: 0, mileageRecordedAt: nil, status: .unconfigured)
}

#if DEBUG
#Preview("Cargando garage") { GarageSkeleton().padding().background(Color(.systemGroupedBackground)) }
#endif
