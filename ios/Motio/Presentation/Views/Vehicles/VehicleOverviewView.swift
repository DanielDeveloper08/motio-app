import PhotosUI
import SwiftUI

struct VehicleOverviewView: View {
    @Environment(\.dismiss) private var dismiss
    @State var model: VehicleDashboardViewModel
    @State private var selectedPhoto: PhotosPickerItem?
    let deleted: () -> Void

    var body: some View {
        ScrollView {
            StateContainer(isLoading: model.isLoading && model.dashboard == nil, error: model.dashboard == nil ? model.error : nil,
                           retry: { Task { await model.load() } }) {
                if let dashboard = model.dashboard { dashboardContent(dashboard) }
            }
        }
        .background(Color(.systemGroupedBackground))
        .navigationTitle("Salud del vehículo").navigationBarTitleDisplayMode(.inline)
        .toolbar {
            ToolbarItem(placement: .primaryAction) {
                Menu {
                    Button("Editar vehículo", systemImage: "pencil") { model.showEdit = true }
                    Button("Actualizar kilometraje", systemImage: "speedometer") { model.showMileage = true }
                    Button("Configurar plan", systemImage: "calendar.badge.clock") { model.showConfigureSchedule = true }
                    if model.dashboard?.vehicle.hasPhoto == true {
                        Button("Eliminar foto", systemImage: "photo.badge.minus", role: .destructive) {
                            Task { _ = await model.deletePhoto() }
                        }
                    }
                    Button("Eliminar vehículo", systemImage: "trash", role: .destructive) { Task { if await model.deleteVehicle() { deleted(); dismiss() } } }
                } label: { Image(systemName: "ellipsis.circle") }
            }
        }
        .sheet(isPresented: $model.showMileage) { MileageUpdateView(current: model.dashboard?.vehicle.mileage) { await model.addMileage($0) } }
        .sheet(isPresented: $model.showMaintenance) { MaintenanceFormView(types: model.maintenanceTypes, currentMileage: model.dashboard?.vehicle.mileage) { await model.addMaintenance($0) } }
        .sheet(isPresented: $model.showConfigureSchedule) {
            ConfigureScheduleView(types: model.maintenanceTypes, currentMileage: model.dashboard?.vehicle.mileage) { typeId, baseKm, baseDate, km, mo in
                await model.configureSchedule(typeID: typeId, baseMileage: baseKm, baseDate: baseDate, intervalMileage: km, intervalMonths: mo)
            }
        }
        .sheet(isPresented: $model.showHistory) { NavigationStack { MaintenanceHistoryView(records: model.history) } }
        .sheet(isPresented: $model.showEdit) {
            if let vehicle = model.dashboard?.vehicle { VehicleEditView(vehicle: vehicle) { await model.updateVehicle(vehicle, draft: $0) } }
        }
        .onChange(of: selectedPhoto) { _, item in
            Task {
                guard let data = try? await item?.loadTransferable(type: Data.self) else { return }
                _ = await model.uploadPhoto(data: data)
            }
        }
        .task { if model.dashboard == nil { await model.load() } }.refreshable { await model.load() }
        .alert("No se pudo completar", isPresented: Binding(get: { model.error != nil && model.dashboard != nil }, set: { if !$0 { model.error = nil } })) {
            Button("Aceptar") { model.error = nil }
        } message: { Text(model.error ?? "") }
    }

