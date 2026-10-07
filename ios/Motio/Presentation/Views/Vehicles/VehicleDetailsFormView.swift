import PhotosUI
import SwiftUI

struct VehicleColorOption: Identifiable, Equatable {
    let id: String
    let name: String
    let color: Color
    let borderColor: Color?

    static let all: [VehicleColorOption] = [
        VehicleColorOption(id: "white", name: "Blanco", color: .white, borderColor: Color.gray.opacity(0.35)),
        VehicleColorOption(id: "black", name: "Negro", color: Color(red: 0.1, green: 0.1, blue: 0.1), borderColor: nil),
        VehicleColorOption(id: "silver", name: "Plata", color: Color(red: 0.78, green: 0.78, blue: 0.8), borderColor: nil),
        VehicleColorOption(id: "gray", name: "Gris", color: Color(red: 0.45, green: 0.45, blue: 0.47), borderColor: nil),
        VehicleColorOption(id: "red", name: "Rojo", color: Color(red: 0.85, green: 0.15, blue: 0.15), borderColor: nil),
        VehicleColorOption(id: "blue", name: "Azul", color: Color(red: 0.12, green: 0.45, blue: 0.85), borderColor: nil),
        VehicleColorOption(id: "green", name: "Verde", color: Color(red: 0.15, green: 0.55, blue: 0.25), borderColor: nil),
        VehicleColorOption(id: "yellow", name: "Amarillo", color: Color(red: 0.95, green: 0.75, blue: 0.1), borderColor: nil),
        VehicleColorOption(id: "orange", name: "Naranja", color: Color(red: 0.95, green: 0.45, blue: 0.05), borderColor: nil),
        VehicleColorOption(id: "brown", name: "Café", color: Color(red: 0.45, green: 0.3, blue: 0.2), borderColor: nil)
    ]
}

struct VehicleColorPickerView: View {
    @Binding var selectedColorId: String

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack {
                Text("Color exterior").font(.subheadline).foregroundStyle(.secondary)
                Spacer()
                if let selected = VehicleColorOption.all.first(where: { $0.id == selectedColorId }) {
                    Text(selected.name)
                        .font(.caption.weight(.semibold))
                        .foregroundStyle(.primary)
                } else {
                    Text("Cualquiera / Sin especificar")
                        .font(.caption)
                        .foregroundStyle(.tertiary)
                }
            }

            ScrollView(.horizontal, showsIndicators: false) {
                HStack(spacing: 12) {
                    ForEach(VehicleColorOption.all) { option in
                        let isSelected = selectedColorId == option.id
                        Button {
                            withAnimation(.spring(response: 0.3, dampingFraction: 0.7)) {
                                if selectedColorId == option.id {
                                    selectedColorId = ""
                                } else {
                                    selectedColorId = option.id
                                }
                            }
                        } label: {
                            ZStack {
                                Circle()
                                    .fill(option.color)
                                    .frame(width: 38, height: 38)
                                    .shadow(color: .black.opacity(0.12), radius: 3, y: 1)

                                if let border = option.borderColor {
                                    Circle()
                                        .strokeBorder(border, lineWidth: 1.5)
                                        .frame(width: 38, height: 38)
                                }

                                if isSelected {
                                    Circle()
                                        .strokeBorder(Color.blue, lineWidth: 3)
                                        .frame(width: 44, height: 44)

                                    Image(systemName: "checkmark")
                                        .font(.system(size: 13, weight: .bold))
                                        .foregroundStyle(option.id == "white" || option.id == "yellow" || option.id == "silver" ? .black : .white)
                                }
                            }
                            .frame(width: 46, height: 46)
                        }
                        .buttonStyle(.plain)
                        .accessibilityLabel("Color \(option.name)")
                    }
                }
                .padding(.horizontal, 2)
                .padding(.vertical, 4)
            }
        }
    }
}

struct VehicleDetailsFormView: View {
    @Binding var draft: VehicleDraft
    @State private var selectedItem: PhotosPickerItem?

    var body: some View {
        VStack(alignment: .leading, spacing: 24) {
            StepHeading(title: "Hagámoslo tuyo", subtitle: "Completa lo que sabes. Todos estos datos son opcionales.")
            HStack {
                Spacer()
                PhotosPicker(selection: $selectedItem, matching: .images) {
                    if let data = draft.photoData, let uiImage = UIImage(data: data) {
                        Image(uiImage: uiImage)
                            .resizable().scaledToFill()
                            .frame(width: 84, height: 84).clipShape(RoundedRectangle(cornerRadius: 18))
                            .overlay(alignment: .bottomTrailing) {
                                Image(systemName: "pencil.circle.fill").font(.title3).foregroundStyle(.white, .blue)
                            }
                    } else {
                        VStack(spacing: 6) {
                            VehicleCatalogImageView(
                                year: Int(draft.year),
                                make: draft.brand,
                                model: draft.model,
                                type: draft.type,
                                width: 96,
                                height: 84,
                                cornerRadius: 18
                            )
                            Text("Agregar foto").font(.caption).foregroundStyle(.blue)
                        }
                    }
                }
                Spacer()
            }
            .onChange(of: selectedItem) { _, item in
                Task {
                    guard let data = try? await item?.loadTransferable(type: Data.self) else { return }
                    draft.photoData = data
                    draft.photoName = "vehicle.jpg"
                    draft.photoContentType = "image/jpeg"
                }
            }
            VStack(spacing: 20) {
                field("Marca", placeholder: "Ej. Mazda", value: $draft.brand, id: "vehicleBrand")
                field("Modelo", placeholder: "Ej. CX-5", value: $draft.model, id: "vehicleModel")
                field("Año", placeholder: "Ej. 2022", value: $draft.year, id: "vehicleYear", numeric: true)

                VehicleColorPickerView(selectedColorId: $draft.color)

                field("Apodo", placeholder: "Ej. Mi Mazda", value: $draft.nickname, id: "vehicleNickname")
                Picker("Combustible", selection: $draft.fuelType) {
                    ForEach(FuelType.allCases) { Text($0.title).tag($0) }
                }.tint(.primary)
                DisclosureGroup("Más datos opcionales") {
                    VStack(spacing: 20) {
                        field("Motor", placeholder: "Ej. 2.5 L", value: $draft.engine, id: "vehicleEngine")
                        field("Placa", placeholder: "Ej. ABC-1234", value: $draft.plate, id: "vehiclePlate")
                        Toggle("Fecha de adquisición", isOn: Binding(get: { draft.acquiredOn != nil }, set: { draft.acquiredOn = $0 ? .now : nil }))
                        if draft.acquiredOn != nil {
                            DatePicker("Adquirido el", selection: Binding(get: { draft.acquiredOn ?? .now }, set: { draft.acquiredOn = $0 }), in: ...Date.now, displayedComponents: .date)
                        }
                    }.padding(.top, 16)
                }.font(.subheadline)
            }
            .padding(20).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
        }
    }

    private func field(_ label: String, placeholder: String, value: Binding<String>, id: String, numeric: Bool = false) -> some View {
        VStack(alignment: .leading, spacing: 8) {
            Text(label).font(.subheadline).foregroundStyle(.secondary)
            TextField(placeholder, text: value).keyboardType(numeric ? .numberPad : .default)
                .textInputAutocapitalization(.words).autocorrectionDisabled().accessibilityIdentifier(id)
            Divider()
        }
    }
}

#if DEBUG
#Preview("Datos del vehículo") {
    ScrollView { VehicleDetailsFormView(draft: .constant(PreviewData.draft)).padding(24) }.background(Color(.systemGroupedBackground))
}
#endif
