import SwiftUI

struct VehicleTypeView: View {
    @Binding var selection: VehicleType
    var body: some View {
        VStack(alignment: .leading, spacing: 24) {
            StepHeading(title: "¿Qué te mueve?", subtitle: "Elige tu tipo de vehículo. Puedes agregar más después.")
            ForEach(VehicleType.allCases) { type in
                Button { selection = type } label: {
                    HStack(spacing: 20) {
                        VehicleGlyph(type: type)
                        Text(type.title).font(.headline).foregroundStyle(.primary)
                        Spacer()
                        Image(systemName: selection == type ? "checkmark.circle.fill" : "circle")
                            .font(.title2).foregroundStyle(selection == type ? Color.blue : Color.secondary)
                    }
                    .padding(14)
                    .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 26))
                    .overlay { RoundedRectangle(cornerRadius: 26).stroke(selection == type ? Color.blue : .clear, lineWidth: 2) }
                }
                .buttonStyle(.plain)
                .accessibilityAddTraits(selection == type ? .isSelected : [])
                .accessibilityIdentifier("vehicleType_\(type.rawValue)")
            }
        }
    }
}

#if DEBUG
#Preview("Tipo de vehículo") { VehicleTypeView(selection: .constant(.car)).padding().background(Color(.systemGroupedBackground)) }
#endif