    @ViewBuilder private func dashboardContent(_ value: VehicleDashboard) -> some View {
        VStack(alignment: .leading, spacing: 26) {
            // 1. Hero del Vehículo: Identidad visual protagónica
            VStack(spacing: 8) {
                VStack(spacing: 3) {
                    Text(value.vehicle.title)
                        .font(.title2.weight(.bold))
                        .foregroundStyle(.primary)
                        .multilineTextAlignment(.center)
                    Text(value.vehicle.subtitle)
                        .font(.subheadline)
                        .foregroundStyle(.secondary)
                }
                .frame(maxWidth: .infinity)

                PhotosPicker(selection: $selectedPhoto, matching: .images) {
                    ZStack(alignment: .bottomTrailing) {
                        VehicleCatalogImageView(
                            year: value.vehicle.year,
                            make: value.vehicle.brand,
                            model: value.vehicle.model,
                            type: value.vehicle.type,
                            width: nil,
                            height: 160,
                            cornerRadius: 24
                        )
                        Image(systemName: value.vehicle.hasPhoto ? "checkmark.circle.fill" : "camera.fill")
                            .font(.caption2.bold())
                            .foregroundStyle(.white)
                            .padding(6)
                            .background(MotioTheme.electricGlowGradient, in: Circle())
                            .shadow(color: MotioTheme.electricBlue.opacity(0.35), radius: 6, y: 2)
                            .padding(8)
                    }
                }
                .buttonStyle(.plain)
                .accessibilityLabel("Foto del vehículo. Toca para cambiarla.")

                // Barra de Salud y Odómetro
                HStack(spacing: 12) {
                    HealthBadge(status: value.overallStatus)

                    Spacer()

                    Button {
                        model.showMileage = true
                    } label: {
                        HStack(spacing: 6) {
                            Image(systemName: "speedometer")
                                .font(.caption)
                                .foregroundStyle(.secondary)
                            Text(value.vehicle.mileageLabel)
                                .font(.subheadline.weight(.semibold))
                                .foregroundStyle(.primary)
                                .monospacedDigit()
                            Image(systemName: "pencil")
                                .font(.caption2)
                                .foregroundStyle(.tertiary)
                        }
                        .padding(.horizontal, 12)
                        .padding(.vertical, 6)
                        .background(Color(.secondarySystemGroupedBackground), in: Capsule())
                    }
                    .buttonStyle(.plain)
                    .accessibilityLabel("Kilometraje actual: \(value.vehicle.mileageLabel). Toca para actualizar.")
                }
                .padding(.top, 6)
            }
            .padding(18)
            .background(Color(.secondarySystemGroupedBackground).opacity(0.6), in: RoundedRectangle(cornerRadius: 26, style: .continuous))

            // 2. Módulo Principal: Próximo Mantenimiento Vital
            if let next = value.nextMaintenance {
                VStack(alignment: .leading, spacing: 14) {
                    HStack {
                        Label("PRÓXIMO SERVICIO", systemImage: "sparkles")
                            .font(.system(size: 11, weight: .bold, design: .rounded))
                            .foregroundStyle(.secondary)
                            .tracking(0.6)
                        Spacer()
                        MaintenanceBadge(status: next.status)
                    }

                    HStack(alignment: .top, spacing: 14) {
                        Image(systemName: next.type.symbol)
                            .font(.title3)
                            .foregroundStyle(next.status.color)
                            .frame(width: 48, height: 48)
                            .background(next.status.color.opacity(0.12), in: RoundedRectangle(cornerRadius: 14, style: .continuous))

                        VStack(alignment: .leading, spacing: 4) {
                            Text(next.type.name)
                                .font(.headline.weight(.bold))
                                .foregroundStyle(.primary)
                            Text(dueSummary(for: next))
                                .font(.subheadline)
                                .foregroundStyle(.secondary)
                                .monospacedDigit()
                        }
                        .frame(maxWidth: .infinity, alignment: .leading)
                    }

                    Button {
                        model.showMaintenance = true
                    } label: {
                        HStack {
                            Text("Registrar este mantenimiento")
                                .font(.subheadline.weight(.semibold))
                            Spacer()
                            Image(systemName: "arrow.right")
                                .font(.caption.weight(.bold))
                        }
                        .padding(.horizontal, 18)
                        .padding(.vertical, 14)
                        .background(MotioTheme.brandGradient, in: RoundedRectangle(cornerRadius: 16, style: .continuous))
                        .foregroundStyle(.white)
                        .shadow(color: MotioTheme.electricBlue.opacity(0.30), radius: 10, y: 4)
                    }
                    .buttonStyle(.plain)
                    .padding(.top, 2)
                }
                .padding(20)
                .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24, style: .continuous))
                .overlay(
                    RoundedRectangle(cornerRadius: 24, style: .continuous)
                        .stroke(Color.primary.opacity(0.04), lineWidth: 1)
                )
                .shadow(color: Color.black.opacity(0.03), radius: 8, x: 0, y: 3)
            } else {
                VStack(alignment: .leading, spacing: 12) {
                    Label("PLAN DE SALUD", systemImage: "calendar.badge.clock")
                        .font(.system(size: 11, weight: .bold, design: .rounded))
                        .foregroundStyle(.secondary)
                        .tracking(0.6)
                    Text("Configura un plan para predecir cuándo tu vehículo necesita atención.")
                        .font(.subheadline)
                        .foregroundStyle(.secondary)
                    Button("Configurar plan de mantenimiento") {
                        model.showConfigureSchedule = true
                    }
                    .buttonStyle(.borderedProminent)
                    .controlSize(.regular)
                }
                .padding(20)
                .frame(maxWidth: .infinity, alignment: .leading)
                .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 24, style: .continuous))
            }

            // 3. Acciones de Gestión
            HStack(spacing: 12) {
                Button {
                    model.showMaintenance = true
                } label: {
                    Label("Mantenimiento", systemImage: "wrench.and.screwdriver.fill")
                        .font(.subheadline.weight(.semibold))
                        .frame(maxWidth: .infinity)
                        .padding(.vertical, 14)
                        .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 16, style: .continuous))
                }
                .buttonStyle(.plain)

                Button {
                    model.showConfigureSchedule = true
                } label: {
                    Label("Plan de alertas", systemImage: "calendar")
                        .font(.subheadline.weight(.semibold))
                        .frame(maxWidth: .infinity)
                        .padding(.vertical, 14)
                        .background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 16, style: .continuous))
                }
                .buttonStyle(.plain)
            }

            // 4. Mantenimientos Adicionales
            let others = (value.overdueMaintenance + value.upcomingMaintenance).filter { $0.id != value.nextMaintenance?.id }
            if !others.isEmpty {
                VStack(alignment: .leading, spacing: 14) {
                    Text("Otros servicios programados")
                        .font(.headline)
                    ForEach(others) { ScheduleRow(schedule: $0) }
                }
            }

            // 5. Historial Reciente
            VStack(alignment: .leading, spacing: 14) {
                HStack {
                    Text("Historial reciente").font(.headline)
                    Spacer()
                    if !model.history.isEmpty {
                        Button("Ver todo (\(model.history.count))") { model.showHistory = true }
                            .font(.subheadline.weight(.medium))
                            .foregroundStyle(MotioTheme.electricBlue)
                    }
                }
                if model.history.isEmpty {
                    Text("Aún no hay mantenimientos registrados.")
                        .font(.subheadline)
                        .foregroundStyle(.secondary)
                } else {
                    VStack(spacing: 8) {
                        ForEach(model.history.prefix(3)) { HistoryRow(record: $0) }
                    }
                }
            }
        }
        .padding(20)
    }

    private func dueSummary(for schedule: MaintenanceSchedule) -> String {
        let mileage = schedule.remainingMileage.map { $0 <= 0 ? "Vencido por kilometraje" : "Faltan \($0.formatted()) km" }
        let days = schedule.remainingDays.map { $0 <= 0 ? "Vencido por fecha" : "\($0) días restantes" }
        return [mileage, days].compactMap { $0 }.joined(separator: " · ")
    }
}

