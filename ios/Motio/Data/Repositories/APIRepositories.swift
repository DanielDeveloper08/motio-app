import Foundation

struct APIAuthRepository: AuthRepository {
    let client: APIClient
    func restore() async throws -> Account? { try await client.restoredAccount() }
    func register(email: String, password: String) async throws -> Account {
        try await client.authenticate(path: "auth/register", credentials: CredentialsDTO(email: email, password: password))
    }
    func login(email: String, password: String) async throws -> Account {
        try await client.authenticate(path: "auth/login", credentials: CredentialsDTO(email: email, password: password))
    }
    func logout() async throws { try await client.logout() }
    func clearSession() async throws { try await client.clearSession() }
}

struct APIVehicleRepository: VehicleRepository {
    let client: APIClient
    func list() async throws -> [Vehicle] {
        let result: [VehicleDTO] = try await client.request("vehicles")
        return result.map(\.domain)
    }
    func create(_ draft: VehicleDraft) async throws -> Vehicle {
        let result: VehicleDTO = try await client.request("vehicles", method: "POST", body: APIJSON.encoder().encode(CreateVehicleDTO(draft)))
        return result.domain
    }
    func update(_ vehicle: Vehicle, draft: VehicleDraft) async throws -> Vehicle {
        let result: VehicleDTO = try await client.request("vehicles/\(vehicle.id)", method: "PUT", body: APIJSON.encoder().encode(UpdateVehicleDTO(draft)))
        return result.domain
    }
    func delete(id: UUID) async throws { _ = try await client.requestData("vehicles/\(id)", method: "DELETE") }
    func dashboard(id: UUID) async throws -> VehicleDashboard {
        let result: VehicleDashboardDTO = try await client.request("vehicles/\(id)/dashboard")
        return result.domain
    }
    func mileage(id: UUID) async throws -> [MileageReading] { try await client.request("vehicles/\(id)/mileage") }
    func addMileage(id: UUID, mileage: Int) async throws -> MileageReading {
        try await client.request("vehicles/\(id)/mileage", method: "POST", body: APIJSON.encoder().encode(AddMileageDTO(mileage: mileage)))
    }
    func maintenance(id: UUID) async throws -> [MaintenanceRecord] { try await client.request("vehicles/\(id)/maintenance") }
    func maintenance(id: UUID, recordID: UUID) async throws -> MaintenanceRecord { try await client.request("vehicles/\(id)/maintenance/\(recordID)") }
    func addMaintenance(id: UUID, draft: MaintenanceDraft) async throws -> MaintenanceRecord {
        try await client.request("vehicles/\(id)/maintenance", method: "POST", body: APIJSON.encoder().encode(try CreateMaintenanceDTO(draft)))
    }
    func maintenanceTypes() async throws -> [MaintenanceType] { try await client.request("maintenance-types") }
    func schedules(vehicleID: UUID?) async throws -> [MaintenanceSchedule] {
        try await client.request(vehicleID.map { "vehicles/\($0)/schedule" } ?? "schedule")
    }
    func expenses(from: String, to: String) async throws -> [ExpenseItem] { try await client.request("expenses?from=\(from)&to=\(to)") }
    func expenseSummary(from: String, to: String) async throws -> ExpenseSummary { try await client.request("expenses/summary?from=\(from)&to=\(to)") }
    func uploadDocument(vehicleID: UUID, maintenanceID: UUID, data: Data, name: String, contentType: String) async throws -> MaintenanceDocument {
        try await client.upload("vehicles/\(vehicleID)/maintenance/\(maintenanceID)/documents", data: data, fileName: name, contentType: contentType)
    }
    func configureSchedule(vehicleID: UUID, typeID: UUID, baseMileage: Int?, baseDate: String?, intervalMileage: Int?, intervalMonths: Int?) async throws -> MaintenanceSchedule {
        let dto = ConfigureScheduleDTO(baseMileage: baseMileage, baseDate: baseDate, intervalMileage: intervalMileage, intervalMonths: intervalMonths)
        return try await client.request("vehicles/\(vehicleID)/schedule/\(typeID)", method: "PUT", body: APIJSON.encoder().encode(dto))
    }
    func uploadVehiclePhoto(vehicleID: UUID, data: Data, name: String, contentType: String) async throws -> Vehicle {
        let dto: VehicleDTO = try await client.upload("vehicles/\(vehicleID)/photo", data: data, fileName: name, contentType: contentType)
        return dto.domain
    }
    func deleteVehiclePhoto(vehicleID: UUID) async throws -> Vehicle {
        let dto: VehicleDTO = try await client.request("vehicles/\(vehicleID)/photo", method: "DELETE")
        return dto.domain
    }
}

struct APIVehicleCatalogRepository: VehicleCatalogRepository {
    let client: APIClient

    func fetchImage(year: Int, make: String, model: String, trim: String?) async throws -> VehicleCatalogImageDTO {
        var queryItems = [
            "year=\(year)",
            "make=\(make.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? make)",
            "model=\(model.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? model)"
        ]
        if let trim, !trim.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty {
            queryItems.append("trim=\(trim.addingPercentEncoding(withAllowedCharacters: .urlQueryAllowed) ?? trim)")
        }
        let path = "catalog/vehicles/image?\(queryItems.joined(separator: "&"))"
        return try await client.request(path)
    }
}
