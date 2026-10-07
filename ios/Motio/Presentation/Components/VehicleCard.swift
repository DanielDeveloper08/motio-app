import SwiftUI

struct VehicleCard: View {
    let vehicle: Vehicle
    @Environment(\.colorScheme) private var colorScheme
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        VStack(spacing: 8) {
            // Cabecera Mínima: Título y Estado de Salud
            HStack(alignment: .center) {
                Text(vehicle.title)
                    .font(.headline.weight(.bold))
                    .foregroundStyle(.primary)
                    .lineLimit(1)

                Spacer(minLength: 8)

                HealthBadge(status: vehicle.status)
            }

            // Silueta Protagónica Flotante (aprovecha la altura sin marcos azules)
            VehicleCatalogImageView(
                year: vehicle.year,
                make: vehicle.brand,
                model: vehicle.model,
                type: vehicle.type,
                width: nil,
                height: 110,
                cornerRadius: 0,
                showsBackground: false
            )
            .padding(.vertical, -2)

            // Pie Mínimo: Kilometraje y Flecha
            HStack(alignment: .center) {
                Text(vehicle.mileageLabel)
                    .font(.subheadline.weight(.semibold))
                    .foregroundStyle(.secondary)
                    .monospacedDigit()

                Spacer()

                Image(systemName: "chevron.right")
                    .font(.caption2.weight(.bold))
                    .foregroundStyle(.tertiary)
            }
        }
        .padding(.horizontal, 18)
        .padding(.vertical, 14)
        .frame(minHeight: 146)
        .background(cardGradient, in: RoundedRectangle(cornerRadius: 22, style: .continuous))
        .overlay(cardBorder)
        .shadow(color: Color.black.opacity(colorScheme == .dark ? 0.25 : 0.04), radius: 10, x: 0, y: 3)
        .accessibilityElement(children: .combine)
        .accessibilityLabel("\(vehicle.title), \(vehicle.mileageLabel), estado: \(vehicle.status.title)")
        .accessibilityHint("Toca para abrir la salud del vehículo")
    }

    private var cardGradient: LinearGradient {
        LinearGradient(
            colors: colorScheme == .dark
                ? [
                    Color(red: 0.10, green: 0.13, blue: 0.22),
                    Color(red: 0.05, green: 0.08, blue: 0.16)
                ]
                : [
                    Color.white,
                    Color(red: 0.93, green: 0.96, blue: 1.0)
                ],
            startPoint: .topLeading,
            endPoint: .bottomTrailing
        )
    }

    private var cardBorder: some View {
        RoundedRectangle(cornerRadius: 22, style: .continuous)
            .stroke(
                LinearGradient(
                    colors: [
                        colorScheme == .dark ? MotioTheme.neonCyan.opacity(0.35) : Color.white,
                        colorScheme == .dark ? MotioTheme.electricBlue.opacity(0.25) : MotioTheme.electricBlue.opacity(0.12),
                        Color.clear
                    ],
                    startPoint: .topLeading,
                    endPoint: .bottomTrailing
                ),
                lineWidth: 1
            )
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
        VStack(spacing: 18) {
            ForEach(0..<2) { _ in VehicleCard(vehicle: PreviewDataSafe.skeletonVehicle).redacted(reason: .placeholder) }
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