struct ScheduleRow: View {
    let schedule: MaintenanceSchedule
    var prominent = false
    var body: some View {
        HStack(spacing: 14) {
            Image(systemName: schedule.type.symbol).font(.title3).foregroundStyle(schedule.status.color)
                .frame(width: 46, height: 46).background(schedule.status.color.opacity(0.12), in: RoundedRectangle(cornerRadius: 14))
            VStack(alignment: .leading, spacing: 4) {
                Text(schedule.type.name).font(prominent ? .headline : .subheadline.weight(.semibold))
                Text(dueText).font(.subheadline).foregroundStyle(.secondary).monospacedDigit()
            }.frame(maxWidth: .infinity, alignment: .leading)
            MaintenanceBadge(status: schedule.status)
        }
        .padding(prominent ? 18 : 14).background(Color(.secondarySystemGroupedBackground), in: RoundedRectangle(cornerRadius: 20))
        .accessibilityElement(children: .combine)
    }
    private var dueText: String {
        let mileage = schedule.remainingMileage.map { $0 <= 0 ? "Vencido por kilometraje" : "Faltan \($0.formatted()) km" }
        let days = schedule.remainingDays.map { $0 <= 0 ? "Vencido por fecha" : "\($0) días restantes" }
        return [mileage, days].compactMap { $0 }.joined(separator: " · ")
    }
}

