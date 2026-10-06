import SwiftUI

struct BenefitsView: View {
    let continueAction: () -> Void

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 32) {
                StepHeading(title: "Todo el control\nen un solo lugar", subtitle: "Menos dudas. Más tranquilidad en cada recorrido.")
                Image("WelcomeBackground").resizable().scaledToFill()
                    .frame(height: 190).clipped().clipShape(RoundedRectangle(cornerRadius: 28))
                    .accessibilityHidden(true)
                benefit("Un garage para ti", "Autos, motos y todo lo que te mueve.", symbol: "car.2.fill")
                benefit("Su historia, a mano", "Un lugar para organizar el cuidado de tu vehículo.", symbol: "clock.arrow.circlepath")
                benefit("Empieza con lo que sabes", "Puedes omitir los datos que no recuerdas.", symbol: "checkmark.circle.fill")
            }.padding(24)
        }
        .safeAreaInset(edge: .bottom) {
            PrimaryButton(title: "Crear mi cuenta", action: continueAction)
                .accessibilityIdentifier("benefitsContinue").padding(24)
        }
        .background(Color(.systemGroupedBackground))
    }

    private func benefit(_ title: String, _ subtitle: String, symbol: String) -> some View {
        HStack(alignment: .top, spacing: 16) {
            Image(systemName: symbol).font(.title2).foregroundStyle(.blue)
                .frame(width: 48, height: 48).background(.blue.opacity(0.08), in: RoundedRectangle(cornerRadius: 14))
            VStack(alignment: .leading, spacing: 5) {
                Text(title).font(.headline)
                Text(subtitle).font(.subheadline).foregroundStyle(.secondary)
            }
        }
    }
}

#if DEBUG
#Preview("Beneficios") { NavigationStack { BenefitsView(continueAction: {}) } }
#endif
