import SwiftUI

struct PrimaryButton: View {
    let title: String
    var isLoading = false
    var action: () -> Void
    var body: some View {
        Button(action: action) {
            HStack(spacing: 10) {
                if isLoading { ProgressView().tint(.white) }
                Text(title).fontWeight(.semibold)
            }
            .frame(maxWidth: .infinity).frame(minHeight: 40)
        }
        .buttonStyle(.glassProminent)
        .controlSize(.large)
        .disabled(isLoading)
    }
}

struct InlineMessage: View {
    let message: String
    var isError = true
    var body: some View {
        Label(message, systemImage: isError ? "exclamationmark.circle.fill" : "info.circle")
            .font(.subheadline)
            .foregroundStyle(isError ? Color.red : Color.secondary)
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(16)
            .background(isError ? Color.red.opacity(0.08) : Color.blue.opacity(0.06), in: RoundedRectangle(cornerRadius: 16))
            .accessibilityIdentifier(isError ? "errorMessage" : "infoMessage")
    }
}

struct StepHeading: View {
    let title: String
    let subtitle: String
    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            Text(title).font(.largeTitle.bold()).tracking(-0.8)
            Text(subtitle).font(.body).foregroundStyle(.secondary)
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}

struct VehicleGlyph: View {
    let type: VehicleType
    var body: some View {
        Image(systemName: type.symbol)
            .font(.system(size: 50, weight: .medium))
            .foregroundStyle(.blue.gradient)
            .frame(width: 108, height: 96)
            .background(.blue.opacity(0.07), in: RoundedRectangle(cornerRadius: 22))
            .accessibilityHidden(true)
    }
}

struct UnconfiguredBadge: View {
    var body: some View {
        Label("Sin plan", systemImage: "calendar")
            .labelStyle(.titleAndIcon)
            .font(.caption.weight(.medium))
            .foregroundStyle(.secondary)
            .padding(.horizontal, 10).padding(.vertical, 6)
            .background(.quaternary, in: Capsule())
            .accessibilityLabel("Sin mantenimientos configurados")
    }
}

extension VehicleHealthStatus {
    var color: Color { switch self { case .upToDate: .green; case .dueSoon: .orange; case .overdue: .red; case .unconfigured: .secondary } }
}

extension MaintenanceStatus {
    var color: Color { switch self { case .upToDate: .green; case .dueSoon: .orange; case .overdue: .red; case .unknown: .secondary } }
}

struct HealthBadge: View {
    let status: VehicleHealthStatus
    var body: some View {
        Label(status.title, systemImage: status.symbol)
            .font(.caption.weight(.semibold)).foregroundStyle(status.color)
            .padding(.horizontal, 10).padding(.vertical, 6)
            .background(status.color.opacity(0.12), in: Capsule())
            .accessibilityLabel("Estado: \(status.title)")
    }
}

struct MaintenanceBadge: View {
    let status: MaintenanceStatus
    var body: some View {
        Label(status.title, systemImage: status.symbol)
            .font(.caption2.weight(.bold)).foregroundStyle(status.color)
            .padding(.horizontal, 9).padding(.vertical, 5)
            .background(status.color.opacity(0.12), in: Capsule())
            .accessibilityLabel("Estado: \(status.title)")
    }
}

struct StateContainer<Content: View>: View {
    let isLoading: Bool; let error: String?; let retry: () -> Void; @ViewBuilder let content: () -> Content
    var body: some View {
        if isLoading { ProgressView("Actualizando…").frame(maxWidth: .infinity, minHeight: 220) }
        else if let error { VStack(spacing: 16) { InlineMessage(message: error); Button("Reintentar", action: retry).buttonStyle(.borderedProminent) }.padding() }
        else { content() }
    }
}

#if DEBUG
#Preview("Componentes") {
    VStack(spacing: 24) {
        VehicleGlyph(type: .car)
        UnconfiguredBadge()
        InlineMessage(message: "Puedes completar los datos más adelante.", isError: false)
        PrimaryButton(title: "Continuar") { }
    }.padding()
}
#endif