struct HistoryRow: View {
    let record: MaintenanceRecord
    var body: some View {
        NavigationLink { MaintenanceDetailView(record: record) } label: {
            HStack(spacing: 14) {
                Image(systemName: record.type.symbol).foregroundStyle(.blue).frame(width: 40, height: 40).background(.blue.opacity(0.1), in: Circle())
                VStack(alignment: .leading, spacing: 3) {
                    Text(record.type.name).font(.headline)
                    Text([record.performedOn, record.mileage.map { "\($0.formatted()) km" }].compactMap { $0 }.joined(separator: " · ")).font(.caption).foregroundStyle(.secondary)
                }
                Spacer(); if let cost = record.cost { Text("\(cost.currency) \(cost.amount)").font(.subheadline.weight(.medium)) }
            }.padding(.vertical, 6)
        }.buttonStyle(.plain)
    }
}

struct MaintenanceHistoryView: View {
    let records: [MaintenanceRecord]
    var body: some View {
        Group {
            if records.isEmpty { ContentUnavailableView("Sin historial", systemImage: "clock.arrow.circlepath", description: Text("Los mantenimientos realizados aparecerán aquí.")) }
            else { List(records) { HistoryRow(record: $0) } }
        }.navigationTitle("Historial")
    }
}

struct MaintenanceDetailView: View {
    let record: MaintenanceRecord
    var body: some View {
        List {
            Section { LabeledContent("Fecha", value: record.performedOn); if let value = record.mileage { LabeledContent("Kilometraje", value: "\(value.formatted()) km") }; if let cost = record.cost { LabeledContent("Costo", value: "\(cost.currency) \(cost.amount)") }; if let value = record.workshop { LabeledContent("Taller", value: value) } }
            if record.oilType != nil || record.oilBrand != nil { Section("Aceite") { if let value = record.oilType { LabeledContent("Tipo", value: value) }; if let value = record.oilBrand { LabeledContent("Marca", value: value) } } }
            if let notes = record.notes { Section("Notas") { Text(notes) } }
            if !record.documents.isEmpty { Section("Comprobantes") { ForEach(record.documents) { Label($0.fileName, systemImage: "doc.fill") } } }
        }.navigationTitle(record.type.name).navigationBarTitleDisplayMode(.inline)
    }
}

private struct MileageUpdateView: View {
    @Environment(\.dismiss) private var dismiss
    let current: Int?; let save: (String) async -> Bool
    @State private var mileage = ""; @State private var busy = false
    var body: some View {
        NavigationStack {
            Form { Section("Kilometraje actual") { TextField("Ej. 42350", text: $mileage).keyboardType(.numberPad); if let current { Text("Último registro: \(current.formatted()) km").font(.caption).foregroundStyle(.secondary) } } }
                .navigationTitle("Actualizar kilometraje")
                .toolbar { ToolbarItem(placement: .cancellationAction) { Button("Cancelar") { dismiss() } }; ToolbarItem(placement: .confirmationAction) { Button("Guardar") { Task { busy = true; if await save(mileage) { dismiss() }; busy = false } }.disabled(mileage.isEmpty || busy) } }
        }
    }
}

