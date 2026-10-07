import Foundation

protocol AuthRepository: Sendable {
    func restore() async throws -> Account?
    func register(email: String, password: String) async throws -> Account
    func login(email: String, password: String) async throws -> Account
    func logout() async throws
    func clearSession() async throws
}

protocol VehicleRepository: Sendable {
    func list() async throws -> [Vehicle]
    func create(_ draft: VehicleDraft) async throws -> Vehicle
    func update(_ vehicle: Vehicle, draft: VehicleDraft) async throws -> Vehicle
    func delete(id: UUID) async throws
    func dashboard(id: UUID) async throws -> VehicleDashboard
    func mileage(id: UUID) async throws -> [MileageReading]
    func addMileage(id: UUID, mileage: Int) async throws -> MileageReading
    func maintenance(id: UUID) async throws -> [MaintenanceRecord]
    func maintenance(id: UUID, recordID: UUID) async throws -> MaintenanceRecord
    func addMaintenance(id: UUID, draft: MaintenanceDraft) async throws -> MaintenanceRecord
    func maintenanceTypes() async throws -> [MaintenanceType]
    func schedules(vehicleID: UUID?) async throws -> [MaintenanceSchedule]
    func expenses(from: String, to: String) async throws -> [ExpenseItem]
    func expenseSummary(from: String, to: String) async throws -> ExpenseSummary
    func uploadDocument(vehicleID: UUID, maintenanceID: UUID, data: Data, name: String, contentType: String) async throws -> MaintenanceDocument
    func configureSchedule(vehicleID: UUID, typeID: UUID, baseMileage: Int?, baseDate: String?, intervalMileage: Int?, intervalMonths: Int?) async throws -> MaintenanceSchedule
    func uploadVehiclePhoto(vehicleID: UUID, data: Data, name: String, contentType: String) async throws -> Vehicle
    func deleteVehiclePhoto(vehicleID: UUID) async throws -> Vehicle
}

protocol VehicleCatalogRepository: Sendable {
    func fetchImage(year: Int, make: String, model: String, trim: String?) async throws -> VehicleCatalogImageDTO
}

@MainActor protocol VehicleDraftStorage {
    func load(for userID: UUID) -> VehicleDraft?
    func save(_ draft: VehicleDraft, for userID: UUID)
    func clear(for userID: UUID)
}
