import SwiftUI

struct InitialMileageView: View {
    @Binding var mileage: String
    var body: some View {
        VStack(alignment: .leading, spacing: 32) {
            StepHeading(title: "¿Cuánto camino\nllevan juntos?", subtitle: "Ingresa el kilometraje que muestra el tablero de tu vehículo.")
            HStack(alignment: .firstTextBaseline, spacing: 12) {
                TextField("42350", text: $mileage)
                    .keyboardType(.numberPad).font(.largeTitle.bold()).monospacedDigit()
                    .accessibilityLabel("Kilometraje actual").accessibilityIdentifier("vehicleMileage")
                Text("km").font(.title2).foregroundStyle(.secondary)
            }
            .padding(28).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
            InlineMessage(message: "¿No lo tienes a mano? Puedes dejarlo vacío. No asumiremos que es cero.", isError: false)
        }
    }
}

#if DEBUG
#Preview("Kilometraje inicial") { InitialMileageView(mileage: .constant("42350")).padding(24) }
#endif