private struct MaintenanceFormView: View {
    @Environment(\.dismiss) private var dismiss
    let types: [MaintenanceType]; let currentMileage: Int?; let save: (MaintenanceDraft) async -> Bool
    @State private var draft = MaintenanceDraft(); @State private var photo: PhotosPickerItem?; @State private var busy = false
    var body: some View {
        NavigationStack {
            Form {
                Section("Mantenimiento") {
                    Picker("Tipo", selection: $draft.type) { Text("Selecciona").tag(MaintenanceType?.none); ForEach(types) { Label($0.name, systemImage: $0.symbol).tag(Optional($0)) } }
                    DatePicker("Fecha", selection: $draft.performedOn, in: ...Date.now, displayedComponents: .date)
                    TextField("Kilometraje", text: $draft.mileage).keyboardType(.numberPad)
                }
                if draft.type?.supportsOilDetails == true { Section("Aceite") { TextField("Tipo (ej. 5W-30)", text: $draft.oilType); TextField("Marca", text: $draft.oilBrand) } }
                Section("Detalles opcionales") { TextField("Costo", text: $draft.cost).keyboardType(.decimalPad); TextField("Taller", text: $draft.workshop); TextField("Notas", text: $draft.notes, axis: .vertical).lineLimit(3...6) }
                Section("Próximo mantenimiento") { TextField("Intervalo en kilómetros", text: $draft.intervalMileage).keyboardType(.numberPad); TextField("Intervalo en meses", text: $draft.intervalMonths).keyboardType(.numberPad); Text("Si configuras ambos, se considerará el que ocurra primero.").font(.caption).foregroundStyle(.secondary) }
                Section("Comprobante") { PhotosPicker(selection: $photo, matching: .images) { Label(draft.attachmentName ?? "Agregar foto", systemImage: "photo.badge.plus") } }
            }
            .navigationTitle("Registrar mantenimiento").navigationBarTitleDisplayMode(.inline)
            .toolbar { ToolbarItem(placement: .cancellationAction) { Button("Cancelar") { dismiss() } }; ToolbarItem(placement: .confirmationAction) { Button("Guardar") { Task { busy = true; if await save(draft) { dismiss() }; busy = false } }.disabled(draft.type == nil || busy) } }
            .task { if let currentMileage, draft.mileage.isEmpty { draft.mileage = String(currentMileage) } }
            .onChange(of: photo) { _, item in Task { guard let data = try? await item?.loadTransferable(type: Data.self) else { return }; draft.attachmentData = data; draft.attachmentName = "comprobante.jpg"; draft.attachmentType = "image/jpeg" } }
        }
    }
}

private struct VehicleEditView: View {
    @Environment(\.dismiss) private var dismiss
    let vehicle: Vehicle; let save: (VehicleDraft) async -> Bool
    @State private var draft: VehicleDraft; @State private var busy = false
    init(vehicle: Vehicle, save: @escaping (VehicleDraft) async -> Bool) {
        self.vehicle = vehicle; self.save = save
        var value = VehicleDraft(); value.type = vehicle.type; value.brand = vehicle.brand ?? ""; value.model = vehicle.model ?? ""; value.year = vehicle.year.map(String.init) ?? ""; value.engine = vehicle.engine ?? ""; value.plate = vehicle.plate ?? ""; value.nickname = vehicle.nickname ?? ""; value.fuelType = vehicle.fuelType; value.acquiredOn = vehicle.acquiredOn.flatMap(DateOnlyFormat.date)
        _draft = State(initialValue: value)
    }
    var body: some View {
        NavigationStack {
            Form { Section("Vehículo") { Picker("Tipo", selection: $draft.type) { ForEach(VehicleType.allCases) { Text($0.title).tag($0) } }; TextField("Marca", text: $draft.brand); TextField("Modelo", text: $draft.model); TextField("Año", text: $draft.year).keyboardType(.numberPad); TextField("Motor", text: $draft.engine); TextField("Apodo", text: $draft.nickname); TextField("Placa", text: $draft.plate); Picker("Combustible", selection: $draft.fuelType) { ForEach(FuelType.allCases) { Text($0.title).tag($0) } } } }
                .navigationTitle("Editar vehículo")
                .toolbar { ToolbarItem(placement: .cancellationAction) { Button("Cancelar") { dismiss() } }; ToolbarItem(placement: .confirmationAction) { Button("Guardar") { Task { busy = true; if await save(draft) { dismiss() }; busy = false } }.disabled(busy) } }
        }
    }
}

