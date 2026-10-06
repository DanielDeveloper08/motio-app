import SwiftUI

struct VehicleFormView: View {
    @Environment(\.dismiss) private var dismiss
    @State var model: VehicleFormViewModel
    let saved: (Vehicle) -> Void
    let expired: () -> Void

    var body: some View {
        NavigationStack {
            VStack(spacing: 0) {
                ScrollView {
                    VStack(spacing: 24) {
                        HStack(spacing: 6) {
                            ForEach(VehicleFormViewModel.Step.allCases, id: \.rawValue) { step in
                                Capsule().fill(step.rawValue <= model.step.rawValue ? Color.blue : Color.secondary.opacity(0.15)).frame(height: 4)
                            }
                        }.accessibilityLabel("Paso \(model.step.rawValue + 1) de \(VehicleFormViewModel.Step.allCases.count)")
                        switch model.step {
                        case .type: VehicleTypeView(selection: $model.draft.type)
                        case .details: VehicleDetailsFormView(draft: $model.draft)
                        case .mileage: InitialMileageView(mileage: $model.draft.mileage)
                        case .lastMaintenance: LastMaintenanceStepView(draft: $model.draft, types: model.maintenanceTypes)
                        case .reminders: ReminderSetupView(enabled: $model.draft.remindersEnabled)
                        }
                        if let error = model.error { InlineMessage(message: error) }
                    }.padding(24)
                }
                .scrollDismissesKeyboard(.interactively)
                PrimaryButton(title: model.step == .reminders ? "Guardar vehículo" : "Siguiente", isLoading: model.isSaving) {
                    if model.step == .reminders {
                        Task { if let vehicle = await model.save() { saved(vehicle); dismiss() } }
                    } else { model.next() }
                }
                .accessibilityIdentifier("vehicleContinue").padding(24)
            }
            .background(Color(.systemGroupedBackground))
            .navigationTitle("Agregar vehículo").navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .cancellationAction) {
                    if model.step != .type {
                        Button("Atrás", systemImage: "chevron.left") { model.back() }.disabled(model.isSaving)
                    } else { Button("Cerrar", systemImage: "xmark") { dismiss() }.accessibilityIdentifier("vehicleFormClose") }
                }
            }
            .onChange(of: model.sessionExpired) { _, value in if value { dismiss(); expired() } }
        }
        .interactiveDismissDisabled(model.isSaving)
    }
}

private struct LastMaintenanceStepView: View {
    @Binding var draft: VehicleDraft
    let types: [MaintenanceType]
    var body: some View {
        VStack(alignment: .leading, spacing: 24) {
            StepHeading(title: "Último mantenimiento", subtitle: "Opcional. Si lo recuerdas, configuraremos el plan de tu vehículo desde el primer día.")
            VStack(spacing: 18) {
                Picker("Servicio", selection: $draft.lastMaintenanceTypeId) {
                    Text("Ninguno por ahora").tag(UUID?.none)
                    ForEach(types) { Label($0.name, systemImage: $0.symbol).tag(Optional($0.id)) }
                }.tint(.primary)

                if draft.lastMaintenanceTypeId != nil {
                    DatePicker("Fecha realizada", selection: $draft.lastMaintenanceDate, in: ...Date.now, displayedComponents: .date)
                    VStack(alignment: .leading, spacing: 6) {
                        Text("Kilometraje al realizarlo").font(.subheadline).foregroundStyle(.secondary)
                        TextField("Ej. \(draft.mileage.isEmpty ? "40000" : draft.mileage)", text: $draft.lastMaintenanceMileage)
                            .keyboardType(.numberPad)
                        Divider()
                    }
                    VStack(alignment: .leading, spacing: 6) {
                        Text("Próximo cada (kilómetros)").font(.subheadline).foregroundStyle(.secondary)
                        TextField("Ej. 5000", text: $draft.nextIntervalMileage)
                            .keyboardType(.numberPad)
                        Divider()
                    }
                    VStack(alignment: .leading, spacing: 6) {
                        Text("Próximo cada (meses)").font(.subheadline).foregroundStyle(.secondary)
                        TextField("Ej. 6", text: $draft.nextIntervalMonths)
                            .keyboardType(.numberPad)
                        Divider()
                    }
                }
            }
            .padding(20).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24))
        }
    }
}

private struct ReminderSetupView: View {
    @Binding var enabled: Bool
    var body: some View {
        VStack(alignment: .leading, spacing: 28) {
            StepHeading(title: "Configura tus recordatorios", subtitle: "Motio te avisará cuando un mantenimiento esté próximo o vencido. Puedes cambiarlo después.")
            Image(systemName: "bell.badge.fill").font(.system(size: 58)).foregroundStyle(.blue.gradient)
                .frame(maxWidth: .infinity).padding(.vertical, 24)
            Toggle(isOn: $enabled) {
                VStack(alignment: .leading, spacing: 4) {
                    Text("Permitir recordatorios").font(.headline)
                    Text("Recibe alertas según fecha y kilometraje.").font(.subheadline).foregroundStyle(.secondary)
                }
            }.padding(18).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 20))
        }
    }
}

#if DEBUG
#Preview("Alta de vehículo") { VehicleFormView(model: PreviewData.form(), saved: { _ in }, expired: {}) }
#endif
