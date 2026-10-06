import Foundation

struct VehicleUseCases: Sendable {
    let repository: any VehicleRepository

    func validateDetails(_ draft: VehicleDraft, now: Date = .now) throws {
        if !draft.year.isEmpty {
            guard let year = Int(draft.year), (1886...(Calendar(identifier: .gregorian).component(.year, from: now) + 1)).contains(year)
            else { throw AppError.validation("Ingresa un año válido o deja el campo vacío.") }
        }
        for (value, limit, label) in [(draft.brand, 80, "marca"), (draft.model, 100, "modelo"),
                                      (draft.engine, 80, "motor"), (draft.plate, 20, "placa"), (draft.nickname, 80, "apodo")] {
            if value.count > limit { throw AppError.validation("El campo \(label) admite hasta \(limit) caracteres.") }
        }
    }

    func create(_ draft: VehicleDraft) async throws -> Vehicle {
        try validateDetails(draft)
        if !draft.mileage.isEmpty {
            guard let mileage = Int(draft.mileage), (0...10_000_000).contains(mileage)
            else { throw AppError.validation("Ingresa un kilometraje válido, sin puntos ni comas, o déjalo vacío.") }
        }
        var vehicle = try await repository.create(draft)
        if let photo = draft.photoData {
            let name = draft.photoName ?? "photo.jpg"
            let type = draft.photoContentType ?? "image/jpeg"
            if let updated = try? await repository.uploadVehiclePhoto(vehicleID: vehicle.id, data: photo, name: name, contentType: type) {
                vehicle = updated
            }
        }
        if let typeId = draft.lastMaintenanceTypeId {
            var maintDraft = MaintenanceDraft()
            maintDraft.type = MaintenanceType(id: typeId, code: "maintenance", name: "Mantenimiento", symbol: "wrench.and.screwdriver.fill")
            maintDraft.performedOn = draft.lastMaintenanceDate
            maintDraft.mileage = draft.lastMaintenanceMileage.isEmpty ? draft.mileage : draft.lastMaintenanceMileage
            maintDraft.intervalMileage = draft.nextIntervalMileage
            maintDraft.intervalMonths = draft.nextIntervalMonths
            _ = try? await addMaintenance(vehicleID: vehicle.id, draft: maintDraft)
        }
        return vehicle
    }

    func addMileage(vehicleID: UUID, value: String) async throws -> MileageReading {
        guard let mileage = Int(value), (0...10_000_000).contains(mileage) else { throw AppError.validation("Ingresa un kilometraje válido, sin puntos ni comas.") }
        return try await repository.addMileage(id: vehicleID, mileage: mileage)
    }

    func addMaintenance(vehicleID: UUID, draft: MaintenanceDraft) async throws -> MaintenanceRecord {
        if !draft.mileage.isEmpty, Int(draft.mileage) == nil { throw AppError.validation("Ingresa el kilometraje sin puntos ni comas.") }
        if !draft.cost.isEmpty, Decimal(string: draft.cost.replacingOccurrences(of: ",", with: ".")) == nil { throw AppError.validation("Ingresa un costo válido.") }
        if draft.intervalMileage.isEmpty && draft.intervalMonths.isEmpty { return try await repository.addMaintenance(id: vehicleID, draft: draft) }
        if !draft.intervalMileage.isEmpty && Int(draft.intervalMileage) == nil { throw AppError.validation("Ingresa un intervalo de kilómetros válido.") }
        if !draft.intervalMonths.isEmpty && Int(draft.intervalMonths) == nil { throw AppError.validation("Ingresa un intervalo de meses válido.") }
        if !draft.intervalMileage.isEmpty && draft.mileage.isEmpty { throw AppError.validation("Agrega el kilometraje realizado para configurar el próximo por distancia.") }
        return try await repository.addMaintenance(id: vehicleID, draft: draft)
    }

    func configureSchedule(vehicleID: UUID, typeID: UUID, baseMileage: String?, baseDate: Date?, intervalMileage: String?, intervalMonths: String?) async throws -> MaintenanceSchedule {
        let km = intervalMileage.flatMap { $0.trimmingCharacters(in: .whitespaces).isEmpty ? nil : Int($0) }
        let mo = intervalMonths.flatMap { $0.trimmingCharacters(in: .whitespaces).isEmpty ? nil : Int($0) }
        let baseKm = baseMileage.flatMap { $0.trimmingCharacters(in: .whitespaces).isEmpty ? nil : Int($0) }
        guard km != nil || mo != nil else { throw AppError.validation("Configura al menos un intervalo por kilómetros o meses.") }
        if km != nil && baseKm == nil { throw AppError.validation("El intervalo por kilometraje requiere el kilometraje base.") }
        let dateStr = baseDate.map(DateOnlyFormat.string)
        return try await repository.configureSchedule(vehicleID: vehicleID, typeID: typeID, baseMileage: baseKm, baseDate: dateStr, intervalMileage: km, intervalMonths: mo)
    }

    func uploadVehiclePhoto(vehicleID: UUID, data: Data, name: String, contentType: String) async throws -> Vehicle {
        try await repository.uploadVehiclePhoto(vehicleID: vehicleID, data: data, name: name, contentType: contentType)
    }

    func deleteVehiclePhoto(vehicleID: UUID) async throws -> Vehicle {
        try await repository.deleteVehiclePhoto(vehicleID: vehicleID)
    }
}