private struct ConfigureScheduleView: View {
    @Environment(\.dismiss) private var dismiss
    let types: [MaintenanceType]
    let currentMileage: Int?
    let save: (UUID, String?, Date?, String?, String?) async -> Bool

    @State private var selectedType: MaintenanceType?
    @State private var baseDate: Date = .now
    @State private var baseMileage: String = ""
    @State private var intervalMileage: String = ""
    @State private var intervalMonths: String = ""
    @State private var busy = false

    var body: some View {
        NavigationStack {
            Form {
                Section("Servicio a programar") {
                    Picker("Tipo", selection: $selectedType) {
                        Text("Selecciona").tag(MaintenanceType?.none)
                        ForEach(types) { Label($0.name, systemImage: $0.symbol).tag(Optional($0)) }
                    }
                }
                Section("Punto de partida") {
                    DatePicker("Fecha base", selection: $baseDate, displayedComponents: .date)
                    TextField("Kilometraje base (ej. 40000)", text: $baseMileage)
                        .keyboardType(.numberPad)
                    if let current = currentMileage, baseMileage.isEmpty {
                        Button("Usar kilometraje actual (\(current.formatted()) km)") {
                            baseMileage = String(current)
                        }
                        .font(.caption)
                    }
                }
                Section("Intervalo del próximo mantenimiento") {
                    TextField("Cada cuántos kilómetros (ej. 5000)", text: $intervalMileage)
                        .keyboardType(.numberPad)
                    TextField("Cada cuántos meses (ej. 6)", text: $intervalMonths)
                        .keyboardType(.numberPad)
                    Text("Configura al menos un intervalo. Si configuras ambos, vencerá el primero que se cumpla.")
                        .font(.caption).foregroundStyle(.secondary)
                }
            }
            .navigationTitle("Configurar plan").navigationBarTitleDisplayMode(.inline)
            .toolbar {
                ToolbarItem(placement: .cancellationAction) { Button("Cancelar") { dismiss() } }
                ToolbarItem(placement: .confirmationAction) {
                    Button("Guardar") {
                        guard let type = selectedType else { return }
                        Task {
                            busy = true
                            if await save(type.id, baseMileage.isEmpty ? nil : baseMileage, baseDate,
                                          intervalMileage.isEmpty ? nil : intervalMileage,
                                          intervalMonths.isEmpty ? nil : intervalMonths) {
                                dismiss()
                            }
                            busy = false
                        }
                    }
                    .disabled(selectedType == nil || (intervalMileage.isEmpty && intervalMonths.isEmpty) || busy)
                }
            }
            .task {
                if let current = currentMileage, baseMileage.isEmpty {
                    baseMileage = String(current)
                }
            }
        }
    }
}

#if DEBUG
#Preview("Salud") { NavigationStack { VehicleOverviewView(model: VehicleDashboardViewModel(vehicleID: PreviewData.vehicle.id, useCases: PreviewData.container().vehicles, notifications: PreviewData.container().notifications), deleted: {}) } }
#Preview("Historial") { NavigationStack { MaintenanceHistoryView(records: PreviewData.history) } }
#Preview("Detalle mantenimiento") { NavigationStack { MaintenanceDetailView(record: PreviewData.history[0]) } }
#endif
