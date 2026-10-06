import PhotosUI
import SwiftUI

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
                            VehicleGlyph(type: draft.type)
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
