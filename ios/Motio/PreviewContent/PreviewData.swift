#if DEBUG
import SwiftUI

@MainActor enum PreviewData {
    static let account = Account(id: UUID(), email: "conductor@motio.app", timeZone: "America/Guayaquil", currency: "USD")
    static let vehicle = Vehicle(id: UUID(), type: .car, brand: "Mazda", model: "CX-5", year: 2022,
        engine: "2.5 L", plate: "ABC-1234", nickname: nil, fuelType: .gasoline, acquiredOn: nil,
        mileage: 42350, mileageRecordedAt: .now, status: .dueSoon)
    static var draft: VehicleDraft {
        var draft = VehicleDraft(); draft.brand = "Mazda"; draft.model = "CX-5"; draft.year = "2022"; draft.mileage = "42350"
        return draft
    }
    static let types = [MaintenanceType(id: UUID(), code: "oil-change", name: "Cambio de aceite", symbol: "oilcan.fill", supportsOilDetails: true), MaintenanceType(id: UUID(), code: "brakes", name: "Frenos", symbol: "brakesignal", supportsOilDetails: false)]
    static var schedules: [MaintenanceSchedule] {
        [MaintenanceSchedule(id: UUID(), vehicleId: vehicle.id, vehicleName: vehicle.title, type: types[0], status: .dueSoon,
            dueMileage: 45000, dueDate: "2027-04-04", remainingMileage: 2650, remainingDays: 181, urgency: 0.7, intervalMileage: 5000, intervalMonths: 6)]
    }
    static let summary = ExpenseSummary(from: "2026-01-01", to: "2026-10-05", totals: ["USD": 58], byCategory: ["Cambio de aceite": 58])
    static var dashboard: VehicleDashboard { VehicleDashboard(vehicle: vehicle, overallStatus: .dueSoon, evaluationCoverage: "dateAndMileage", nextMaintenance: schedules.first, upcomingMaintenance: schedules, overdueMaintenance: [], expenseSummary: summary, evaluatedAt: .now) }
    static var history: [MaintenanceRecord] { [MaintenanceRecord(id: UUID(), type: types[0], performedOn: "2026-10-04", mileage: 42350, cost: Money(amount: 58, currency: "USD"), workshop: "Taller XYZ", notes: nil, oilType: "5W-30", oilBrand: "Mobil 1", documents: [], createdAt: .now)] }
    static var expenses: [ExpenseItem] { [ExpenseItem(id: UUID(), vehicleId: vehicle.id, vehicleName: vehicle.title, maintenanceName: types[0].name, performedOn: "2026-10-04", amount: 58, currency: "USD")] }
    static func container() -> AppContainer {
        AppContainer(
            auth: AuthUseCases(repository: PreviewAuthRepository()),
            vehicles: VehicleUseCases(repository: PreviewVehicleRepository()),
            catalog: GetVehicleCatalogImageUseCase(repository: PreviewCatalogRepository()),
            drafts: PreviewDraftStorage(),
            notifications: PreviewNotifications())
    }
    static func session(signedIn: Bool = false) -> SessionViewModel {
        let value = container(); let model = SessionViewModel(useCases: value.auth, notifications: value.notifications)
        model.isRestoring = false
        if signedIn { model.account = account }
        return model
    }
    static func form() -> VehicleFormViewModel {
        let container = container()
        return VehicleFormViewModel(userID: account.id, useCases: container.vehicles, storage: container.drafts, notifications: container.notifications)
    }
    static func garage(vehicles: [Vehicle] = [vehicle], error: String? = nil, loading: Bool = false) -> some View {
        let model = GarageViewModel(useCases: container().vehicles)
        model.vehicles = vehicles; model.didLoad = !loading; model.error = error; model.isLoading = loading
        let value = container()
        return GarageView(model: model, makeForm: form, notifications: value.notifications, useCases: value.vehicles, expired: {})
    }
}

private struct PreviewAuthRepository: AuthRepository {
    func restore() async throws -> Account? { nil }
    func register(email: String, password: String) async throws -> Account { await PreviewData.account }
    func login(email: String, password: String) async throws -> Account { await PreviewData.account }
    func logout() async throws { }
    func clearSession() async throws { }
}
private struct PreviewVehicleRepository: VehicleRepository {
    func list() async throws -> [Vehicle] { await [PreviewData.vehicle] }
    func create(_ draft: VehicleDraft) async throws -> Vehicle { await PreviewData.vehicle }
    func update(_ vehicle: Vehicle, draft: VehicleDraft) async throws -> Vehicle { vehicle }
    func delete(id: UUID) async throws { }
    func dashboard(id: UUID) async throws -> VehicleDashboard { await PreviewData.dashboard }
    func mileage(id: UUID) async throws -> [MileageReading] { [] }
    func addMileage(id: UUID, mileage: Int) async throws -> MileageReading { MileageReading(id: UUID(), mileage: mileage, recordedAt: .now) }
    func maintenance(id: UUID) async throws -> [MaintenanceRecord] { await PreviewData.history }
    func maintenance(id: UUID, recordID: UUID) async throws -> MaintenanceRecord { await PreviewData.history[0] }
    func addMaintenance(id: UUID, draft: MaintenanceDraft) async throws -> MaintenanceRecord { await PreviewData.history[0] }
    func maintenanceTypes() async throws -> [MaintenanceType] { await PreviewData.types }
    func schedules(vehicleID: UUID?) async throws -> [MaintenanceSchedule] { await PreviewData.schedules }
    func expenses(from: String, to: String) async throws -> [ExpenseItem] { await PreviewData.expenses }
    func expenseSummary(from: String, to: String) async throws -> ExpenseSummary { await PreviewData.summary }
    func uploadDocument(vehicleID: UUID, maintenanceID: UUID, data: Data, name: String, contentType: String) async throws -> MaintenanceDocument { MaintenanceDocument(id: UUID(), fileName: name, contentType: contentType, size: Int64(data.count), createdAt: .now) }
    func configureSchedule(vehicleID: UUID, typeID: UUID, baseMileage: Int?, baseDate: String?, intervalMileage: Int?, intervalMonths: Int?) async throws -> MaintenanceSchedule { await PreviewData.schedules[0] }
    func uploadVehiclePhoto(vehicleID: UUID, data: Data, name: String, contentType: String) async throws -> Vehicle { await PreviewData.vehicle }
    func deleteVehiclePhoto(vehicleID: UUID) async throws -> Vehicle { await PreviewData.vehicle }
}
@MainActor private final class PreviewDraftStorage: VehicleDraftStorage {
    func load(for userID: UUID) -> VehicleDraft? { nil }
    func save(_ draft: VehicleDraft, for userID: UUID) { }
    func clear(for userID: UUID) { }
}
private struct PreviewNotifications: NotificationScheduling {
    func requestAuthorization() async throws -> Bool { true }
    func synchronize(_ schedules: [MaintenanceSchedule]) async { }
    func clear() async { }
}

private struct PreviewCatalogRepository: VehicleCatalogRepository {
    func fetchImage(year: Int, make: String, model: String, trim: String?) async throws -> VehicleCatalogImageDTO {
        VehicleCatalogImageDTO(
            year: year,
            make: make,
            model: model,
            trim: trim,
            color: nil,
            imageUrl: "https://images.unsplash.com/photo-1549399542-7e3f8b79c341",
            hasImage: true
        )
    }
}
#endif
